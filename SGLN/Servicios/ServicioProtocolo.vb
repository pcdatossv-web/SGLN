Imports System
Imports System.Data
Imports MySql.Data.MySqlClient

''' <summary>
''' Reglas de negocio del protocolo notarial. Centraliza las validaciones
''' para que los formularios solo se ocupen de la interfaz.
''' </summary>
Public Class ServicioProtocolo

    Private ReadOnly _repositorio As New ProtocoloRepositorio()
    Private ReadOnly _catalogo As New CatalogoRepositorio()

    ' ------------------------------------------------------------------
    ' Libros
    ' ------------------------------------------------------------------

    Public Function Libros() As DataTable
        If Not Permisos.TieneAccesoAlguno("protocolo.ver", "protocolo.gestionar", "protocolo.cerrar_libro", "protocolo.entregar", "protocolo.testimonios") Then Return New DataTable()
        Return _repositorio.Libros()
    End Function

    Public Function ObtenerLibro(id As Integer) As DataTable
        If Not Permisos.TieneAccesoAlguno("protocolo.ver", "protocolo.gestionar", "protocolo.cerrar_libro", "protocolo.entregar", "protocolo.testimonios") OrElse id <= 0 Then Return New DataTable()
        Return _repositorio.ObtenerLibro(id)
    End Function

    Public Function GuardarLibro(libro As LibroProtocolo,
                                  Optional numeroEsperado As Integer? = Nothing,
                                  Optional anioEsperado As Integer? = Nothing,
                                  Optional autorizacionEsperada As Date? = Nothing,
                                  Optional vencimientoEsperado As Date? = Nothing) As Respuesta
        If Not Permisos.TieneAcceso("protocolo.gestionar") Then Return Respuesta.Fallo("No tiene permiso para gestionar el protocolo.")
        If libro Is Nothing Then Return Respuesta.Fallo("No se recibieron los datos del libro.")
        If libro.ID < 0 Then Return Respuesta.Fallo("El identificador del libro no es válido.")

        If libro.NumeroLibro <= 0 Then Return Respuesta.Fallo("El número de libro debe ser mayor que cero.")
        If libro.AnioVigencia < 2000 OrElse libro.AnioVigencia > 2100 Then
            Return Respuesta.Fallo("El año de vigencia no es válido.")
        End If
        If libro.FechaAutorizacion = Date.MinValue OrElse libro.FechaVencimiento = Date.MinValue OrElse
           libro.FechaAutorizacion.Date.Year < 1000 OrElse libro.FechaVencimiento.Date.Year < 1000 Then
            Return Respuesta.Fallo("Las fechas de autorización y vencimiento del libro son obligatorias.")
        End If
        If libro.FechaVencimiento.Date < libro.FechaAutorizacion.Date Then
            Return Respuesta.Fallo("La fecha de vencimiento no puede ser anterior a la de autorización.")
        End If

        ' Los libros cerrados o entregados son inmutables desde el editor.
        If libro.ID > 0 Then
            Dim actual As DataTable
            Try
                actual = _repositorio.ObtenerLibro(libro.ID)
            Catch ex As UnauthorizedAccessException
                Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
            Catch ex As ResultadoTransaccionInciertoException
                RegistroErrores.Escribir("Resultado de transacción incierto", ex)
                Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
            Catch ex As Exception
                RegistroErrores.Escribir("Protocolo - consultar libro para edición", ex)
                Return Respuesta.Fallo("No se pudo consultar el libro. Verifique la conexión.")
            End Try
            If actual.Rows.Count = 0 Then Return Respuesta.Fallo("El libro ya no existe.")
            Dim estadoActual As String = Convert.ToString(actual.Rows(0)("Estado"))
            If estadoActual <> "Vigente" Then
                Return Respuesta.Fallo("No se puede modificar un libro cerrado o entregado.")
            End If
        End If
        ' El estado solo cambia mediante las acciones controladas de cierre y entrega.
        libro.Estado = "Vigente"

        Try
            If libro.ID = 0 Then
                libro.ID = _repositorio.InsertarLibro(libro)
            Else
                _repositorio.ActualizarLibro(libro, numeroEsperado, anioEsperado, autorizacionEsperada, vencimientoEsperado)
            End If
        Catch ex As MySqlException When ex.Number = 1062
            Return Respuesta.Fallo("Ya existe un libro con ese número para el mismo año.")
        Catch ex As InvalidOperationException
            Return Respuesta.Fallo(ex.Message)
        Catch ex As ArgumentException
            Return Respuesta.Fallo(ex.Message)
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As MySqlException When ManejoErroresMySql.EsConflictoTransitorio(ex)
            RegistroErrores.Escribir("Protocolo - guardar libro - conflicto transitorio de base de datos", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeReintento("No se pudo guardar el libro"))
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As Exception
            RegistroErrores.Escribir("Protocolo - guardar libro", ex)
            Return Respuesta.Fallo("No se pudo guardar el libro. Verifique los datos y la conexión.")
        End Try

        Return New Respuesta With {
            .Exito = True,
            .Mensaje = "Libro guardado correctamente.",
            .ID = libro.ID
        }
    End Function

    Public Function CerrarLibro(id As Integer, razon As String) As Respuesta
        If Not Permisos.TieneAcceso("protocolo.cerrar_libro") Then Return Respuesta.Fallo("No tiene permiso para cerrar libros del protocolo.")

        If id <= 0 Then Return Respuesta.Fallo("Seleccione un libro.")
        If String.IsNullOrWhiteSpace(razon) Then Return Respuesta.Fallo("Indique la razón del cierre del libro.")

        Dim libro As DataTable
        Try
            libro = _repositorio.ObtenerLibro(id)
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As Exception
            RegistroErrores.Escribir("Protocolo - consultar libro para cierre", ex)
            Return Respuesta.Fallo("No se pudo consultar el libro. Verifique la conexión y vuelva a intentarlo.")
        End Try
        If libro.Rows.Count = 0 Then Return Respuesta.Fallo("El libro no existe.")
        If Convert.ToString(libro.Rows(0)("Estado")) <> "Vigente" Then
            Return Respuesta.Fallo("Solo se pueden cerrar libros en estado Vigente.")
        End If

        If razon.Trim().Length > 1000 Then Return Respuesta.Fallo("La razón del cierre no puede superar 1000 caracteres.")
        Try
            Dim pendientes As Integer = _repositorio.InstrumentosSinOtorgante(id)
            If pendientes > 0 Then
                Return Respuesta.Fallo(
                    "No se puede cerrar el libro: " & pendientes &
                    " instrumento(s) no tienen otorgante registrado.")
            End If

            Dim cierre As Integer = _repositorio.CerrarLibro(id, razon.Trim(), Date.Today)
            If cierre = -1 Then Return Respuesta.Fallo("No se puede cerrar el libro: apareció una escritura sin otorgante durante la operación.")
            If cierre = 0 Then Return Respuesta.Fallo("El libro cambió de estado y ya no puede cerrarse.")
            Return Respuesta.Ok("Libro cerrado. Recuerde la entrega al Notariado.")
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As ArgumentException
            Return Respuesta.Fallo(ex.Message)
        Catch ex As MySqlException When ManejoErroresMySql.EsConflictoTransitorio(ex)
            RegistroErrores.Escribir("Protocolo - CerrarLibro - conflicto transitorio de base de datos", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeReintento("No se pudo cerrar el libro"))
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As Exception
            RegistroErrores.Escribir("Protocolo - CerrarLibro", ex)
            Return Respuesta.Fallo("No se pudo cerrar el libro. Verifique la conexión y vuelva a intentarlo.")
        End Try
    End Function

    ''' <summary>
    ''' Calcula la fecha límite referencial de entrega al Notariado.
    ''' Se toman los días configurados (15 por defecto) en días hábiles.
    ''' </summary>
    Public Function FechaLimiteEntrega(fechaCierre As Date) As Date
        If Not Permisos.TieneAccesoAlguno("protocolo.ver", "protocolo.entregar", "protocolo.gestionar") Then
            Throw New UnauthorizedAccessException("No tiene permiso para consultar plazos del protocolo.")
        End If
        If fechaCierre = Date.MinValue OrElse fechaCierre.Date.Year < 1000 Then
            Throw New ArgumentOutOfRangeException(NameOf(fechaCierre), "La fecha de cierre no es válida.")
        End If
        Dim dias As Integer = DiasEntregaConfigurados()
        Return New CalculadoraDiasHabiles(_catalogo.FechasFeriadas()).CalcularVencimiento(fechaCierre, dias)
    End Function

    Public Function DiasEntregaConfigurados() As Integer
        If Not Permisos.TieneAccesoAlguno("protocolo.ver", "protocolo.entregar", "protocolo.gestionar") Then
            Throw New UnauthorizedAccessException("No tiene permiso para consultar la configuración del protocolo.")
        End If
        Dim valor As String = _catalogo.ObtenerConfig("Protocolo_Dias_Entrega")
        Dim dias As Integer
        If Integer.TryParse(valor, dias) AndAlso dias > 0 Then Return dias
        Return 15
    End Function

    Public Function RegistrarEntrega(id As Integer, fechaEntrega As Date) As Respuesta
        If Not Permisos.TieneAcceso("protocolo.entregar") Then Return Respuesta.Fallo("No tiene permiso para registrar entregas al Notariado.")

        If id <= 0 Then Return Respuesta.Fallo("Seleccione un libro.")

        Dim libro As DataTable
        Try
            libro = _repositorio.ObtenerLibro(id)
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As Exception
            RegistroErrores.Escribir("Protocolo - consultar libro para entrega", ex)
            Return Respuesta.Fallo("No se pudo consultar el libro. Verifique la conexión y vuelva a intentarlo.")
        End Try
        If libro.Rows.Count = 0 Then Return Respuesta.Fallo("El libro no existe.")

        Dim fila As DataRow = libro.Rows(0)
        If Convert.ToString(fila("Estado")) <> "Cerrado" Then
            Return Respuesta.Fallo("Solo se pueden entregar libros cerrados.")
        End If
        If fechaEntrega = Date.MinValue OrElse fechaEntrega.Date.Year < 1000 Then Return Respuesta.Fallo("La fecha de entrega debe ser igual o posterior al 01/01/1000.")
        If fechaEntrega.Date > Date.Today Then
            Return Respuesta.Fallo("La fecha de entrega no puede ser futura.")
        End If
        If fila.IsNull("Fecha_Cierre") Then
            Return Respuesta.Fallo("El libro no tiene fecha de cierre registrada.")
        End If

        Try
            Dim cierre As Date = Convert.ToDateTime(fila("Fecha_Cierre")).Date
            If cierre = Date.MinValue OrElse cierre.Year < 1000 Then Return Respuesta.Fallo("La fecha de cierre del libro no es válida.")
            Dim limite As Date = FechaLimiteEntrega(cierre)

            If fechaEntrega.Date < cierre Then
                Return Respuesta.Fallo("La fecha de entrega no puede ser anterior a la fecha de cierre del libro.")
            End If

            Dim filasEntrega As Integer = _repositorio.RegistrarEntrega(id, fechaEntrega.Date)
            If filasEntrega = 0 Then Return Respuesta.Fallo("El libro ya fue entregado o cambió de estado. Actualice la lista.")

            If fechaEntrega.Date > limite Then
                Return Respuesta.Ok(
                    "Entrega registrada con atraso. La fecha límite referencial era el " &
                    limite.ToString("dd/MM/yyyy") & ".")
            End If

            Return Respuesta.Ok("Entrega al Notariado registrada correctamente.")
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As ArgumentException
            Return Respuesta.Fallo(ex.Message)
        Catch ex As MySqlException When ManejoErroresMySql.EsConflictoTransitorio(ex)
            RegistroErrores.Escribir("Protocolo - RegistrarEntrega - conflicto transitorio de base de datos", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeReintento("No se pudo registrar la entrega al Notariado"))
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As Exception
            RegistroErrores.Escribir("Protocolo - RegistrarEntrega", ex)
            Return Respuesta.Fallo("No se pudo registrar la entrega. Verifique la conexión y vuelva a intentarlo.")
        End Try
    End Function

    ' ------------------------------------------------------------------
    ' Instrumentos
    ' ------------------------------------------------------------------

    Public Function Instrumentos(idLibro As Integer) As DataTable
        If Not Permisos.TieneAccesoAlguno("protocolo.ver", "protocolo.gestionar", "protocolo.cerrar_libro", "protocolo.entregar", "protocolo.testimonios") OrElse idLibro <= 0 Then Return New DataTable()
        Return _repositorio.Instrumentos(idLibro)
    End Function

    Public Function ObtenerInstrumento(id As Integer) As DataTable
        If Not Permisos.TieneAccesoAlguno("protocolo.ver", "protocolo.gestionar", "protocolo.testimonios") OrElse id <= 0 Then Return New DataTable()
        Return _repositorio.ObtenerInstrumento(id)
    End Function

    Public Function GuardarInstrumento(instrumento As Instrumento,
                                           Optional numeroEsperado As Integer? = Nothing,
                                           Optional fechaEsperada As Date? = Nothing,
                                           Optional folioInicioEsperado As Integer? = Nothing,
                                           Optional folioFinEsperado As Integer? = Nothing,
                                           Optional objetoEsperado As String = Nothing) As Respuesta
        If Not Permisos.TieneAcceso("protocolo.gestionar") Then Return Respuesta.Fallo("No tiene permiso para gestionar el protocolo.")
        If instrumento Is Nothing Then Return Respuesta.Fallo("No se recibieron los datos de la escritura.")
        If instrumento.ID < 0 Then Return Respuesta.Fallo("El identificador de la escritura no es válido.")

        If instrumento.IDLibro <= 0 Then Return Respuesta.Fallo("Seleccione el libro del protocolo.")
        If instrumento.NumeroEscritura <= 0 Then Return Respuesta.Fallo("El número de escritura debe ser mayor que cero.")
        If String.IsNullOrWhiteSpace(instrumento.ObjetoActo) Then Return Respuesta.Fallo("Describa el objeto del acto.")
        If instrumento.ObjetoActo.Trim().Length > 500 Then Return Respuesta.Fallo("El objeto del acto no puede superar 500 caracteres.")
        If instrumento.FolioInicio < 1 Then Return Respuesta.Fallo("El folio inicial debe ser mayor o igual a 1.")
        If instrumento.FolioFin < instrumento.FolioInicio Then
            Return Respuesta.Fallo("El folio final no puede ser menor que el folio inicial.")
        End If
        If instrumento.FechaHoraOtorgamiento = Date.MinValue OrElse instrumento.FechaHoraOtorgamiento.Date.Year < 1000 Then
            Return Respuesta.Fallo("La fecha de otorgamiento no es válida.")
        End If
        If instrumento.FechaHoraOtorgamiento.Date > Date.Today Then
            Return Respuesta.Fallo("La fecha de otorgamiento no puede ser futura.")
        End If

        Try
            Dim libro As DataTable = _repositorio.ObtenerLibro(instrumento.IDLibro)
            If libro.Rows.Count = 0 Then Return Respuesta.Fallo("El libro seleccionado no existe.")
            If Convert.ToString(libro.Rows(0)("Estado")) <> "Vigente" Then
                Return Respuesta.Fallo("Solo se pueden registrar escrituras en libros vigentes.")
            End If
            If libro.Rows(0).IsNull("Fecha_Autorizacion") OrElse libro.Rows(0).IsNull("Fecha_Vencimiento") Then
                Return Respuesta.Fallo("El libro no tiene vigencia completa registrada.")
            End If
            Dim fechaAutorizacion As Date = Convert.ToDateTime(libro.Rows(0)("Fecha_Autorizacion")).Date
            Dim fechaVencimiento As Date = Convert.ToDateTime(libro.Rows(0)("Fecha_Vencimiento")).Date
            If instrumento.FechaHoraOtorgamiento.Date < fechaAutorizacion OrElse
               instrumento.FechaHoraOtorgamiento.Date > fechaVencimiento Then
                Return Respuesta.Fallo("La fecha de otorgamiento debe estar dentro de la vigencia autorizada del libro.")
            End If

            If instrumento.ID > 0 Then
                Dim existente As DataTable = _repositorio.ObtenerInstrumento(instrumento.ID)
                If existente.Rows.Count = 0 Then Return Respuesta.Fallo("La escritura ya no existe.")
                If Convert.ToInt32(existente.Rows(0)("ID_Libro")) <> instrumento.IDLibro Then
                    Return Respuesta.Fallo("La escritura no pertenece al libro seleccionado.")
                End If
                If Convert.ToString(existente.Rows(0)("Estado")) <> "Vigente" Then
                    Return Respuesta.Fallo("Una escritura anulada no se puede modificar.")
                End If
            End If
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As Exception
            RegistroErrores.Escribir("Protocolo - validar referencias de escritura", ex)
            Return Respuesta.Fallo("No se pudieron verificar el libro y la escritura. Compruebe la conexión y vuelva a intentarlo.")
        End Try
        instrumento.Estado = "Vigente"

        Try
            Dim idGuardado As Integer = 0
            Dim motivo As String = ""
            If Not _repositorio.GuardarInstrumentoConBloqueo(
                    instrumento, idGuardado, motivo, numeroEsperado,
                    fechaEsperada, folioInicioEsperado, folioFinEsperado, objetoEsperado) Then
                Return Respuesta.Fallo(motivo)
            End If

            instrumento.ID = idGuardado
        Catch ex As MySqlException When ex.Number = 1062
            Return Respuesta.Fallo("Ya existe una escritura con ese número en el libro.")
        Catch ex As InvalidOperationException
            Return Respuesta.Fallo(ex.Message)
        Catch ex As ArgumentException
            Return Respuesta.Fallo(ex.Message)
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As MySqlException When ManejoErroresMySql.EsConflictoTransitorio(ex)
            RegistroErrores.Escribir("Protocolo - GuardarInstrumento - conflicto transitorio de base de datos", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeReintento("No se pudo guardar la escritura"))
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As Exception
            RegistroErrores.Escribir("Protocolo - GuardarInstrumento", ex)
            Return Respuesta.Fallo("No se pudo guardar la escritura. Verifique los datos y la conexión.")
        End Try

        Return New Respuesta With {
            .Exito = True,
            .Mensaje = "Instrumento guardado correctamente.",
            .ID = instrumento.ID
        }
    End Function

    Public Function AnularInstrumento(id As Integer) As Respuesta
        If Not Permisos.TieneAcceso("protocolo.gestionar") Then Return Respuesta.Fallo("No tiene permiso para gestionar el protocolo.")

        If id <= 0 Then Return Respuesta.Fallo("Seleccione un instrumento.")
        Try
            Dim actual As DataTable = _repositorio.ObtenerInstrumento(id)
            If actual.Rows.Count = 0 Then Return Respuesta.Fallo("La escritura no existe.")
            If Convert.ToString(actual.Rows(0)("Estado")) <> "Vigente" Then
                Return Respuesta.Fallo("La escritura ya está anulada.")
            End If
            If _repositorio.AnularInstrumento(id) = 0 Then
                Return Respuesta.Fallo("No se puede anular: el libro ya fue entregado, la escritura cambió de estado o tiene testimonios expedidos.")
            End If
            Return Respuesta.Ok("Instrumento anulado. El historial se conserva.")
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As MySqlException When ManejoErroresMySql.EsConflictoTransitorio(ex)
            RegistroErrores.Escribir("Protocolo - AnularInstrumento - conflicto transitorio de base de datos", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeReintento("No se pudo anular la escritura"))
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As Exception
            RegistroErrores.Escribir("Protocolo - AnularInstrumento", ex)
            Return Respuesta.Fallo("No se pudo anular la escritura. Verifique la conexión y vuelva a intentarlo.")
        End Try
    End Function

    ' ------------------------------------------------------------------
    ' Contenido versionado de instrumentos
    ' ------------------------------------------------------------------

    Private ReadOnly _contenidoInstrumento As New ContenidoInstrumentoRepositorio()

    Public Function ObtenerContenidoInstrumento(idInstrumento As Integer) As DataTable
        If idInstrumento <= 0 OrElse Not Permisos.TieneAccesoAlguno(
            "protocolo.ver", "protocolo.gestionar", "protocolo.testimonios") Then Return New DataTable()
        Return _contenidoInstrumento.ObtenerUltimaVersion(idInstrumento)
    End Function

    Public Function ObtenerVersionesContenidoInstrumento(idInstrumento As Integer) As DataTable
        If idInstrumento <= 0 OrElse Not Permisos.TieneAccesoAlguno(
            "protocolo.ver", "protocolo.gestionar", "protocolo.testimonios") Then Return New DataTable()
        Return _contenidoInstrumento.ObtenerVersiones(idInstrumento)
    End Function

    Public Function GuardarContenidoInstrumento(idInstrumento As Integer,
                                                contenido As String,
                                                versionEsperada As Integer) As Respuesta
        If Not Permisos.TieneAcceso("protocolo.gestionar") Then
            Return Respuesta.Fallo("No tiene permiso para redactar instrumentos notariales.")
        End If
        Try
            Dim nuevaVersion As Integer = 0
            Dim motivo As String = String.Empty
            If Not _contenidoInstrumento.GuardarNuevaVersion(
                idInstrumento, contenido, versionEsperada, nuevaVersion, motivo) Then
                Return Respuesta.Fallo(motivo)
            End If
            Return New Respuesta With {
                .Exito = True,
                .Mensaje = "Contenido guardado como versión " & nuevaVersion.ToString() & ".",
                .ID = idInstrumento
            }
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As ArgumentException
            Return Respuesta.Fallo(ex.Message)
        Catch ex As MySqlException When ManejoErroresMySql.EsConflictoTransitorio(ex)
            RegistroErrores.Escribir("Protocolo - GuardarContenidoInstrumento - conflicto transitorio", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeReintento("No se pudo guardar el contenido de la escritura"))
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Protocolo - GuardarContenidoInstrumento - resultado incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As Exception
            RegistroErrores.Escribir("Protocolo - GuardarContenidoInstrumento", ex)
            Return Respuesta.Fallo("No se pudo guardar el contenido de la escritura. Verifique la conexión.")
        End Try
    End Function

    ' ------------------------------------------------------------------
    ' Comparecientes
    ' ------------------------------------------------------------------

    Public Function Comparecientes(idInstrumento As Integer) As DataTable
        If Not Permisos.TieneAccesoAlguno("protocolo.ver", "protocolo.gestionar", "protocolo.testimonios") Then Return New DataTable()
        If idInstrumento <= 0 Then Return New DataTable()
        Return _repositorio.Comparecientes(idInstrumento)
    End Function

    Public Function AgregarCompareciente(idInstrumento As Integer, idCliente As Integer, calidad As String) As Respuesta
        If Not Permisos.TieneAcceso("protocolo.gestionar") Then Return Respuesta.Fallo("No tiene permiso para gestionar el protocolo.")

        If idInstrumento <= 0 Then Return Respuesta.Fallo("Seleccione un instrumento.")
        If idCliente <= 0 Then Return Respuesta.Fallo("Seleccione un cliente.")
        If Not CalidadValida(calidad) Then Return Respuesta.Fallo("La calidad del compareciente no es válida.")

        Try
            _repositorio.AgregarCompareciente(idInstrumento, idCliente, calidad)
        Catch ex As MySqlException When ex.Number = 1062
            Return Respuesta.Fallo("Ese cliente ya está registrado con la misma calidad en el instrumento.")
        Catch ex As InvalidOperationException
            Return Respuesta.Fallo(ex.Message)
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As MySqlException When ManejoErroresMySql.EsConflictoTransitorio(ex)
            RegistroErrores.Escribir("Protocolo - AgregarCompareciente - conflicto transitorio de base de datos", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeReintento("No se pudo agregar el compareciente"))
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As Exception
            RegistroErrores.Escribir("Protocolo - AgregarCompareciente", ex)
            Return Respuesta.Fallo("No se pudo completar la operación del protocolo. Verifique la conexión y vuelva a intentarlo.")
        End Try

        Return Respuesta.Ok("Compareciente agregado.")
    End Function

    Private Function CalidadValida(calidad As String) As Boolean
        Select Case calidad
            Case "Otorgante", "Favorecido", "Testigo", "Intérprete"
                Return True
            Case Else
                Return False
        End Select
    End Function

    Public Function QuitarCompareciente(id As Integer) As Respuesta
        If Not Permisos.TieneAcceso("protocolo.gestionar") Then Return Respuesta.Fallo("No tiene permiso para gestionar el protocolo.")

        If id <= 0 Then Return Respuesta.Fallo("Seleccione un compareciente.")
        Try
            Dim filas As Integer = _repositorio.QuitarCompareciente(id)
            If filas = 0 Then Return Respuesta.Fallo("El compareciente ya no existe.")
            Return Respuesta.Ok("Compareciente eliminado.")
        Catch ex As InvalidOperationException
            Return Respuesta.Fallo(ex.Message)
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As MySqlException When ManejoErroresMySql.EsConflictoTransitorio(ex)
            RegistroErrores.Escribir("Protocolo - QuitarCompareciente - conflicto transitorio de base de datos", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeReintento("No se pudo quitar el compareciente"))
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As Exception
            RegistroErrores.Escribir("Protocolo - QuitarCompareciente", ex)
            Return Respuesta.Fallo("No se pudo completar la operación del protocolo. Verifique la conexión y vuelva a intentarlo.")
        End Try
    End Function

    Public Function ClientesCombo() As DataTable
        If Not Permisos.TieneAccesoAlguno("protocolo.ver", "protocolo.gestionar") Then Return New DataTable()
        Return _repositorio.ClientesCombo()
    End Function

    ' ------------------------------------------------------------------
    ' Testimonios
    ' ------------------------------------------------------------------

    Public Function Testimonios(idLibro As Integer) As DataTable
        ' Quien puede expedir testimonios debe poder consultar su historial,
        ' incluso si no dispone del permiso general de lectura del protocolo.
        If Not Permisos.TieneAccesoAlguno("protocolo.ver", "protocolo.gestionar", "protocolo.testimonios") OrElse idLibro <= 0 Then
            Return New DataTable()
        End If
        Return _repositorio.Testimonios(idLibro)
    End Function

    Public Function ExpedirTestimonio(idInstrumento As Integer, tipo As String, fecha As Date, destinatario As String) As Respuesta
        If Not Permisos.TieneAcceso("protocolo.testimonios") Then Return Respuesta.Fallo("No tiene permiso para expedir testimonios.")

        If idInstrumento <= 0 Then Return Respuesta.Fallo("Seleccione un instrumento.")
        If String.IsNullOrWhiteSpace(destinatario) Then Return Respuesta.Fallo("Indique el destinatario del testimonio.")
        If destinatario.Trim().Length > 200 Then Return Respuesta.Fallo("El destinatario no puede superar 200 caracteres.")
        If tipo <> "Primer" AndAlso tipo <> "Ulterior" Then Return Respuesta.Fallo("El tipo de testimonio no es válido.")
        If fecha = Date.MinValue OrElse fecha.Date.Year < 1000 Then Return Respuesta.Fallo("La fecha de expedición debe ser igual o posterior al 01/01/1000.")
        If fecha.Date > Date.Today Then Return Respuesta.Fallo("La fecha de expedición no puede ser futura.")

        Try
            Dim instrumento As DataTable = _repositorio.ObtenerInstrumento(idInstrumento)
            If instrumento.Rows.Count = 0 Then Return Respuesta.Fallo("El instrumento no existe.")
            If Convert.ToString(instrumento.Rows(0)("Estado")) = "Anulado" Then
                Return Respuesta.Fallo("No se pueden expedir testimonios de un instrumento anulado.")
            End If
            If fecha.Date < Convert.ToDateTime(instrumento.Rows(0)("Fecha_Hora_Otorgamiento")).Date Then
                Return Respuesta.Fallo("La fecha del testimonio no puede ser anterior al otorgamiento.")
            End If

            _repositorio.InsertarTestimonio(idInstrumento, tipo, fecha.Date, destinatario.Trim())
        Catch ex As InvalidOperationException
            Return Respuesta.Fallo(ex.Message)
        Catch ex As ArgumentException
            Return Respuesta.Fallo(ex.Message)
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As MySqlException When ManejoErroresMySql.EsConflictoTransitorio(ex)
            RegistroErrores.Escribir("Protocolo - ExpedirTestimonio - conflicto transitorio de base de datos", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeReintento("No se pudo expedir el testimonio"))
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As Exception
            RegistroErrores.Escribir("Protocolo - ExpedirTestimonio", ex)
            Return Respuesta.Fallo("No se pudo completar la operación del protocolo. Verifique la conexión y vuelva a intentarlo.")
        End Try
        Return Respuesta.Ok("Testimonio registrado correctamente.")
    End Function

    ' ------------------------------------------------------------------
    ' Índice
    ' ------------------------------------------------------------------

    Public Function IndiceLibro(idLibro As Integer) As DataTable
        ' La consulta del índice también es necesaria para quien tiene permiso
        ' de gestión, aunque no tenga asignado el permiso general de lectura.
        If Not Permisos.TieneAccesoAlguno("protocolo.ver", "protocolo.gestionar") OrElse idLibro <= 0 Then
            Return New DataTable()
        End If
        Return _repositorio.IndiceLibro(idLibro)
    End Function

    Public Function GenerarIndice(idLibro As Integer) As Respuesta
        If Not Permisos.TieneAcceso("protocolo.gestionar") Then Return Respuesta.Fallo("No tiene permiso para gestionar el protocolo.")
        If idLibro <= 0 Then Return Respuesta.Fallo("Seleccione un libro.")

        Try
            Dim libro As DataTable = _repositorio.ObtenerLibro(idLibro)
            If libro.Rows.Count = 0 Then Return Respuesta.Fallo("El libro no existe.")
            Dim estado As String = Convert.ToString(libro.Rows(0)("Estado"))
            If estado <> "Cerrado" AndAlso estado <> "Entregado" Then
                Return Respuesta.Fallo("El índice solo se puede preparar después del cierre del libro.")
            End If

            Dim indice As DataTable = _repositorio.IndiceLibro(idLibro)
            If indice.Rows.Count = 0 Then Return Respuesta.Fallo("El libro no tiene instrumentos para indexar.")

            ' Preparar los datos no equivale a generar el archivo. La marca
            ' persistente se registra únicamente después de exportar el CSV.
            Return Respuesta.Ok("Índice listo para exportar con " & indice.Rows.Count & " instrumento(s).")
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As Exception
            RegistroErrores.Escribir("Protocolo - GenerarIndice", ex)
            Return Respuesta.Fallo("No se pudo preparar el índice. Verifique la conexión y vuelva a intentarlo.")
        End Try
    End Function

    Public Function ConfirmarIndiceGenerado(idLibro As Integer, indiceEsperado As DataTable) As Respuesta
        If Not Permisos.TieneAcceso("protocolo.gestionar") Then Return Respuesta.Fallo("No tiene permiso para registrar la generación del índice.")
        If idLibro <= 0 Then Return Respuesta.Fallo("Seleccione un libro.")
        If indiceEsperado Is Nothing OrElse indiceEsperado.Rows.Count = 0 Then
            Return Respuesta.Fallo("Debe proporcionar el snapshot exacto que se exportó para confirmar el índice.")
        End If

        Try
            Dim libro As DataTable = _repositorio.ObtenerLibro(idLibro)
            If libro.Rows.Count = 0 Then Return Respuesta.Fallo("El libro no existe.")
            Dim estado As String = Convert.ToString(libro.Rows(0)("Estado"))
            If estado <> "Cerrado" AndAlso estado <> "Entregado" Then
                Return Respuesta.Fallo("El libro debe estar cerrado o entregado para registrar su índice.")
            End If
            If _repositorio.IndiceLibro(idLibro).Rows.Count = 0 Then
                Return Respuesta.Fallo("El libro no tiene instrumentos para indexar.")
            End If
            Dim resultadoMarca As Integer = _repositorio.MarcarIndiceGenerado(idLibro, indiceEsperado)
            If resultadoMarca = 0 Then
                Return Respuesta.Fallo("El índice cambió durante la exportación o el libro cambió de estado. Actualice los datos y vuelva a exportarlo.")
            End If
            If resultadoMarca = 2 Then
                Return Respuesta.Ok("La generación del índice ya estaba registrada y coincide con los datos actuales.")
            End If
            Return Respuesta.Ok("Generación del índice registrada correctamente.")
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As MySqlException When ManejoErroresMySql.EsConflictoTransitorio(ex)
            RegistroErrores.Escribir("Protocolo - ConfirmarIndiceGenerado - conflicto transitorio de base de datos", ex)
            Return Respuesta.Fallo("El CSV se exportó, pero no se pudo registrar la generación del índice por un conflicto de concurrencia o tiempo de espera. Actualice la información antes de reintentar el registro.")
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As Exception
            RegistroErrores.Escribir("Protocolo - ConfirmarIndiceGenerado", ex)
            Return Respuesta.Fallo("El CSV se exportó, pero no se pudo registrar la generación del índice. Verifique la conexión.")
        End Try
    End Function

End Class
