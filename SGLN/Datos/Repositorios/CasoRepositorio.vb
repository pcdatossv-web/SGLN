Imports System
Imports System.Data
Imports System.Collections.Generic
Imports MySql.Data.MySqlClient

''' <summary>
''' Acceso a datos de casos judiciales y actuaciones procesales.
''' </summary>
Public Class CasoRepositorio
    Inherits RepositorioBase

    ''' <summary>
    ''' Revalida la sesión una vez y consulta los permisos desde la matriz vigente.
    ''' </summary>
    Public Function Buscar(filtro As String) As DataTable
        If Not Permisos.TieneAcceso("casos.ver") Then Return New DataTable()
        Dim texto As String = If(filtro, "").Trim()
        Return Consultar(
            "SELECT c.ID, c.Numero_Expediente, CONCAT(cl.Nombres, ' ', cl.Apellidos) AS Cliente, " &
            "       c.Materia, IFNULL(j.Nombre, '') AS Juzgado, c.Estado, c.Fecha_Apertura " &
            "FROM Casos c " &
            "INNER JOIN Clientes cl ON cl.ID = c.ID_Cliente " &
            "LEFT JOIN Juzgados j ON j.ID = c.ID_Juzgado " &
            "WHERE (@filtro IS NULL OR c.Numero_Expediente LIKE @like " &
            "       OR cl.Nombres LIKE @like OR cl.Apellidos LIKE @like " &
            "       OR c.Materia LIKE @like OR IFNULL(j.Nombre, '') LIKE @like OR IFNULL(c.Responsable, '') LIKE @like OR IFNULL(c.Descripcion, '') LIKE @like) " &
            "ORDER BY c.Fecha_Apertura DESC, c.Numero_Expediente",
            Sub(comando As MySqlCommand)
                Parametro(comando, "@filtro", texto)
                Parametro(comando, "@like", "%" & texto & "%")
            End Sub)
    End Function

    ''' <summary>
    ''' Comprueba una referencia de caso sin conceder acceso general al expediente.
    ''' Solo se usa al vincular documentos y no devuelve datos del caso.
    ''' </summary>
    Public Function ExisteParaVinculoDocumento(id As Integer) As Boolean
        If id <= 0 OrElse Not Permisos.TieneAccesoAlguno("documentos.importar", "documentos.metadatos") Then Return False
        Return Consultar("SELECT ID FROM Casos WHERE ID = @id",
            Sub(comando As MySqlCommand)
                Parametro(comando, "@id", id)
            End Sub).Rows.Count > 0
    End Function

    Public Function Obtener(id As Integer) As DataTable
        If id <= 0 OrElse Not Permisos.TieneAcceso("casos.ver") Then Return New DataTable()
        Return Consultar(
            "SELECT c.*, CONCAT(cl.Nombres, ' ', cl.Apellidos) AS Cliente " &
            "FROM Casos c INNER JOIN Clientes cl ON cl.ID = c.ID_Cliente " &
            "WHERE c.ID = @id",
            Sub(comando As MySqlCommand)
                Parametro(comando, "@id", id)
            End Sub)
    End Function

    Public Function Insertar(caso As Caso) As Integer
        If Not Permisos.TieneAcceso("casos.gestionar") Then Throw New UnauthorizedAccessException("No tiene permiso para gestionar casos.")
        If caso Is Nothing Then Throw New ArgumentNullException(NameOf(caso))
        If caso.ID <> 0 Then Throw New ArgumentException("Para insertar un caso nuevo, el identificador debe ser cero.", NameOf(caso))
        If Not String.Equals(caso.Estado, "Activo", StringComparison.Ordinal) Then
            Throw New InvalidOperationException("Un expediente nuevo debe iniciar en estado Activo.")
        End If
        ValidarDatosCaso(caso)
        Return EnTransaccion(
            Function(conexion As MySqlConnection, transaccion As MySqlTransaction) As Integer
                ValidarClienteActivo(conexion, transaccion, caso.IDCliente)

                ' El número de expediente y el juzgado forman la identidad de negocio.
                ' <=> compara también NULL: evita que un reintento tras un COMMIT cuya
                ' respuesta se perdió cree un segundo expediente sin juzgado asignado.
                Using consultarExistente As New MySqlCommand(
                    "SELECT ID, ID_Cliente, Materia, Descripcion, Estado, Fecha_Apertura, Responsable " &
                    "FROM Casos WHERE Numero_Expediente = @expediente AND ID_Juzgado <=> @juzgado " &
                    "FOR UPDATE",
                    conexion, transaccion)
                    Parametro(consultarExistente, "@expediente", caso.NumeroExpediente)
                    Parametro(consultarExistente, "@juzgado",
                        If(caso.IDJuzgado.HasValue, CObj(caso.IDJuzgado.Value), DBNull.Value))
                    Using lector As MySqlDataReader = consultarExistente.ExecuteReader()
                        If lector.Read() Then
                            Dim mismoRegistro As Boolean =
                                Convert.ToInt32(lector("ID_Cliente")) = caso.IDCliente AndAlso
                                String.Equals(Convert.ToString(lector("Materia")), caso.Materia, StringComparison.Ordinal) AndAlso
                                String.Equals(If(lector.IsDBNull(lector.GetOrdinal("Descripcion")), "", Convert.ToString(lector("Descripcion"))),
                                              If(caso.Descripcion, ""), StringComparison.Ordinal) AndAlso
                                String.Equals(Convert.ToString(lector("Estado")), caso.Estado, StringComparison.Ordinal) AndAlso
                                Convert.ToDateTime(lector("Fecha_Apertura")).Date = caso.FechaApertura.Date AndAlso
                                String.Equals(If(lector.IsDBNull(lector.GetOrdinal("Responsable")), "", Convert.ToString(lector("Responsable"))),
                                              If(caso.Responsable, ""), StringComparison.Ordinal)
                            Dim idExistente As Integer = Convert.ToInt32(lector("ID"))
                            If lector.Read() Then
                                Throw New InvalidOperationException(
                                    "Hay más de un expediente con ese número y juzgado. Revise las duplicidades existentes antes de continuar.")
                            End If
                            If mismoRegistro Then Return idExistente
                            Throw New InvalidOperationException(
                                "Ya existe un expediente con ese número y juzgado, pero sus datos son distintos. Verifique el registro antes de continuar.")
                        End If
                    End Using
                End Using

                Dim nuevoId As Integer = InsertarYObtenerId(conexion, transaccion,
                    "INSERT INTO Casos (ID_Cliente, Numero_Expediente, Materia, ID_Juzgado, Descripcion, Estado, Fecha_Apertura, Responsable) " &
                    "VALUES (@cliente, @expediente, @materia, @juzgado, @descripcion, @estado, @apertura, @responsable)",
                    Sub(comando As MySqlCommand)
                        AgregarParametros(comando, caso)
                    End Sub)
                AuditarEnTransaccion(conexion, transaccion, "CREAR", "Casos", nuevoId, "Expediente judicial registrado")
                Return nuevoId
            End Function)
    End Function

    Public Function Actualizar(caso As Caso) As Integer
        If Not Permisos.TieneAcceso("casos.gestionar") Then Throw New UnauthorizedAccessException("No tiene permiso para gestionar casos.")
        If caso Is Nothing OrElse caso.ID <= 0 Then Throw New ArgumentException("El caso seleccionado no es válido.", NameOf(caso))
        ValidarDatosCaso(caso)
        Return EnTransaccion(
            Function(conexion As MySqlConnection, transaccion As MySqlTransaction) As Integer
                Dim clienteActual As Integer = 0
                Dim expedienteActual As String = Nothing
                Dim estadoActual As String = Nothing
                Using comandoExiste As New MySqlCommand(
                    "SELECT ID_Cliente, Numero_Expediente, Estado FROM Casos WHERE ID = @id FOR UPDATE",
                    conexion, transaccion)
                    Parametro(comandoExiste, "@id", caso.ID)
                    Using lector As MySqlDataReader = comandoExiste.ExecuteReader()
                        If Not lector.Read() Then Return 0
                        clienteActual = Convert.ToInt32(lector("ID_Cliente"))
                        expedienteActual = Convert.ToString(lector("Numero_Expediente"))
                        estadoActual = Convert.ToString(lector("Estado"))
                    End Using
                End Using

                If caso.IDCliente <> clienteActual Then
                    ValidarClienteActivo(conexion, transaccion, caso.IDCliente)
                End If

                ' El estado del expediente sigue un flujo controlado. No se permite
                ' saltar etapas ni reabrir expedientes cerrados/archivados mediante
                ' la edición general; una reapertura requiere un procedimiento formal.
                ValidarTransicionEstado(estadoActual, caso.Estado)

                ' No cerrar ni archivar un expediente mientras conserve plazos
                ' pendientes o vencidos: primero deben regularizarse como cumplidos.
                If String.Equals(caso.Estado, "Cerrado", StringComparison.OrdinalIgnoreCase) OrElse
                   String.Equals(caso.Estado, "Archivado", StringComparison.OrdinalIgnoreCase) Then
                    Using comandoPendientes As New MySqlCommand(
                        "SELECT COUNT(*) FROM Actuaciones_Procesales " &
                        "WHERE ID_Caso = @id AND Estado IN ('Pendiente', 'Vencido')",
                        conexion, transaccion)
                        Parametro(comandoPendientes, "@id", caso.ID)
                        If Convert.ToInt32(comandoPendientes.ExecuteScalar()) > 0 Then
                            Throw New InvalidOperationException(
                                "No se puede cerrar ni archivar el expediente mientras tenga plazos pendientes o vencidos. Regularice primero las actuaciones.")
                        End If
                    End Using
                End If

                Dim referenciasHistoricas As Integer
                Using comandoReferencias As New MySqlCommand(
                    "SELECT " &
                    " (SELECT COUNT(*) FROM Actuaciones_Procesales WHERE ID_Caso = @idActuaciones) + " &
                    " (SELECT COUNT(*) FROM Documentos WHERE ID_Caso = @idDocumentos) + " &
                    " (SELECT COUNT(*) FROM Operaciones_LDAFT WHERE ID_Caso = @idOperaciones)",
                    conexion, transaccion)
                    Parametro(comandoReferencias, "@idActuaciones", caso.ID)
                    Parametro(comandoReferencias, "@idDocumentos", caso.ID)
                    Parametro(comandoReferencias, "@idOperaciones", caso.ID)
                    referenciasHistoricas = Convert.ToInt32(comandoReferencias.ExecuteScalar())
                End Using

                If referenciasHistoricas > 0 AndAlso
                   (caso.IDCliente <> clienteActual OrElse
                    Not String.Equals(If(caso.NumeroExpediente, "").Trim(), expedienteActual,
                                      StringComparison.OrdinalIgnoreCase)) Then
                    Throw New InvalidOperationException(
                        "No se puede cambiar el cliente ni el número de expediente de un caso con actuaciones, documentos u operaciones históricas. Use el procedimiento autorizado de rectificación.")
                End If

                Dim filas As Integer = Ejecutar(conexion, transaccion,
                    "UPDATE Casos SET ID_Cliente = @cliente, Numero_Expediente = @expediente, Materia = @materia, " &
                    "ID_Juzgado = @juzgado, Descripcion = @descripcion, Estado = @estado, Fecha_Apertura = @apertura, " &
                    "Responsable = @responsable WHERE ID = @id",
                    Sub(comando As MySqlCommand)
                        AgregarParametros(comando, caso)
                        Parametro(comando, "@id", caso.ID)
                    End Sub)
                If filas > 0 Then
                    Dim detalleAuditoria As String = "Datos del expediente actualizados"
                    If Not String.Equals(estadoActual, caso.Estado, StringComparison.Ordinal) Then
                        detalleAuditoria = "Cambio de estado del expediente: " & estadoActual & " -> " & caso.Estado
                    End If
                    AuditarEnTransaccion(conexion, transaccion, "MODIFICAR", "Casos", caso.ID, detalleAuditoria)
                    Return filas
                End If

                ' La fila ya fue localizada y bloqueada con SELECT ... FOR UPDATE.
                ' Cero filas afectadas significa que los valores no cambiaron,
                ' no que el caso haya desaparecido. No generar auditoría ficticia.
                Return 1
            End Function)
    End Function

    Public Function ActuacionesPorCaso(idCaso As Integer) As DataTable
        If idCaso <= 0 OrElse Not Permisos.TieneAcceso("casos.ver") Then Return New DataTable()
        Return Consultar(
            "SELECT a.ID, a.ID_Tipo_Actuacion, t.Nombre AS Tipo, a.Fecha_Notificacion, " &
            "       a.Plazo_Legal_Dias, a.Fecha_Vencimiento_Calculada, a.Estado, a.Observaciones, " &
            "       a.Fecha_Confirmacion, a.Usuario_Confirma " &
            "FROM Actuaciones_Procesales a " &
            "INNER JOIN Tipos_Actuacion t ON t.ID = a.ID_Tipo_Actuacion " &
            "WHERE a.ID_Caso = @id " &
            "ORDER BY a.Fecha_Notificacion DESC, a.ID DESC",
            Sub(comando As MySqlCommand)
                Parametro(comando, "@id", idCaso)
            End Sub)
    End Function

    Public Function GuardarActuacion(actuacion As ActuacionProcesal) As Integer
        If Not Permisos.TieneAcceso("casos.confirmar_plazo") Then Throw New UnauthorizedAccessException("No tiene permiso para confirmar plazos.")
        If actuacion Is Nothing Then Throw New ArgumentNullException(NameOf(actuacion))
        If actuacion.ID < 0 Then Throw New ArgumentException("El identificador de la actuación no es válido.", NameOf(actuacion))
        ValidarDatosActuacion(actuacion)
        actuacion.Observaciones = If(actuacion.Observaciones, "").Trim()
        Return EnTransaccion(
            Function(conexion As MySqlConnection, transaccion As MySqlTransaction) As Integer
                If actuacion.ID = 0 Then
                    ' La clave identifica el intento lógico, no los datos de negocio.
                    ' Consultarla antes de validar el estado actual permite reconocer
                    ' una inserción ya confirmada aunque el expediente haya cambiado después.
                    Dim idReconciliado As Integer = BuscarActuacionPorClaveEnTransaccion(
                        conexion, transaccion, actuacion)
                    If idReconciliado > 0 Then Return idReconciliado
                End If

                ' Bloquear el expediente antes de registrar o modificar actuaciones.
                ' Así se evita confirmar plazos sobre expedientes cerrados/archivados,
                ' incluso si otro usuario cambia el estado simultáneamente.
                ValidarCasoAdmiteActuaciones(conexion, transaccion, actuacion.IDCaso)
                ' El catálogo puede cambiar después de cargar el formulario. Revalidar
                ' estado y materia bajo bloqueo para impedir tipos inactivos o ajenos
                ' a la materia del expediente, incluso ante llamadas directas al repo.
                ValidarTipoActuacion(conexion, transaccion, actuacion.IDTipoActuacion, actuacion.IDCaso)

                If actuacion.ID = 0 Then
                    Dim nuevoId As Integer = InsertarYObtenerId(conexion, transaccion,
                        "INSERT INTO Actuaciones_Procesales (ID_Caso, ID_Tipo_Actuacion, Fecha_Notificacion, " &
                        "Plazo_Legal_Dias, Fecha_Vencimiento_Calculada, Estado, Fecha_Confirmacion, Usuario_Confirma, Observaciones, Clave_Idempotencia) " &
                        "VALUES (@caso, @tipo, @notificacion, @plazo, @vencimiento, 'Pendiente', NOW(), @usuario, @observaciones, @clave)",
                        Sub(comando As MySqlCommand)
                            AgregarParametrosActuacion(comando, actuacion)
                            Parametro(comando, "@clave", actuacion.ClaveIdempotencia)
                        End Sub)
                    AuditarEnTransaccion(conexion, transaccion, "CONFIRMAR PLAZO", "Actuaciones_Procesales", nuevoId,
                        "Vencimiento " & If(actuacion.FechaVencimiento.HasValue, actuacion.FechaVencimiento.Value.ToString("dd/MM/yyyy"), "N/D"))
                    Return nuevoId
                End If

                ' Bloquear y comprobar la existencia antes de actualizar. Sin esta
                ' comprobación, un ID inexistente podía devolverse como exitoso.
                Dim casoActual As Integer
                Dim estadoActual As String = ""
                Dim tipoAnterior As Integer
                Dim fechaAnterior As Date
                Dim plazoAnterior As Integer
                Dim vencimientoAnterior As Nullable(Of Date) = Nothing
                Using comandoExiste As New MySqlCommand(
                    "SELECT ID_Caso, Estado, ID_Tipo_Actuacion, Fecha_Notificacion, " &
                    "Plazo_Legal_Dias, Fecha_Vencimiento_Calculada " &
                    "FROM Actuaciones_Procesales WHERE ID = @id FOR UPDATE",
                    conexion, transaccion)
                    Parametro(comandoExiste, "@id", actuacion.ID)
                    Using lector As MySqlDataReader = comandoExiste.ExecuteReader()
                        If Not lector.Read() Then Return 0
                        casoActual = Convert.ToInt32(lector("ID_Caso"))
                        estadoActual = Convert.ToString(lector("Estado"))
                        tipoAnterior = Convert.ToInt32(lector("ID_Tipo_Actuacion"))
                        fechaAnterior = Convert.ToDateTime(lector("Fecha_Notificacion"))
                        plazoAnterior = Convert.ToInt32(lector("Plazo_Legal_Dias"))
                        If Not Convert.IsDBNull(lector("Fecha_Vencimiento_Calculada")) Then
                            vencimientoAnterior = Convert.ToDateTime(lector("Fecha_Vencimiento_Calculada"))
                        End If
                    End Using
                End Using

                ' El ID de actuación no basta para identificar el contexto que
                ' la interfaz cree estar editando. Rechazar una petición cuyo
                ' caso no coincide evita aplicar datos de un expediente a otro
                ' por formularios obsoletos o identificadores manipulados.
                If casoActual <> actuacion.IDCaso Then
                    Throw New InvalidOperationException(
                        "La actuación seleccionada no pertenece al caso indicado. Actualice la lista e inténtelo de nuevo.")
                End If

                ' El bloqueo anterior permite comprobar el estado antes de escribir.
                ' MySQL puede devolver 0 filas afectadas cuando los valores no cambian;
                ' eso no significa que la confirmación no haya ocurrido.
                If Not String.Equals(estadoActual, "Pendiente", StringComparison.Ordinal) AndAlso
                   Not String.Equals(estadoActual, "Vencido", StringComparison.Ordinal) Then
                    Return 0
                End If

                Ejecutar(conexion, transaccion,
                    "UPDATE Actuaciones_Procesales SET ID_Tipo_Actuacion = @tipo, Fecha_Notificacion = @notificacion, " &
                    "Plazo_Legal_Dias = @plazo, Fecha_Vencimiento_Calculada = @vencimiento, " &
                    "Estado = CASE WHEN @vencimiento < @hoy THEN 'Vencido' ELSE 'Pendiente' END, " &
                    "Fecha_Confirmacion = NOW(), Usuario_Confirma = @usuario, Observaciones = @observaciones " &
                    "WHERE ID = @id AND Estado IN ('Pendiente', 'Vencido')",
                    Sub(comando As MySqlCommand)
                        AgregarParametrosActuacion(comando, actuacion)
                        Parametro(comando, "@hoy", Date.Today)
                        Parametro(comando, "@id", actuacion.ID)
                    End Sub)

                ' La confirmación es un evento de negocio: se audita aun si MySQL
                ' informa cero filas modificadas porque los valores ya coincidían.
                Dim vencimientoAnteriorTexto As String =
                    If(vencimientoAnterior.HasValue, vencimientoAnterior.Value.ToString("dd/MM/yyyy"), "N/D")
                Dim vencimientoNuevoTexto As String =
                    If(actuacion.FechaVencimiento.HasValue, actuacion.FechaVencimiento.Value.ToString("dd/MM/yyyy"), "N/D")
                Dim detalleAuditoria As String =
                    "Rectificación de actuación. Tipo: " & tipoAnterior.ToString() & " -> " &
                    actuacion.IDTipoActuacion.ToString() & "; notificación: " &
                    fechaAnterior.ToString("dd/MM/yyyy") & " -> " &
                    actuacion.FechaNotificacion.ToString("dd/MM/yyyy") & "; plazo hábil: " &
                    plazoAnterior.ToString() & " -> " & actuacion.PlazoLegalDias.ToString() &
                    "; vencimiento: " & vencimientoAnteriorTexto & " -> " & vencimientoNuevoTexto &
                    "; estado: " & estadoActual & " -> " &
                    If(actuacion.FechaVencimiento.HasValue AndAlso actuacion.FechaVencimiento.Value.Date < Date.Today,
                       "Vencido", "Pendiente")
                AuditarEnTransaccion(conexion, transaccion, "CONFIRMAR PLAZO", "Actuaciones_Procesales",
                    actuacion.ID, detalleAuditoria)
                Return actuacion.ID
            End Function)
    End Function

    ''' <summary>
    ''' Reconciliación por UUID: solo devuelve el ID si el contenido y el usuario
    ''' coinciden exactamente. Una clave reutilizada con datos distintos es conflicto.
    ''' </summary>
    Public Function ReconciliarActuacion(actuacion As ActuacionProcesal) As Integer
        If Not Permisos.TieneAcceso("casos.confirmar_plazo") Then Throw New UnauthorizedAccessException("No tiene permiso para consultar actuaciones.")
        If actuacion Is Nothing OrElse String.IsNullOrWhiteSpace(actuacion.ClaveIdempotencia) Then Return 0
        Dim tabla As DataTable = Consultar(
            "SELECT ID, ID_Caso, ID_Tipo_Actuacion, Fecha_Notificacion, Plazo_Legal_Dias, " &
            "Fecha_Vencimiento_Calculada, Observaciones, Usuario_Confirma " &
            "FROM Actuaciones_Procesales WHERE Clave_Idempotencia = @clave",
            Sub(comando As MySqlCommand)
                Parametro(comando, "@clave", actuacion.ClaveIdempotencia)
            End Sub)
        If tabla.Rows.Count = 0 Then Return 0
        If tabla.Rows.Count <> 1 Then Throw New InvalidOperationException("La clave de idempotencia está duplicada. Requiere revisión administrativa.")
        Dim fila As DataRow = tabla.Rows(0)
        Dim coincide As Boolean =
            Convert.ToInt32(fila("ID_Caso")) = actuacion.IDCaso AndAlso
            Convert.ToInt32(fila("ID_Tipo_Actuacion")) = actuacion.IDTipoActuacion AndAlso
            Convert.ToDateTime(fila("Fecha_Notificacion")).Date = actuacion.FechaNotificacion.Date AndAlso
            Convert.ToInt32(fila("Plazo_Legal_Dias")) = actuacion.PlazoLegalDias AndAlso
            Not Convert.IsDBNull(fila("Fecha_Vencimiento_Calculada")) AndAlso
            String.Equals(Convert.ToString(fila("Observaciones")), If(actuacion.Observaciones, "").Trim(), StringComparison.Ordinal) AndAlso
            String.Equals(Convert.ToString(fila("Usuario_Confirma")), Sesion.NombreUsuario, StringComparison.Ordinal)
        If Not coincide Then Throw New InvalidOperationException("La clave de confirmación ya está asociada a otra actuación o a datos distintos. No repita la operación; revise el historial.")
        ' La fecha calculada es un resultado derivado: conservar la que se persistió
        ' originalmente, aunque el calendario de feriados haya cambiado desde entonces.
        actuacion.FechaVencimiento = Convert.ToDateTime(fila("Fecha_Vencimiento_Calculada")).Date
        Return Convert.ToInt32(fila("ID"))
    End Function

    Private Function BuscarActuacionPorClaveEnTransaccion(conexion As MySqlConnection,
                                                           transaccion As MySqlTransaction,
                                                           actuacion As ActuacionProcesal) As Integer
        Dim clave As Guid
        If Not Guid.TryParse(If(actuacion.ClaveIdempotencia, ""), clave) OrElse clave = Guid.Empty Then
            Throw New ArgumentException("La clave de idempotencia de la actuación debe ser un UUID válido.", NameOf(actuacion))
        End If
        Using comando As New MySqlCommand(
            "SELECT ID, ID_Caso, ID_Tipo_Actuacion, Fecha_Notificacion, Plazo_Legal_Dias, " &
            "Fecha_Vencimiento_Calculada, Observaciones, Usuario_Confirma " &
            "FROM Actuaciones_Procesales WHERE Clave_Idempotencia = @clave FOR UPDATE",
            conexion, transaccion)
            Parametro(comando, "@clave", actuacion.ClaveIdempotencia)
            Using lector As MySqlDataReader = comando.ExecuteReader()
                If Not lector.Read() Then Return 0
                Dim coincide As Boolean =
                    Convert.ToInt32(lector("ID_Caso")) = actuacion.IDCaso AndAlso
                    Convert.ToInt32(lector("ID_Tipo_Actuacion")) = actuacion.IDTipoActuacion AndAlso
                    Convert.ToDateTime(lector("Fecha_Notificacion")).Date = actuacion.FechaNotificacion.Date AndAlso
                    Convert.ToInt32(lector("Plazo_Legal_Dias")) = actuacion.PlazoLegalDias AndAlso
                    Not Convert.IsDBNull(lector("Fecha_Vencimiento_Calculada")) AndAlso
                    String.Equals(Convert.ToString(lector("Observaciones")), If(actuacion.Observaciones, "").Trim(), StringComparison.Ordinal) AndAlso
                    String.Equals(Convert.ToString(lector("Usuario_Confirma")), Sesion.NombreUsuario, StringComparison.Ordinal)
                If Not coincide Then Throw New InvalidOperationException("La clave de confirmación ya está asociada a otra actuación o a datos distintos. No repita la operación; revise el historial.")
                actuacion.FechaVencimiento = Convert.ToDateTime(lector("Fecha_Vencimiento_Calculada")).Date
                Return Convert.ToInt32(lector("ID"))
            End Using
        End Using
    End Function

    Public Function MarcarVencidas() As Integer
        If Not Permisos.TieneAcceso("casos.cumplir_plazo") Then Throw New UnauthorizedAccessException("No tiene permiso para actualizar plazos.")
        Return EnTransaccion(
            Function(conexion As MySqlConnection, transaccion As MySqlTransaction) As Integer
                ' Usar la fecha local de la aplicación evita que la zona horaria
                ' del servidor MySQL adelante o retrase el vencimiento respecto
                ' de la fecha que ve el usuario en el sistema.
                Dim fechaLocal As Date = Date.Today
                Dim ids As New List(Of Integer)()

                ' Bloquear las filas candidatas y conservar sus identificadores.
                ' La actualización y la auditoría individual se ejecutan en la
                ' misma transacción para no dejar estados sin trazabilidad.
                Using comando As New MySqlCommand(
                    "SELECT ID FROM Actuaciones_Procesales " &
                    "WHERE Estado = 'Pendiente' AND Fecha_Vencimiento_Calculada IS NOT NULL " &
                    "AND Fecha_Vencimiento_Calculada < @hoy ORDER BY ID FOR UPDATE",
                    conexion, transaccion)
                    Parametro(comando, "@hoy", fechaLocal)
                    Using lector As MySqlDataReader = comando.ExecuteReader()
                        While lector.Read()
                            ids.Add(Convert.ToInt32(lector("ID")))
                        End While
                    End Using
                End Using

                Dim actualizados As Integer = 0
                For Each idActuacion As Integer In ids
                    Dim filas As Integer = Ejecutar(conexion, transaccion,
                        "UPDATE Actuaciones_Procesales SET Estado = 'Vencido' " &
                        "WHERE ID = @id AND Estado = 'Pendiente' " &
                        "AND Fecha_Vencimiento_Calculada IS NOT NULL " &
                        "AND Fecha_Vencimiento_Calculada < @hoy",
                        Sub(comando As MySqlCommand)
                            Parametro(comando, "@id", idActuacion)
                            Parametro(comando, "@hoy", fechaLocal)
                        End Sub)

                    If filas > 0 Then
                        actualizados += filas
                        AuditarEnTransaccion(conexion, transaccion, "ACTUALIZAR",
                            "Actuaciones_Procesales", idActuacion,
                            "Estado actualizado automáticamente de Pendiente a Vencido; fecha de corte: " &
                            fechaLocal.ToString("dd/MM/yyyy"))
                    End If
                Next

                Return actualizados
            End Function)
    End Function

    Public Function MarcarCumplida(id As Integer) As Integer
        If Not Permisos.TieneAcceso("casos.cumplir_plazo") Then Throw New UnauthorizedAccessException("No tiene permiso para marcar plazos cumplidos.")
        If id <= 0 Then Return 0
        Return EnTransaccion(
            Function(conexion As MySqlConnection, transaccion As MySqlTransaction) As Integer
                ' Marcar como cumplida registra un hecho que pudo ocurrir antes
                ' del cierre del expediente; por eso se permite regularizar una
                ' actuación pendiente aunque el expediente ya esté cerrado.
                ' Bloquear la fila permite auditar el estado y vencimiento reales
                ' que se están regularizando, sin depender de datos enviados por UI.
                Dim estadoAnterior As String = ""
                Dim vencimientoAnterior As Nullable(Of Date) = Nothing
                Using comandoExiste As New MySqlCommand(
                    "SELECT Estado, Fecha_Vencimiento_Calculada " &
                    "FROM Actuaciones_Procesales WHERE ID = @id FOR UPDATE",
                    conexion, transaccion)
                    Parametro(comandoExiste, "@id", id)
                    Using lector As MySqlDataReader = comandoExiste.ExecuteReader()
                        If Not lector.Read() Then Return 0
                        estadoAnterior = Convert.ToString(lector("Estado"))
                        If Not Convert.IsDBNull(lector("Fecha_Vencimiento_Calculada")) Then
                            vencimientoAnterior = Convert.ToDateTime(lector("Fecha_Vencimiento_Calculada"))
                        End If
                    End Using
                End Using

                If Not String.Equals(estadoAnterior, "Pendiente", StringComparison.Ordinal) AndAlso
                   Not String.Equals(estadoAnterior, "Vencido", StringComparison.Ordinal) Then
                    Return 0
                End If

                Dim filas As Integer = Ejecutar(conexion, transaccion,
                    "UPDATE Actuaciones_Procesales SET Estado = 'Cumplido' " &
                    "WHERE ID = @id AND Estado IN ('Pendiente', 'Vencido')",
                    Sub(comando As MySqlCommand)
                        Parametro(comando, "@id", id)
                    End Sub)
                If filas > 0 Then
                    Dim vencimientoTexto As String =
                        If(vencimientoAnterior.HasValue,
                           vencimientoAnterior.Value.ToString("dd/MM/yyyy"), "N/D")
                    Dim detalle As String =
                        "Estado anterior: " & estadoAnterior &
                        "; vencimiento registrado: " & vencimientoTexto &
                        "; estado nuevo: Cumplido"
                    AuditarEnTransaccion(conexion, transaccion, "CUMPLIR PLAZO",
                        "Actuaciones_Procesales", id, detalle)
                End If
                Return filas
            End Function)
    End Function

    Public Function ClientesCombo() As DataTable
        If Not Permisos.TieneAccesoAlguno("casos.ver", "casos.gestionar") Then Return New DataTable()
        Return Consultar(
            "SELECT ID, CONCAT(Nombres, ' ', Apellidos) AS Nombre FROM Clientes " &
            "WHERE Activo = 1 ORDER BY Apellidos, Nombres")
    End Function

    ''' <summary>
    ''' Bloquea el expediente y verifica que admita nuevas actuaciones procesales.
    ''' Los expedientes suspendidos conservan sus plazos; cerrados y archivados no admiten nuevas actuaciones ni modificaciones. La regularización de plazos ya registrados se permite mediante MarcarCumplida.
    ''' </summary>
    Private Sub ValidarCasoAdmiteActuaciones(conexion As MySqlConnection,
                                             transaccion As MySqlTransaction,
                                             idCaso As Integer)
        If idCaso <= 0 Then Throw New InvalidOperationException("Seleccione un expediente válido.")

        Using comando As New MySqlCommand(
            "SELECT Estado FROM Casos WHERE ID = @id FOR UPDATE",
            conexion, transaccion)
            Parametro(comando, "@id", idCaso)
            Dim valor As Object = comando.ExecuteScalar()
            If valor Is Nothing OrElse Convert.IsDBNull(valor) Then
                Throw New InvalidOperationException("El expediente asociado ya no existe.")
            End If

            Dim estado As String = Convert.ToString(valor)
            If String.Equals(estado, "Cerrado", StringComparison.OrdinalIgnoreCase) OrElse
               String.Equals(estado, "Archivado", StringComparison.OrdinalIgnoreCase) Then
                Throw New InvalidOperationException(
                    "No se pueden registrar, modificar ni cumplir actuaciones en un expediente cerrado o archivado.")
            End If
        End Using
    End Sub

    ''' <summary>
    ''' Bloquea y valida el tipo de actuación frente al expediente.
    ''' Los tipos sin materia asignada son genéricos; los demás solo aplican
    ''' a expedientes de la misma materia.
    ''' </summary>
    Private Sub ValidarTipoActuacion(conexion As MySqlConnection,
                                     transaccion As MySqlTransaction,
                                     idTipo As Integer,
                                     idCaso As Integer)
        Using comando As New MySqlCommand(
            "SELECT t.Activo, t.Materia AS MateriaTipo, c.Materia AS MateriaCaso " &
            "FROM Tipos_Actuacion t " &
            "INNER JOIN Casos c ON c.ID = @caso " &
            "WHERE t.ID = @tipo FOR UPDATE",
            conexion, transaccion)
            Parametro(comando, "@caso", idCaso)
            Parametro(comando, "@tipo", idTipo)
            Using lector As MySqlDataReader = comando.ExecuteReader()
                If Not lector.Read() Then
                    Throw New InvalidOperationException("El tipo de actuación seleccionado ya no existe.")
                End If

                If Not Convert.ToBoolean(lector("Activo")) Then
                    Throw New InvalidOperationException("El tipo de actuación está desactivado. Actualice el catálogo y seleccione uno vigente.")
                End If

                If Not lector.IsDBNull(1) Then
                    Dim materiaTipo As String = Convert.ToString(lector("MateriaTipo")).Trim()
                    Dim materiaCaso As String = Convert.ToString(lector("MateriaCaso")).Trim()
                    If materiaTipo.Length > 0 AndAlso
                       Not String.Equals(materiaTipo, "General", StringComparison.OrdinalIgnoreCase) AndAlso
                       Not String.Equals(materiaTipo, materiaCaso, StringComparison.OrdinalIgnoreCase) Then
                        Throw New InvalidOperationException("El tipo de actuación no corresponde a la materia del expediente.")
                    End If
                End If
            End Using
        End Using
    End Sub

    ''' <summary>
    ''' Valida las transiciones permitidas para el ciclo de vida del expediente.
    ''' Activo y Suspendido pueden alternarse; ambos pueden cerrarse.
    ''' Solo un expediente Cerrado puede archivarse. Un expediente Archivado
    ''' es terminal. La reapertura de un expediente cerrado exige un flujo
    ''' independiente, con autorización y motivo documentado.
    ''' </summary>
    Private Sub ValidarTransicionEstado(estadoActual As String, estadoNuevo As String)
        If String.Equals(estadoActual, estadoNuevo, StringComparison.Ordinal) Then Return

        Dim permitida As Boolean = False
        Select Case If(estadoActual, "").Trim()
            Case "Activo"
                permitida = String.Equals(estadoNuevo, "Suspendido", StringComparison.Ordinal) OrElse
                            String.Equals(estadoNuevo, "Cerrado", StringComparison.Ordinal)
            Case "Suspendido"
                permitida = String.Equals(estadoNuevo, "Activo", StringComparison.Ordinal) OrElse
                            String.Equals(estadoNuevo, "Cerrado", StringComparison.Ordinal)
            Case "Cerrado"
                permitida = String.Equals(estadoNuevo, "Archivado", StringComparison.Ordinal)
            Case "Archivado"
                permitida = False
        End Select

        If Not permitida Then
            Throw New InvalidOperationException(
                "La transición de estado '" & If(estadoActual, "") & "' a '" & If(estadoNuevo, "") &
                "' no está permitida. Los expedientes cerrados o archivados requieren un procedimiento formal para cualquier reapertura.")
        End If
    End Sub

    Private Sub ValidarClienteActivo(conexion As MySqlConnection,
                                    transaccion As MySqlTransaction,
                                    idCliente As Integer)
        Using comando As New MySqlCommand(
            "SELECT Activo FROM Clientes WHERE ID = @id FOR UPDATE",
            conexion, transaccion)
            Parametro(comando, "@id", idCliente)
            Dim valor As Object = comando.ExecuteScalar()
            If valor Is Nothing OrElse Convert.IsDBNull(valor) Then
                Throw New InvalidOperationException("El cliente asociado al caso no existe.")
            End If
            If Convert.ToInt32(valor) <> 1 Then
                Throw New InvalidOperationException("No se pueden crear casos ni reasignar expedientes a clientes inactivos.")
            End If
        End Using
    End Sub

    Private Sub ValidarDatosCaso(caso As Caso)
        If caso.IDCliente <= 0 Then Throw New ArgumentException("Seleccione un cliente válido para el caso.", NameOf(caso))
        If caso.IDJuzgado.HasValue AndAlso caso.IDJuzgado.Value <= 0 Then
            Throw New ArgumentException("El juzgado seleccionado no es válido.", NameOf(caso))
        End If
        If String.IsNullOrWhiteSpace(caso.NumeroExpediente) OrElse caso.NumeroExpediente.Trim().Length > 80 Then
            Throw New ArgumentException("El número de expediente debe contener entre 1 y 80 caracteres.", NameOf(caso))
        End If
        If String.IsNullOrWhiteSpace(caso.Materia) OrElse caso.Materia.Trim().Length > 40 Then
            Throw New ArgumentException("La materia debe contener entre 1 y 40 caracteres.", NameOf(caso))
        End If
        If If(caso.Descripcion, "").Length > 1000 Then Throw New ArgumentException("La descripción no puede superar 1000 caracteres.", NameOf(caso))
        If If(caso.Responsable, "").Length > 120 Then Throw New ArgumentException("El responsable no puede superar 120 caracteres.", NameOf(caso))
        If Array.IndexOf(New String() {"Activo", "Suspendido", "Cerrado", "Archivado"}, If(caso.Estado, "")) < 0 Then
            Throw New ArgumentException("El estado del caso no es válido.", NameOf(caso))
        End If
        If caso.FechaApertura = Date.MinValue OrElse caso.FechaApertura.Date.Year < 1000 OrElse caso.FechaApertura.Date > Date.Today Then
            Throw New ArgumentException("La fecha de apertura no puede estar vacía ni ser futura.", NameOf(caso))
        End If
        caso.NumeroExpediente = caso.NumeroExpediente.Trim()
        caso.Materia = caso.Materia.Trim()
        caso.Descripcion = If(caso.Descripcion, "").Trim()
        caso.Responsable = If(caso.Responsable, "").Trim()
    End Sub

    Private Sub AgregarParametros(comando As MySqlCommand, caso As Caso)
        Parametro(comando, "@cliente", caso.IDCliente)
        Parametro(comando, "@expediente", caso.NumeroExpediente)
        Parametro(comando, "@materia", caso.Materia)
        Parametro(comando, "@juzgado", If(caso.IDJuzgado.HasValue, CObj(caso.IDJuzgado.Value), DBNull.Value))
        Parametro(comando, "@descripcion", caso.Descripcion)
        Parametro(comando, "@estado", caso.Estado)
        Parametro(comando, "@apertura", caso.FechaApertura)
        Parametro(comando, "@responsable", caso.Responsable)
    End Sub

    Private Sub ValidarDatosActuacion(actuacion As ActuacionProcesal)
        If actuacion.IDCaso <= 0 OrElse actuacion.IDTipoActuacion <= 0 Then
            Throw New ArgumentException("Seleccione un caso y un tipo de actuación válidos.", NameOf(actuacion))
        End If
        If actuacion.PlazoLegalDias <= 0 OrElse actuacion.PlazoLegalDias > CalculadoraDiasHabiles.MaxDiasHabilesPermitidos Then
            Throw New ArgumentException("El plazo legal debe estar entre 1 y " & CalculadoraDiasHabiles.MaxDiasHabilesPermitidos.ToString() & " días hábiles.", NameOf(actuacion))
        End If
        If actuacion.FechaNotificacion = Date.MinValue OrElse actuacion.FechaNotificacion.Date.Year < 1000 OrElse actuacion.FechaNotificacion.Date > Date.Today Then
            Throw New ArgumentException("La fecha de notificación no puede estar vacía ni ser futura.", NameOf(actuacion))
        End If
        If Not actuacion.FechaVencimiento.HasValue OrElse
           actuacion.FechaVencimiento.Value = Date.MinValue OrElse
           actuacion.FechaVencimiento.Value.Date.Year < 1000 OrElse
           actuacion.FechaVencimiento.Value.Date < actuacion.FechaNotificacion.Date Then
            Throw New ArgumentException("La fecha de vencimiento calculada no es válida.", NameOf(actuacion))
        End If
        If If(actuacion.Observaciones, "").Length > 500 Then
            Throw New ArgumentException("Las observaciones no pueden superar 500 caracteres.", NameOf(actuacion))
        End If
    End Sub

    Private Sub AgregarParametrosActuacion(comando As MySqlCommand, actuacion As ActuacionProcesal)
        Parametro(comando, "@caso", actuacion.IDCaso)
        Parametro(comando, "@tipo", actuacion.IDTipoActuacion)
        Parametro(comando, "@notificacion", actuacion.FechaNotificacion)
        Parametro(comando, "@plazo", actuacion.PlazoLegalDias)
        Parametro(comando, "@vencimiento", If(actuacion.FechaVencimiento.HasValue, CObj(actuacion.FechaVencimiento.Value), DBNull.Value))
        Parametro(comando, "@usuario", Sesion.NombreUsuario)
        Parametro(comando, "@observaciones", actuacion.Observaciones)
    End Sub

End Class
