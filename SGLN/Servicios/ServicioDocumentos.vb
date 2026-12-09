Imports System
Imports System.Collections.Generic
Imports System.Data
Imports System.IO
Imports System.IO.Compression
Imports System.Xml
Imports System.Security.Cryptography
Imports System.Windows.Forms
Imports MySql.Data.MySqlClient

''' <summary>
''' Reglas de negocio de documentos: importación al repositorio local,
''' cálculo de hash SHA-256 y verificación de integridad.
''' </summary>
Public Class ServicioDocumentos

    Private ReadOnly _repositorio As New DocumentoRepositorio()
    Private ReadOnly _catalogo As New CatalogoRepositorio()

    Private Shared ReadOnly ExtensionesPermitidas As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
        ".pdf", ".doc", ".docx", ".jpg", ".jpeg", ".png", ".tif", ".tiff"
    }

    Private Const TamanoMaximoMb As Integer = 50

    Public Function Buscar(filtro As String, tipo As String, pagina As Integer) As DataTable
        If Not Permisos.TieneAccesoAlguno("documentos.ver", "documentos.verificar", "documentos.metadatos") Then Return New DataTable()
        Return _repositorio.Buscar(filtro, tipo, pagina)
    End Function

    Public Function Contar(filtro As String, tipo As String) As Integer
        If Not Permisos.TieneAccesoAlguno("documentos.ver", "documentos.verificar", "documentos.metadatos") Then Return 0
        Return _repositorio.Contar(filtro, tipo)
    End Function

    Public Function Obtener(id As Integer) As DataTable
        If Not Permisos.TieneAcceso("documentos.ver") OrElse id <= 0 Then Return New DataTable()
        Return _repositorio.Obtener(id)
    End Function

    Public Function CasosCombo() As DataTable
        If Not Permisos.TieneAccesoAlguno("documentos.ver", "documentos.importar", "documentos.metadatos") Then Return New DataTable()
        Return _repositorio.CasosCombo()
    End Function

    Public Function InstrumentosCombo(Optional idInstrumentoActual As Integer? = Nothing) As DataTable
        If Not Permisos.TieneAccesoAlguno("documentos.ver", "documentos.importar", "documentos.metadatos") Then Return New DataTable()
        Return _repositorio.InstrumentosCombo(idInstrumentoActual)
    End Function

    ''' <summary>
    ''' Importa un archivo, lo copia a la carpeta de documentos y registra
    ''' su hash SHA-256 para detectar alteraciones posteriores.
    ''' </summary>
    Public Function Importar(rutaOrigen As String, tipoDocumento As String,
                             idCaso As Integer?, idInstrumento As Integer?) As Respuesta
        If Not Permisos.TieneAcceso("documentos.importar") Then Return Respuesta.Fallo("No tiene permiso para importar documentos.")


        Dim extension As String = ""
        Try
            ' Las comprobaciones de ruta y metadatos también pueden fallar
            ' (ruta inválida, archivo inaccesible o permisos insuficientes).
            ' Deben quedar dentro del límite de errores del servicio para que
            ' una excepción de E/S no termine sin controlar en el formulario.
            If String.IsNullOrWhiteSpace(rutaOrigen) OrElse Not File.Exists(rutaOrigen) Then
                Return Respuesta.Fallo("El archivo seleccionado no existe.")
            End If
            If Not TipoDocumentoValido(tipoDocumento) Then
                Return Respuesta.Fallo("Seleccione un tipo de documento válido.")
            End If
            Dim errorVinculos As String = ValidarReferencias(idCaso, idInstrumento)
            If errorVinculos <> "" Then Return Respuesta.Fallo(errorVinculos)

            extension = Path.GetExtension(rutaOrigen)
            If Not ExtensionesPermitidas.Contains(extension) Then
                Return Respuesta.Fallo("Extensión no permitida. Use PDF, Word o imágenes.")
            End If

            Dim informacion As New FileInfo(rutaOrigen)
            If informacion.Length > TamanoMaximoMb * 1024L * 1024L Then
                Return Respuesta.Fallo("El archivo supera el límite de " & TamanoMaximoMb & " MB.")
            End If
        Catch ex As Exception
            RegistroErrores.Escribir("Documentos - validar archivo de origen", ex)
            Return Respuesta.Fallo("No se pudo acceder al archivo seleccionado. Verifique la ruta y los permisos.")
        End Try

        Dim rutaDestino As String = ""
        Dim rutaTemporal As String = ""
        Dim destinoPublicadoPorEstaImportacion As Boolean = False
        Dim rutaRegistrada As String = ""
        Dim hashRegistrado As String = ""
        Dim archivoReferenciado As Boolean = False
        Dim reconciliacionVerificada As Boolean = False
        Dim archivoConservado As Boolean = False
        Try
            Dim carpeta As String = RutaBaseDocumentosInterna()

            ' Validar antes de crear: Directory.CreateDirectory puede seguir un
            ' enlace situado en cualquier directorio padre y crear fuera del
            ' almacén autorizado. La validación recorre la ruta desde la raíz.
            Dim rutaPrevalidacion As String = Path.Combine(
                carpeta, "validacion_" & Guid.NewGuid().ToString("N") & ".tmp")
            RutaCompletaInterna(rutaPrevalidacion)

            Directory.CreateDirectory(carpeta)

            ' Revalidar después de crear la carpeta para detectar sustituciones
            ' concurrentes antes de escribir el archivo temporal.
            Dim rutaDestinoValidada As String = RutaCompletaInterna(rutaPrevalidacion)

            Dim nombreDestino As String = DateTime.Now.ToString("yyyyMMdd_HHmmss") & "_" &
                Guid.NewGuid().ToString("N").Substring(0, 8) & extension.ToLowerInvariant()
            ' Construir el destino desde la ruta absoluta que acaba de validarse,
            ' no desde la cadena original de configuración.
            rutaDestino = Path.Combine(Path.GetDirectoryName(rutaDestinoValidada), nombreDestino)

            ' Volver a comprobar el nombre exacto que se va a crear. La validación
            ' del archivo temporal anterior solo cubre la carpeta y sus segmentos.
            rutaDestino = RutaCompletaInterna(rutaDestino)
            rutaTemporal = RutaCompletaInterna(rutaDestino & ".tmp")

            ' Copiar primero a un temporal dentro de la misma carpeta. Si la
            ' aplicación se interrumpe durante la copia, nunca queda un archivo
            ' parcial con nombre definitivo ni visible como documento importado.
            CopiarArchivoLimitado(rutaOrigen, rutaTemporal,
                TamanoMaximoMb * 1024L * 1024L)

            ' Revalidar la ruta y el tamaño de la copia temporal: el origen puede
            ' cambiar entre FileInfo y File.Copy (TOCTOU). El límite se aplica al
            ' contenido que realmente se almacenará.
            Dim rutaTemporalValidada As String = RutaCompletaInterna(rutaTemporal)
            If Not String.Equals(Path.GetFullPath(rutaTemporalValidada),
                                 Path.GetFullPath(rutaTemporal),
                                 StringComparison.OrdinalIgnoreCase) Then
                Throw New InvalidOperationException("La ruta del archivo cambió durante la importación.")
            End If

            Dim informacionCopia As New FileInfo(rutaTemporal)
            If informacionCopia.Length <= 0 OrElse
               informacionCopia.Length > TamanoMaximoMb * 1024L * 1024L Then
                Throw New InvalidDataException(
                    "El archivo copiado está vacío o supera el límite de " & TamanoMaximoMb & " MB.")
            End If

            If Not ValidarContenidoArchivo(rutaTemporal, extension) Then
                Throw New InvalidDataException(
                    "El contenido del archivo no corresponde a su extensión o el documento está dañado.")
            End If
            Dim hash As String = CalcularHashSha256(rutaTemporal)

            ' Publicar el archivo con un movimiento dentro del mismo volumen.
            ' File.Move no sobrescribe un destino existente y evita exponer
            ' documentos parcialmente copiados.
            File.Move(rutaTemporal, rutaDestino)
            destinoPublicadoPorEstaImportacion = True
            rutaTemporal = ""

            Dim rutaCopiaValidada As String = RutaCompletaInterna(rutaDestino)
            If Not String.Equals(Path.GetFullPath(rutaCopiaValidada),
                                 Path.GetFullPath(rutaDestino),
                                 StringComparison.OrdinalIgnoreCase) Then
                Throw New InvalidOperationException("La ruta del archivo cambió durante la importación.")
            End If

            Dim documento As New Documento With {
                .TipoDocumento = tipoDocumento.Trim(),
                .RutaArchivo = RutaRelativa(rutaDestino),
                .Hash = hash,
                .EstadoProcesamientoIA = "No procesado",
                .IDCaso = idCaso,
                .IDInstrumento = idInstrumento
            }

            rutaRegistrada = documento.RutaArchivo
            hashRegistrado = documento.Hash
            documento.ID = _repositorio.Insertar(documento)

            Return New Respuesta With {
                .Exito = True,
                .Mensaje = "Documento importado. SHA-256: " & hash.Substring(0, 16) & "...",
                .ID = documento.ID
            }
        Catch ex As Exception
            ' Si falla el registro, no se deja una copia huérfana en disco.
            Try
                ' El temporal nunca se registra en la base. Se limpia incluso si
                ' falla la validación o el movimiento de publicación.
                If Not String.IsNullOrWhiteSpace(rutaTemporal) AndAlso File.Exists(rutaTemporal) Then
                    Dim rutaLimpiezaTemporal As String = RutaCompletaInterna(rutaTemporal)
                    If String.Equals(Path.GetFullPath(rutaLimpiezaTemporal),
                                     Path.GetFullPath(rutaTemporal),
                                     StringComparison.OrdinalIgnoreCase) Then
                        File.Delete(rutaLimpiezaTemporal)
                    End If
                End If

                If destinoPublicadoPorEstaImportacion AndAlso File.Exists(rutaDestino) Then
                    ' El COMMIT puede haberse confirmado en MySQL aunque el cliente
                    ' pierda la respuesta por una caída de red. Antes de borrar el
                    ' archivo publicado, reconciliar por ruta y SHA-256. Si la
                    ' consulta falla, conservar el archivo: una referencia rota
                    ' en la base de datos es más grave que un posible huérfano.
                    Try
                        If Not String.IsNullOrWhiteSpace(rutaRegistrada) AndAlso
                           Not String.IsNullOrWhiteSpace(hashRegistrado) Then
                            archivoReferenciado = _repositorio.ExisteRegistroArchivo(
                                rutaRegistrada, hashRegistrado)
                            reconciliacionVerificada = True
                        End If
                    Catch exReconciliacion As Exception
                        archivoReferenciado = True
                        archivoConservado = True
                        RegistroErrores.Escribir(
                            "Documentos - resultado de importación no confirmado; archivo conservado",
                            exReconciliacion)
                    End Try

                    If Not archivoReferenciado Then
                        ' No borrar a través de una ruta que ahora resuelva mediante
                        ' un enlace/punto de reanálisis: podría apuntar fuera del almacén.
                        Dim rutaLimpieza As String = RutaCompletaInterna(rutaDestino)
                        If String.Equals(Path.GetFullPath(rutaLimpieza),
                                         Path.GetFullPath(rutaDestino),
                                         StringComparison.OrdinalIgnoreCase) Then
                            File.Delete(rutaLimpieza)
                            archivoConservado = File.Exists(rutaLimpieza)
                        Else
                            archivoConservado = True
                        End If
                    End If
                End If
            Catch exLimpieza As Exception
                archivoConservado = destinoPublicadoPorEstaImportacion AndAlso
                    Not String.IsNullOrWhiteSpace(rutaDestino) AndAlso File.Exists(rutaDestino)
                ' La limpieza es best-effort; ante una ruta insegura se conserva
                ' el archivo para evitar borrar datos ajenos fuera del almacén.
                ' Registrar el fallo para que un posible archivo huérfano no quede
                ' oculto durante la investigación de incidencias.
                RegistroErrores.Escribir("Documentos - limpieza tras importación fallida", exLimpieza)
            End Try

            RegistroErrores.Escribir("Documentos - importar", ex)
            If TypeOf ex Is InvalidDataException OrElse TypeOf ex Is InvalidOperationException Then
                ' Son reglas de integridad y de ubicación del archivo; conservar
                ' el motivo concreto en vez de ocultarlo bajo un error genérico.
                Return Respuesta.Fallo(ex.Message)
            End If
            If TypeOf ex Is UnauthorizedAccessException Then
                ' UnauthorizedAccessException también puede proceder del sistema
                ' de archivos (carpeta documental sin permiso de escritura).
                ' Revalidar el permiso funcional antes de atribuirlo a la sesión.
                Dim permisoVigente As Boolean = False
                Try
                    permisoVigente = Permisos.TieneAcceso("documentos.importar")
                Catch exPermiso As Exception
                    RegistroErrores.Escribir(
                        "Documentos - revalidar permiso después de acceso denegado", exPermiso)
                End Try

                If Not permisoVigente Then
                    Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
                End If

                Return Respuesta.Fallo(
                    "Windows denegó el acceso al almacenamiento documental. Verifique los permisos de escritura de la carpeta configurada y vuelva a intentarlo.")
            End If
            If TypeOf ex Is ResultadoTransaccionInciertoException Then
                If reconciliacionVerificada AndAlso archivoReferenciado Then
                    Return Respuesta.Fallo(
                        "La conexión se perdió durante la confirmación, pero se verificó que el documento ya quedó registrado. " &
                        "Actualice la lista y no vuelva a importarlo.")
                End If
                If reconciliacionVerificada AndAlso Not archivoReferenciado AndAlso Not archivoConservado Then
                    Return Respuesta.Fallo(
                        "La conexión se perdió durante la confirmación y no se encontró el registro del documento. " &
                        "El archivo publicado se limpió después de verificar la base de datos. Actualice la lista antes de reintentar.")
                End If
                If reconciliacionVerificada AndAlso Not archivoReferenciado AndAlso archivoConservado Then
                    Return Respuesta.Fallo(
                        "La conexión se perdió durante la confirmación y no se encontró el registro del documento, " &
                        "pero el archivo no pudo eliminarse y se conserva en almacenamiento. No vuelva a importarlo; " &
                        "solicite revisión para evitar duplicados o archivos huérfanos.")
                End If
                Return Respuesta.Fallo(
                    "La conexión se perdió durante la confirmación y no fue posible verificar el registro. " &
                    "El archivo se conserva para evitar una referencia rota. No vuelva a importarlo hasta que un administrador compruebe el registro.")
            End If
            If TypeOf ex Is MySqlException AndAlso
               ManejoErroresMySql.EsConflictoTransitorio(DirectCast(ex, MySqlException)) Then
                Return Respuesta.Fallo(ManejoErroresMySql.MensajeReintento("No se pudo importar el documento"))
            End If
            Return Respuesta.Fallo("No se pudo importar el documento. Verifique el archivo, los permisos de almacenamiento y la conexión con la base de datos.")
        End Try
    End Function

    Public Function ActualizarMetadatos(id As Integer, tipoDocumento As String,
                                        idCaso As Integer?, idInstrumento As Integer?) As Respuesta
        If Not Permisos.TieneAcceso("documentos.metadatos") Then Return Respuesta.Fallo("No tiene permiso para modificar metadatos de documentos.")

        Try
            If id <= 0 Then Return Respuesta.Fallo("Seleccione un documento.")
            If Not TipoDocumentoValido(tipoDocumento) Then Return Respuesta.Fallo("Seleccione un tipo de documento válido.")

            ' La validación de vínculos consulta los repositorios y puede fallar
            ' por causas de acceso a datos. Mantenerla dentro del límite de
            ' errores del servicio evita excepciones sin traducir en la interfaz.
            Dim errorVinculos As String = ValidarReferencias(idCaso, idInstrumento)
            If errorVinculos <> "" Then Return Respuesta.Fallo(errorVinculos)

            Dim documento As New Documento With {
                .ID = id,
                .TipoDocumento = tipoDocumento.Trim(),
                .IDCaso = idCaso,
                .IDInstrumento = idInstrumento
            }

            Dim filas As Integer = _repositorio.ActualizarMetadatos(documento)
            If filas = 0 AndAlso _repositorio.Obtener(id).Rows.Count = 0 Then
                Return Respuesta.Fallo("El documento ya no existe o fue eliminado.")
            End If
            Return Respuesta.Ok("Metadatos del documento actualizados.")
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As MySqlException When ManejoErroresMySql.EsConflictoTransitorio(ex)
            RegistroErrores.Escribir("Documentos - actualizar metadatos - conflicto transitorio de base de datos", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeReintento("No se pudo actualizar los metadatos del documento"))
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As InvalidOperationException
            Return Respuesta.Fallo(ex.Message)
        Catch ex As ArgumentException
            Return Respuesta.Fallo(ex.Message)
        Catch ex As Exception
            RegistroErrores.Escribir("Documentos - actualizar metadatos", ex)
            Return Respuesta.Fallo("No se pudieron actualizar los metadatos. Verifique los vínculos, la conexión y los datos.")
        End Try
    End Function

    ''' <summary>
    ''' Intenta dejar constancia de una alerta de integridad sin ocultar el
    ''' resultado de la verificación si la propia auditoría no está disponible.
    ''' </summary>
    Private Sub RegistrarAlertaIntegridad(id As Integer, detalle As String)
        Try
            _repositorio.RegistrarAlertaIntegridad(id, detalle)
        Catch ex As Exception
            RegistroErrores.Escribir("Documentos - auditoría de alerta de integridad", ex)
        End Try
    End Sub

    ''' <summary>
    ''' Recalcula el hash del archivo y lo compara con el registrado.
    ''' </summary>
    Public Function VerificarIntegridad(id As Integer) As Respuesta
        If Not Permisos.TieneAcceso("documentos.verificar") Then Return Respuesta.Fallo("No tiene permiso para verificar documentos.")
        If id <= 0 Then Return Respuesta.Fallo("Seleccione un documento.")

        Try
            Dim tabla As DataTable = _repositorio.Obtener(id)
            If tabla.Rows.Count = 0 Then Return Respuesta.Fallo("El documento no existe.")

            Dim fila As DataRow = tabla.Rows(0)
            Dim ruta As String = RutaCompletaInterna(Convert.ToString(fila("Ruta_Archivo")))
            If Not File.Exists(ruta) Then
                RegistrarAlertaIntegridad(id, "El archivo no existe en la ruta registrada.")
                Return Respuesta.Fallo("El archivo no se encuentra en la ruta registrada.")
            End If
            If Not ValidarContenidoArchivo(ruta, Path.GetExtension(ruta)) Then
                RegistrarAlertaIntegridad(id, "El contenido no corresponde al formato documental registrado.")
                Return Respuesta.Fallo("El contenido del archivo no corresponde al formato registrado.")
            End If

            Dim hashRegistrado As String = Convert.ToString(fila("Hash"))
            Dim hashActual As String = CalcularHashSha256(ruta)

            If String.Equals(hashRegistrado, hashActual, StringComparison.OrdinalIgnoreCase) Then
                Return Respuesta.Ok("Integridad verificada: el archivo coincide con el hash registrado.")
            End If

            RegistrarAlertaIntegridad(id, "El hash SHA-256 no coincide con el valor registrado.")
            Return Respuesta.Fallo("ALERTA: el hash no coincide. El archivo pudo ser alterado.")
        Catch ex As UnauthorizedAccessException
            ' En esta operación UnauthorizedAccessException también puede
            ' proceder de la ACL del archivo, no solo del permiso funcional.
            Dim permisoVigente As Boolean = False
            Try
                permisoVigente = Permisos.TieneAcceso("documentos.verificar")
            Catch exPermiso As Exception
                RegistroErrores.Escribir(
                    "Documentos - revalidar permiso después de denegación de lectura", exPermiso)
            End Try

            If Not permisoVigente Then
                Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
            End If

            Return Respuesta.Fallo(
                "Windows denegó la lectura del archivo documental. Verifique los permisos de lectura de la carpeta y del archivo.")
        Catch ex As MySqlException When ManejoErroresMySql.EsConflictoTransitorio(ex)
            RegistroErrores.Escribir("Documentos - verificar integridad - conflicto transitorio de base de datos", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeReintento("No se pudo verificar la integridad del documento"))
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As InvalidOperationException
            Return Respuesta.Fallo(ex.Message)
        Catch ex As InvalidDataException
            Return Respuesta.Fallo(ex.Message)
        Catch ex As Exception
            RegistroErrores.Escribir("Documentos - verificar integridad", ex)
            Return Respuesta.Fallo("No se pudo verificar el documento. Revise la ruta, los permisos y la conexión.")
        End Try
    End Function

    Public Function RutaDelDocumento(id As Integer) As String
        If Not Permisos.TieneAcceso("documentos.ver") Then
            Throw New UnauthorizedAccessException("No tiene permiso para consultar documentos.")
        End If

        Dim tabla As DataTable = _repositorio.Obtener(id)
        If tabla.Rows.Count = 0 Then Return ""

        Dim fila As DataRow = tabla.Rows(0)
        Dim ruta As String = RutaCompletaInterna(Convert.ToString(fila("Ruta_Archivo")))
        If Not File.Exists(ruta) Then
            RegistrarAlertaIntegridad(id, "El archivo no existe al intentar abrirlo.")
            Return ""
        End If
        If Not ValidarContenidoArchivo(ruta, Path.GetExtension(ruta)) Then
            RegistrarAlertaIntegridad(id, "El contenido no corresponde al formato al intentar abrirlo.")
            Throw New InvalidDataException(
                "El contenido del archivo no corresponde a un formato documental permitido.")
        End If

        Dim hashRegistrado As String = Convert.ToString(fila("Hash"))
        Dim hashActual As String = CalcularHashSha256(ruta)
        If Not String.Equals(hashRegistrado, hashActual, StringComparison.OrdinalIgnoreCase) Then
            RegistrarAlertaIntegridad(id, "El hash SHA-256 no coincide al intentar abrir el documento.")
            Throw New InvalidDataException(
                "El hash SHA-256 no coincide. Por seguridad, el documento no se abrirá.")
        End If

        Return ruta
    End Function

    Public Function RutaBaseDocumentos() As String
        If Not Permisos.TieneAccesoAlguno("documentos.ver", "documentos.importar", "documentos.verificar", "documentos.metadatos") Then Return ""
        Return RutaBaseDocumentosInterna()
    End Function

    Private Function RutaBaseDocumentosInterna() As String
        Dim carpeta As String = _catalogo.ObtenerConfig("Carpeta_Documentos")
        If String.IsNullOrWhiteSpace(carpeta) Then carpeta = "Documentos"
        If Not Path.IsPathRooted(carpeta) Then
            carpeta = Path.Combine(Application.StartupPath, carpeta)
        End If

        Dim rutaCompleta As String = Path.GetFullPath(carpeta)
        Dim raiz As String = Path.GetPathRoot(rutaCompleta)
        If String.Equals(
            rutaCompleta.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
            raiz.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
            StringComparison.OrdinalIgnoreCase) Then
            Throw New InvalidOperationException(
                "La carpeta documental debe ser una carpeta dedicada; no se permite usar la raíz de una unidad o recurso compartido.")
        End If
        Return rutaCompleta
    End Function

    ''' <summary>
    ''' Resuelve una ruta almacenada y rechaza rutas relativas que intenten
    ''' salir de la carpeta documental. Las rutas absolutas heredadas solo se
    ''' aceptan si permanecen dentro de la carpeta documental configurada.
    ''' </summary>
    Public Function RutaCompleta(rutaRegistrada As String) As String
        If Not Permisos.TieneAccesoAlguno("documentos.ver", "documentos.importar", "documentos.verificar", "documentos.metadatos") Then Return ""
        Return RutaCompletaInterna(rutaRegistrada)
    End Function

    Private Function RutaCompletaInterna(rutaRegistrada As String) As String
        If String.IsNullOrWhiteSpace(rutaRegistrada) Then Return ""

        Dim base As String = Path.GetFullPath(RutaBaseDocumentosInterna())
        Dim raiz As String = Path.GetPathRoot(base)
        ' No quitar el separador de una raíz (C:\ o una raíz UNC):
        ' hacerlo convertiría, por ejemplo, C:\ en la ruta relativa C:.
        If Not String.Equals(base, raiz, StringComparison.OrdinalIgnoreCase) Then
            base = base.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
        End If

        Dim destino As String = If(Path.IsPathRooted(rutaRegistrada),
                                   Path.GetFullPath(rutaRegistrada),
                                   Path.GetFullPath(Path.Combine(Application.StartupPath, rutaRegistrada)))
        Dim prefijo As String = If(base.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal),
                                  base, base & Path.DirectorySeparatorChar)

        If Not destino.StartsWith(prefijo, StringComparison.OrdinalIgnoreCase) AndAlso
           Not String.Equals(destino, base, StringComparison.OrdinalIgnoreCase) Then
            Throw New InvalidOperationException("La ruta del documento está fuera de la carpeta documental autorizada.")
        End If

        ValidarRutaSinEnlaces(destino)
        Return destino
    End Function

    ''' <summary>
    ''' Rechaza enlaces simbólicos y puntos de reanálisis dentro de la carpeta
    ''' documental para evitar que una ruta aparentemente interna redirija a
    ''' archivos externos mediante junctions o symlinks de Windows.
    ''' </summary>
    Private Sub ValidarRutaSinEnlaces(destino As String)
        ' Recorrer desde la raíz, no solo desde la carpeta documental:
        ' cualquiera de sus directorios padres podría ser un junction/symlink.
        Dim rutaAbsoluta As String = Path.GetFullPath(destino)
        Dim raiz As String = Path.GetPathRoot(rutaAbsoluta)
        If String.IsNullOrWhiteSpace(raiz) Then
            Throw New InvalidOperationException("La ruta documental no tiene una raíz válida.")
        End If

        Dim relativo As String = rutaAbsoluta.Substring(raiz.Length)
        Dim segmentos As String() = relativo.Split(
            New Char() {Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar},
            StringSplitOptions.RemoveEmptyEntries)
        Dim actual As String = raiz

        For Each segmento As String In segmentos
            actual = Path.Combine(actual, segmento)
            Try
                Dim atributos As FileAttributes = File.GetAttributes(actual)
                If (atributos And FileAttributes.ReparsePoint) = FileAttributes.ReparsePoint Then
                    Throw New InvalidOperationException(
                        "La ruta documental contiene un enlace o punto de reanálisis no permitido.")
                End If
            Catch ex As FileNotFoundException
                ' El archivo final puede no existir todavía durante la importación.
            Catch ex As DirectoryNotFoundException
                ' Los segmentos finales pueden no existir todavía.
            End Try
        Next
    End Sub

    Private Shared Function TipoDocumentoValido(tipo As String) As Boolean
        If String.IsNullOrWhiteSpace(tipo) Then Return False
        Select Case tipo.Trim()
            Case "Escritura", "Poder", "Demanda", "Contestación", "Sentencia",
                 "Resolución", "Contrato", "Identificación", "Comprobante", "Otro"
                Return True
            Case Else
                Return False
        End Select
    End Function

    Private Function ValidarReferencias(idCaso As Integer?, idInstrumento As Integer?) As String
        If idCaso.HasValue AndAlso idCaso.Value <= 0 Then Return "El caso asociado no es válido."
        If idInstrumento.HasValue AndAlso idInstrumento.Value <= 0 Then Return "El instrumento asociado no es válido."
        Try
            If idCaso.HasValue AndAlso Not New CasoRepositorio().ExisteParaVinculoDocumento(idCaso.Value) Then
                Return "El caso asociado no existe."
            End If
            If idInstrumento.HasValue AndAlso Not New ProtocoloRepositorio().ExisteInstrumentoParaVinculoDocumento(idInstrumento.Value) Then
                Return "El instrumento asociado no existe."
            End If
            Return ""
        Catch ex As Exception
            RegistroErrores.Escribir("Documentos - validar referencias", ex)
            Return "No se pudieron verificar los registros asociados. Compruebe la conexión y vuelva a intentarlo."
        End Try
    End Function

    ''' <summary>
    ''' Verifica firmas básicas del formato real después de copiar el archivo.
    ''' La extensión por sí sola no demuestra que el contenido sea un documento.
    ''' </summary>
    Private Shared Function ValidarContenidoArchivo(ruta As String, extension As String) As Boolean
        Select Case If(extension, "").ToLowerInvariant()
            Case ".pdf"
                Using flujo As FileStream = File.OpenRead(ruta)
                    Dim buffer(1023) As Byte
                    Dim leidos As Integer = flujo.Read(buffer, 0, buffer.Length)
                    Dim inicio As String = System.Text.Encoding.ASCII.GetString(buffer, 0, leidos)
                    Return inicio.IndexOf("%PDF-", StringComparison.Ordinal) >= 0
                End Using

            Case ".jpg", ".jpeg"
                Using lector As New BinaryReader(File.OpenRead(ruta))
                    Dim firma As Byte() = lector.ReadBytes(3)
                    Return firma.Length = 3 AndAlso firma(0) = &HFF AndAlso
                           firma(1) = &HD8 AndAlso firma(2) = &HFF
                End Using

            Case ".png"
                Using lector As New BinaryReader(File.OpenRead(ruta))
                    Dim firma As Byte() = lector.ReadBytes(8)
                    Dim esperada As Byte() = {&H89, &H50, &H4E, &H47, &HD, &HA, &H1A, &HA}
                    Return firma.SequenceEqual(esperada)
                End Using

            Case ".tif", ".tiff"
                Using lector As New BinaryReader(File.OpenRead(ruta))
                    Dim firma As Byte() = lector.ReadBytes(4)
                    If firma.Length <> 4 Then Return False
                    Return (firma(0) = &H49 AndAlso firma(1) = &H49 AndAlso
                            (firma(2) = &H2A OrElse firma(2) = &H2B) AndAlso
                            firma(3) = &H0) OrElse
                           (firma(0) = &H4D AndAlso firma(1) = &H4D AndAlso
                            firma(2) = &H0 AndAlso (firma(3) = &H2A OrElse firma(3) = &H2B))
                End Using

            Case ".doc"
                Using lector As New BinaryReader(File.OpenRead(ruta))
                    Dim firma As Byte() = lector.ReadBytes(8)
                    Dim esperada As Byte() = {&HD0, &HCF, &H11, &HE0, &HA1, &HB1, &H1A, &HE1}
                    Return firma.SequenceEqual(esperada)
                End Using

            Case ".docx"
                Return ValidarPaqueteDocx(ruta)
        End Select

        Return False
    End Function


    ''' <summary>
    ''' Rechaza paquetes DOCX con estructura ZIP ambigua o potencialmente abusiva.
    ''' No extrae archivos: limita cantidad, tamaño descomprimido y relación de compresión.
    ''' </summary>
    Private Shared Function ValidarPaqueteDocx(ruta As String) As Boolean
        Const MaximoEntradas As Integer = 10000
        Const MaximoEntradaBytes As Long = 100L * 1024L * 1024L
        Const MaximoTotalBytes As Long = 200L * 1024L * 1024L
        Const TamanoMinimoRatioBytes As Long = 1024L * 1024L
        Const MaximaRelacionCompresion As Double = 200.0R

        Try
            Using archivoZip As ZipArchive = ZipFile.OpenRead(ruta)
                If archivoZip.Entries.Count = 0 OrElse
                   archivoZip.Entries.Count > MaximoEntradas Then Return False

                Dim nombres As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                Dim totalDescomprimido As Long = 0
                Dim tieneTiposContenido As Boolean = False
                Dim tieneDocumentoPrincipal As Boolean = False
                Dim contieneMacros As Boolean = False

                For Each entrada As ZipArchiveEntry In archivoZip.Entries
                    Dim nombre As String = entrada.FullName
                    If String.IsNullOrWhiteSpace(nombre) OrElse
                       nombre.IndexOf(Convert.ToChar(0)) >= 0 OrElse
                       nombre.IndexOf(Convert.ToChar(92)) >= 0 OrElse
                       nombre.IndexOf(":"c) >= 0 OrElse
                       nombre.StartsWith("/", StringComparison.Ordinal) Then
                        Return False
                    End If

                    ' Los nombres de partes OPC usan segmentos URI separados por "/".
                    ' Se admite solo el segmento vacío final de una entrada de directorio;
                    ' rutas con separadores repetidos son ambiguas y se rechazan.
                    Dim segmentos As String() = nombre.Split("/"c)
                    For indice As Integer = 0 To segmentos.Length - 1
                        Dim segmento As String = segmentos(indice)
                        If segmento = "." OrElse segmento = ".." Then Return False
                        If segmento.Length = 0 AndAlso
                           (indice <> segmentos.Length - 1 OrElse Not nombre.EndsWith("/", StringComparison.Ordinal)) Then
                            Return False
                        End If
                    Next

                    If Not nombres.Add(nombre) Then Return False

                    If entrada.Length < 0 OrElse entrada.Length > MaximoEntradaBytes Then
                        Return False
                    End If
                    If entrada.Length > MaximoTotalBytes - totalDescomprimido Then
                        Return False
                    End If
                    totalDescomprimido += entrada.Length

                    If entrada.Length >= TamanoMinimoRatioBytes Then
                        If entrada.CompressedLength <= 0 Then Return False
                        Dim relacion As Double = CDbl(entrada.Length) / CDbl(entrada.CompressedLength)
                        If relacion > MaximaRelacionCompresion Then Return False
                    End If

                    If String.Equals(nombre, "[Content_Types].xml", StringComparison.OrdinalIgnoreCase) Then
                        tieneTiposContenido = entrada.Length > 0 AndAlso
                            ValidarXmlEntrada(entrada, MaximoEntradaBytes)
                        If Not tieneTiposContenido Then Return False
                    ElseIf String.Equals(nombre, "word/document.xml", StringComparison.OrdinalIgnoreCase) Then
                        tieneDocumentoPrincipal = entrada.Length > 0 AndAlso
                            ValidarXmlEntrada(entrada, MaximoEntradaBytes)
                        If Not tieneDocumentoPrincipal Then Return False
                    ElseIf String.Equals(nombre, "word/vbaProject.bin", StringComparison.OrdinalIgnoreCase) Then
                        contieneMacros = True
                    End If
                Next

                Return tieneTiposContenido AndAlso tieneDocumentoPrincipal AndAlso Not contieneMacros
            End Using
        Catch ex As InvalidDataException
            Return False
        Catch ex As IOException
            Return False
        Catch ex As NotSupportedException
            Return False
        End Try
    End Function

    ''' <summary>
    ''' Lee por completo las partes XML obligatorias del paquete, sin permitir DTD
    ''' ni resolución de entidades externas. Esto detecta XML truncado o mal formado;
    ''' los límites de tamaño del paquete se aplican antes de abrir el flujo.
    ''' </summary>
    Private Shared Function ValidarXmlEntrada(entrada As ZipArchiveEntry,
                                              maximoCaracteres As Long) As Boolean
        Try
            Dim configuracion As New XmlReaderSettings With {
                .DtdProcessing = DtdProcessing.Prohibit,
                .XmlResolver = Nothing,
                .MaxCharactersInDocument = maximoCaracteres,
                .MaxCharactersFromEntities = 0,
                .IgnoreComments = True,
                .IgnoreWhitespace = True
            }
            Using flujo As Stream = entrada.Open()
                Using lector As XmlReader = XmlReader.Create(flujo, configuracion)
                    While lector.Read()
                        ' Consumir todo el documento para validar su estructura.
                    End While
                End Using
            End Using
            Return True
        Catch ex As XmlException
            Return False
        Catch ex As InvalidDataException
            Return False
        Catch ex As IOException
            Return False
        Catch ex As InvalidOperationException
            Return False
        End Try
    End Function

    ''' <summary>
    ''' Copia el origen en bloques y aplica el límite durante la lectura.
    ''' FileInfo previo no basta: otro proceso podría aumentar el archivo entre
    ''' la comprobación inicial y la copia, agotando el almacenamiento temporal.
    ''' </summary>
    Private Shared Sub CopiarArchivoLimitado(origen As String, destino As String, limiteBytes As Long)
        Using entrada As New FileStream(origen, FileMode.Open, FileAccess.Read, FileShare.Read)
            Using salida As New FileStream(destino, FileMode.CreateNew, FileAccess.Write, FileShare.None)
                Dim buffer(81919) As Byte
                Dim total As Long = 0
                Dim leidos As Integer
                Do
                    leidos = entrada.Read(buffer, 0, buffer.Length)
                    If leidos <= 0 Then Exit Do
                    total += leidos
                    If total > limiteBytes Then
                        Throw New InvalidDataException(
                            "El archivo supera el límite de " & TamanoMaximoMb & " MB durante la copia.")
                    End If
                    salida.Write(buffer, 0, leidos)
                Loop
                salida.Flush()
            End Using
        End Using
    End Sub

    Private Function RutaRelativa(rutaAbsoluta As String) As String
        Dim base As String = Application.StartupPath.TrimEnd(Path.DirectorySeparatorChar) & Path.DirectorySeparatorChar
        If rutaAbsoluta.StartsWith(base, StringComparison.OrdinalIgnoreCase) Then
            Return rutaAbsoluta.Substring(base.Length)
        End If
        Return rutaAbsoluta
    End Function

    Public Shared Function CalcularHashSha256(ruta As String) As String
        Using algoritmo As SHA256 = SHA256.Create()
            Using flujo As FileStream = File.OpenRead(ruta)
                Dim bytes As Byte() = algoritmo.ComputeHash(flujo)
                Return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant()
            End Using
        End Using
    End Function

End Class
