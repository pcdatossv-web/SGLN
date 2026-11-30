Imports System
Imports System.Data
Imports MySql.Data.MySqlClient

''' <summary>
''' Acceso a datos de cumplimiento LDA/FT (operaciones) y derechos ARCO.
''' </summary>
Public Class CumplimientoRepositorio
    Inherits RepositorioBase

    ' ------------------------------------------------------------------
    ' Operaciones LDA/FT
    ' ------------------------------------------------------------------

    Public Function Operaciones(filtro As String) As DataTable
        If Not Permisos.TieneAccesoAlguno("cumplimiento.ver", "cumplimiento.operaciones", "cumplimiento.reportar_uif") Then Return New DataTable()
        Dim texto As String = If(filtro, "").Trim()

        Return Consultar(
            "SELECT o.ID, o.Tipo_Operacion, o.Monto, o.Moneda, o.Fecha_Operacion, o.Estado, " &
            "       o.Reportado_UIF, o.Fecha_Vencimiento_Analisis, o.Fecha_Vencimiento_Reporte, " &
            "       o.Fecha_Reporte, o.Descripcion, o.Observaciones, " &
            "       IFNULL(c.Numero_Expediente, '') AS Expediente, " &
            "       IFNULL(i.Numero_Escritura, 0) AS Escritura, o.ID_Caso, o.ID_Instrumento " &
            "FROM Operaciones_LDAFT o " &
            "LEFT JOIN Casos c ON c.ID = o.ID_Caso " &
            "LEFT JOIN Instrumentos i ON i.ID = o.ID_Instrumento " &
            "WHERE (@filtro IS NULL OR @filtro = '' " &
            "       OR o.Descripcion LIKE @like " &
            "       OR o.Tipo_Operacion LIKE @like " &
            "       OR o.Moneda LIKE @like " &
            "       OR o.Estado LIKE @like " &
            "       OR o.Observaciones LIKE @like " &
            "       OR IFNULL(c.Numero_Expediente, '') LIKE @like " &
            "       OR CAST(IFNULL(i.Numero_Escritura, 0) AS CHAR) LIKE @like) " &
            "ORDER BY o.Fecha_Operacion DESC, o.ID DESC",
            Sub(comando As MySqlCommand)
                Parametro(comando, "@filtro", texto)
                Parametro(comando, "@like", "%" & texto & "%")
            End Sub)
    End Function

    Public Function ObtenerOperacion(id As Integer) As DataTable
        If id <= 0 OrElse Not Permisos.TieneAccesoAlguno("cumplimiento.ver", "cumplimiento.operaciones", "cumplimiento.reportar_uif") Then Return New DataTable()
        Return Consultar(
            "SELECT * FROM Operaciones_LDAFT WHERE ID = @id",
            Sub(comando As MySqlCommand)
                Parametro(comando, "@id", id)
            End Sub)
    End Function

    ''' <summary>
    ''' Verifica y bloquea las referencias de una operación LDA/FT dentro de
    ''' la transacción de escritura. La validación superficial de IDs no basta:
    ''' el caso o instrumento debe existir al confirmar el registro.
    ''' Se admiten registros históricos aunque el caso esté cerrado o el
    ''' instrumento haya sido anulado.
    ''' </summary>
    Private Sub ValidarReferenciasOperacionEnTransaccion(conexion As MySqlConnection,
                                                         transaccion As MySqlTransaction,
                                                         idCaso As Integer?,
                                                         idInstrumento As Integer?)
        If idCaso.HasValue Then
            Using comando As New MySqlCommand(
                "SELECT ID FROM Casos WHERE ID = @id FOR UPDATE",
                conexion, transaccion)
                Parametro(comando, "@id", idCaso.Value)
                Dim valor As Object = comando.ExecuteScalar()
                If valor Is Nothing OrElse Convert.IsDBNull(valor) Then
                    Throw New InvalidOperationException("El caso asociado a la operación ya no existe.")
                End If
            End Using
        End If

        If idInstrumento.HasValue Then
            Using comando As New MySqlCommand(
                "SELECT ID FROM Instrumentos WHERE ID = @id FOR UPDATE",
                conexion, transaccion)
                Parametro(comando, "@id", idInstrumento.Value)
                Dim valor As Object = comando.ExecuteScalar()
                If valor Is Nothing OrElse Convert.IsDBNull(valor) Then
                    Throw New InvalidOperationException("El instrumento asociado a la operación ya no existe.")
                End If
            End Using
        End If
    End Sub

    Public Function InsertarOperacion(operacion As OperacionLdaft) As Integer
        If Not Permisos.TieneAcceso("cumplimiento.operaciones") Then Throw New UnauthorizedAccessException("No tiene permiso para gestionar operaciones LDA/FT.")
        If operacion Is Nothing Then Throw New ArgumentNullException(NameOf(operacion))
        If operacion.ID <> 0 Then Throw New ArgumentException("Para registrar una operación nueva, el identificador debe ser cero.", NameOf(operacion))
        Dim claveOperacion As Guid
        If Not Guid.TryParse(operacion.ClaveIdempotencia, claveOperacion) Then Throw New ArgumentException("La clave de idempotencia de la operación no es válida.", NameOf(operacion))
        operacion.ClaveIdempotencia = claveOperacion.ToString("D")
        ValidarDatosOperacion(operacion)
        NormalizarDatosOperacion(operacion)
        Return EnTransaccion(
            Function(conexion As MySqlConnection, transaccion As MySqlTransaction) As Integer
                ValidarReferenciasOperacionEnTransaccion(conexion, transaccion,
                    operacion.IDCaso, operacion.IDInstrumento)
                Dim nuevoId As Integer = InsertarYObtenerId(conexion, transaccion,
                    "INSERT INTO Operaciones_LDAFT (ID_Caso, ID_Instrumento, Tipo_Operacion, Monto, Moneda, " &
                    "Fecha_Operacion, Descripcion, Estado, Fecha_Vencimiento_Analisis, Fecha_Vencimiento_Reporte, Observaciones, Clave_Idempotencia) " &
                    "VALUES (@caso, @instrumento, @tipo, @monto, @moneda, @fecha, @descripcion, 'Registrada', @analisis, @reporte, @observaciones, @clave)",
                    Sub(comando As MySqlCommand)
                        AgregarParametrosOperacion(comando, operacion)
                        Parametro(comando, "@clave", operacion.ClaveIdempotencia)
                    End Sub)
                AuditarEnTransaccion(conexion, transaccion, "CREAR", "Operaciones_LDAFT", nuevoId,
                    "Operación LDA/FT registrada")
                Return nuevoId
            End Function)
    End Function

    ''' <summary>Reconoce un alta LDA/FT confirmada usando UUID y datos exactos.</summary>
    Public Function ReconciliarOperacion(operacion As OperacionLdaft) As Boolean
        If Not Permisos.TieneAcceso("cumplimiento.operaciones") Then Throw New UnauthorizedAccessException("No tiene permiso para consultar operaciones LDA/FT.")
        Dim clave As Guid
        If operacion Is Nothing OrElse Not Guid.TryParse(operacion.ClaveIdempotencia, clave) Then Return False
        If String.IsNullOrWhiteSpace(Sesion.NombreUsuario) Then
            Throw New UnauthorizedAccessException("No se pudo validar el usuario de la sesión.")
        End If
        Dim tabla As DataTable = Consultar(
            "SELECT o.*, (SELECT al.Usuario FROM Audit_Log al " &
            "WHERE al.Tabla_Afectada = 'Operaciones_LDAFT' AND al.ID_Registro = o.ID " &
            "AND al.Accion = 'CREAR' ORDER BY al.ID ASC LIMIT 1) AS Usuario_Creador " &
            "FROM Operaciones_LDAFT o WHERE o.Clave_Idempotencia = @clave",
            Sub(comando As MySqlCommand)
                Parametro(comando, "@clave", operacion.ClaveIdempotencia)
            End Sub)
        If tabla.Rows.Count <> 1 Then Return False
        Dim fila As DataRow = tabla.Rows(0)
        If fila.IsNull("Usuario_Creador") OrElse
           Not String.Equals(Convert.ToString(fila("Usuario_Creador")), Sesion.NombreUsuario, StringComparison.Ordinal) Then Return False
        Dim idCasoGuardado As Integer = If(fila.IsNull("ID_Caso"), 0, Convert.ToInt32(fila("ID_Caso")))
        Dim idInstrumentoGuardado As Integer = If(fila.IsNull("ID_Instrumento"), 0, Convert.ToInt32(fila("ID_Instrumento")))
        If idCasoGuardado <> If(operacion.IDCaso, 0) OrElse
           idInstrumentoGuardado <> If(operacion.IDInstrumento, 0) OrElse
           Convert.ToString(fila("Tipo_Operacion")) <> operacion.TipoOperacion OrElse
           Convert.ToDecimal(fila("Monto")) <> operacion.Monto OrElse
           Convert.ToString(fila("Moneda")) <> operacion.Moneda OrElse
           Convert.ToDateTime(fila("Fecha_Operacion")).Date <> operacion.FechaOperacion.Date OrElse
           If(fila.IsNull("Descripcion"), "", Convert.ToString(fila("Descripcion"))) <> If(operacion.Descripcion, "").Trim() OrElse
           If(fila.IsNull("Observaciones"), "", Convert.ToString(fila("Observaciones"))) <> If(operacion.Observaciones, "").Trim() Then Return False
        operacion.ID = Convert.ToInt32(fila("ID"))
        operacion.Estado = Convert.ToString(fila("Estado"))
        operacion.FechaVencimientoAnalisis = If(fila.IsNull("Fecha_Vencimiento_Analisis"), CType(Nothing, Date?), Convert.ToDateTime(fila("Fecha_Vencimiento_Analisis")).Date)
        operacion.FechaVencimientoReporte = If(fila.IsNull("Fecha_Vencimiento_Reporte"), CType(Nothing, Date?), Convert.ToDateTime(fila("Fecha_Vencimiento_Reporte")).Date)
        Return True
    End Function

    Public Function ActualizarOperacion(operacion As OperacionLdaft) As Integer
        If Not Permisos.TieneAcceso("cumplimiento.operaciones") Then Throw New UnauthorizedAccessException("No tiene permiso para gestionar operaciones LDA/FT.")
        If operacion Is Nothing OrElse operacion.ID <= 0 Then Throw New ArgumentException("La operación seleccionada no es válida.", NameOf(operacion))
        ValidarDatosOperacion(operacion)
        NormalizarDatosOperacion(operacion)
        Return EnTransaccion(
            Function(conexion As MySqlConnection, transaccion As MySqlTransaction) As Integer
                ' Serializar la edición con el reporte/descarte: el estado se
                ' vuelve a comprobar bajo bloqueo antes de validar las referencias.
                Using bloquear As New MySqlCommand(
                    "SELECT ID FROM Operaciones_LDAFT " &
                    "WHERE ID = @id AND Estado IN ('Registrada', 'En análisis') AND Reportado_UIF = 0 FOR UPDATE",
                    conexion, transaccion)
                    Parametro(bloquear, "@id", operacion.ID)
                    Dim idExistente As Object = bloquear.ExecuteScalar()
                    If idExistente Is Nothing OrElse Convert.IsDBNull(idExistente) Then Return 0
                End Using

                ValidarReferenciasOperacionEnTransaccion(conexion, transaccion,
                    operacion.IDCaso, operacion.IDInstrumento)

                Dim filas As Integer = Ejecutar(conexion, transaccion,
                    "UPDATE Operaciones_LDAFT SET ID_Caso = @caso, ID_Instrumento = @instrumento, " &
                    "Tipo_Operacion = @tipo, Monto = @monto, Moneda = @moneda, Fecha_Operacion = @fecha, " &
                    "Descripcion = @descripcion, Fecha_Vencimiento_Analisis = @analisis, " &
                    "Fecha_Vencimiento_Reporte = @reporte, Observaciones = @observaciones " &
                    "WHERE ID = @id AND Estado IN ('Registrada', 'En análisis') AND Reportado_UIF = 0",
                    Sub(comando As MySqlCommand)
                        AgregarParametrosOperacion(comando, operacion)
                        Parametro(comando, "@id", operacion.ID)
                    End Sub)
                If filas > 0 Then
                    AuditarEnTransaccion(conexion, transaccion, "MODIFICAR",
                        "Operaciones_LDAFT", operacion.ID,
                        "Datos de operación LDA/FT actualizados")
                    Return filas
                End If

                ' MySQL puede devolver cero filas afectadas cuando los valores
                ' enviados son idénticos. Distinguir ese caso de un cambio de
                ' estado concurrente para no informar un falso error al usuario.
                Using comprobar As New MySqlCommand(
                    "SELECT COUNT(*) FROM Operaciones_LDAFT " &
                    "WHERE ID = @id AND Estado IN ('Registrada', 'En análisis') AND Reportado_UIF = 0",
                    conexion, transaccion)
                    Parametro(comprobar, "@id", operacion.ID)
                    Return If(Convert.ToInt32(comprobar.ExecuteScalar()) > 0, 1, 0)
                End Using
            End Function)
    End Function

    Public Function MarcarReportada(id As Integer, fechaReporte As Date) As Integer
        If Not Permisos.TieneAcceso("cumplimiento.reportar_uif") Then Throw New UnauthorizedAccessException("No tiene permiso para reportar operaciones a la UIF.")
        If id <= 0 Then Return 0
        If fechaReporte = Date.MinValue OrElse fechaReporte.Date.Year < 1000 OrElse fechaReporte.Date > Date.Today Then
            Throw New ArgumentException("La fecha de reporte no puede estar vacía ni ser futura.", NameOf(fechaReporte))
        End If
        Return EnTransaccion(
            Function(conexion As MySqlConnection, transaccion As MySqlTransaction) As Integer
                Dim filas As Integer = Ejecutar(conexion, transaccion,
                    "UPDATE Operaciones_LDAFT SET Estado = 'Reportada', Reportado_UIF = 1, Fecha_Reporte = @fecha " &
                    "WHERE ID = @id AND Fecha_Operacion <= @fecha AND Estado IN ('Registrada', 'En análisis') AND Reportado_UIF = 0",
                    Sub(comando As MySqlCommand)
                        Parametro(comando, "@fecha", fechaReporte)
                        Parametro(comando, "@id", id)
                    End Sub)
                If filas > 0 Then AuditarEnTransaccion(conexion, transaccion, "REPORTAR UIF",
                    "Operaciones_LDAFT", id, "Reporte registrado el " & fechaReporte.ToString("dd/MM/yyyy"))
                Return filas
            End Function)
    End Function

    Public Function Descartar(id As Integer) As Integer
        If Not Permisos.TieneAcceso("cumplimiento.operaciones") Then Throw New UnauthorizedAccessException("No tiene permiso para gestionar operaciones LDA/FT.")
        If id <= 0 Then Return 0
        Return EnTransaccion(
            Function(conexion As MySqlConnection, transaccion As MySqlTransaction) As Integer
                Dim filas As Integer = Ejecutar(conexion, transaccion,
                    "UPDATE Operaciones_LDAFT SET Estado = 'Descartada' " &
                    "WHERE ID = @id AND Estado IN ('Registrada', 'En análisis') AND Reportado_UIF = 0",
                    Sub(comando As MySqlCommand)
                        Parametro(comando, "@id", id)
                    End Sub)
                If filas > 0 Then AuditarEnTransaccion(conexion, transaccion, "DESCARTAR",
                    "Operaciones_LDAFT", id, "Operación descartada")
                Return filas
            End Function)
    End Function

    ' ------------------------------------------------------------------
    ' Solicitudes ARCO
    ' ------------------------------------------------------------------

    Public Function SolicitudesArco(filtro As String) As DataTable
        If Not Permisos.TieneAccesoAlguno("cumplimiento.ver", "cumplimiento.arco") Then Return New DataTable()
        Dim texto As String = If(filtro, "").Trim()

        Return Consultar(
            "SELECT a.ID, a.ID_Cliente, CONCAT(cl.Nombres, ' ', cl.Apellidos) AS Cliente, " &
            "       a.Tipo_Derecho, a.Fecha_Solicitud, a.Fecha_Vencimiento, " &
            "       a.Fecha_Vencimiento_Prorroga, a.Prorroga_Aplicada, " &
            "       CASE WHEN a.Estado = 'Pendiente' AND a.Fecha_Respuesta IS NULL " &
            "         AND a.Prorroga_Aplicada = 1 AND a.Fecha_Vencimiento_Prorroga IS NULL " &
            "         THEN 'Revisar prórroga' " &
            "         WHEN a.Estado = 'Pendiente' AND a.Fecha_Respuesta IS NULL " &
            "         AND IF(a.Prorroga_Aplicada = 1, a.Fecha_Vencimiento_Prorroga, a.Fecha_Vencimiento) < @hoy " &
            "         THEN 'Vencida' ELSE a.Estado END AS Estado, " &
            "       a.Fecha_Respuesta, a.Detalle " &
            "FROM Solicitudes_ARCO a " &
            "INNER JOIN Clientes cl ON cl.ID = a.ID_Cliente " &
            "WHERE (@filtro IS NULL OR @filtro = '' " &
            "       OR CAST(a.ID AS CHAR) LIKE @like " &
            "       OR CONCAT(cl.Nombres, ' ', cl.Apellidos) LIKE @like " &
            "       OR cl.Nombres LIKE @like OR cl.Apellidos LIKE @like " &
            "       OR a.Tipo_Derecho LIKE @like OR a.Estado LIKE @like " &
            "       OR (CASE WHEN a.Estado = 'Pendiente' AND a.Fecha_Respuesta IS NULL " &
            "         AND a.Prorroga_Aplicada = 1 AND a.Fecha_Vencimiento_Prorroga IS NULL " &
            "         THEN 'Revisar prórroga' " &
            "         WHEN a.Estado = 'Pendiente' AND a.Fecha_Respuesta IS NULL " &
            "         AND IF(a.Prorroga_Aplicada = 1, a.Fecha_Vencimiento_Prorroga, a.Fecha_Vencimiento) < @hoy " &
            "         THEN 'Vencida' ELSE a.Estado END) LIKE @like " &
            "       OR a.Detalle LIKE @like) " &
            "ORDER BY a.Fecha_Solicitud DESC, a.ID DESC",
            Sub(comando As MySqlCommand)
                Parametro(comando, "@filtro", texto)
                Parametro(comando, "@like", "%" & texto & "%")
                Parametro(comando, "@hoy", Date.Today)
            End Sub)
    End Function

    Public Function ObtenerSolicitud(id As Integer) As DataTable
        If id <= 0 OrElse Not Permisos.TieneAccesoAlguno("cumplimiento.ver", "cumplimiento.arco") Then Return New DataTable()
        Return Consultar(
            "SELECT a.ID, a.ID_Cliente, a.Tipo_Derecho, a.Fecha_Solicitud, a.Fecha_Vencimiento, " &
            "a.Fecha_Vencimiento_Prorroga, a.Prorroga_Aplicada, " &
            "CASE WHEN a.Estado = 'Pendiente' AND a.Fecha_Respuesta IS NULL " &
            "  AND a.Prorroga_Aplicada = 1 AND a.Fecha_Vencimiento_Prorroga IS NULL " &
            "  THEN 'Revisar prórroga' " &
            "  WHEN a.Estado = 'Pendiente' AND a.Fecha_Respuesta IS NULL " &
            "  AND IF(a.Prorroga_Aplicada = 1, a.Fecha_Vencimiento_Prorroga, a.Fecha_Vencimiento) < @hoy " &
            "  THEN 'Vencida' ELSE a.Estado END AS Estado, " &
            "a.Fecha_Respuesta, a.Detalle " &
            "FROM Solicitudes_ARCO a WHERE a.ID = @id",
            Sub(comando As MySqlCommand)
                Parametro(comando, "@id", id)
                Parametro(comando, "@hoy", Date.Today)
            End Sub)
    End Function

    ''' <summary>
    ''' Comprueba y bloquea al titular de una solicitud ARCO dentro de la
    ''' transacción de alta. La solicitud debe conservarse aunque el cliente
    ''' esté inactivo; únicamente se exige que el registro exista.
    ''' </summary>
    Private Sub ValidarClienteSolicitudEnTransaccion(conexion As MySqlConnection,
                                                     transaccion As MySqlTransaction,
                                                     idCliente As Integer)
        Using comando As New MySqlCommand(
            "SELECT ID FROM Clientes WHERE ID = @id FOR UPDATE",
            conexion, transaccion)
            Parametro(comando, "@id", idCliente)
            Dim valor As Object = comando.ExecuteScalar()
            If valor Is Nothing OrElse Convert.IsDBNull(valor) Then
                Throw New InvalidOperationException("El cliente asociado a la solicitud ARCO ya no existe.")
            End If
        End Using
    End Sub

    Public Function InsertarSolicitud(solicitud As SolicitudArco) As Integer
        If Not Permisos.TieneAcceso("cumplimiento.arco") Then Throw New UnauthorizedAccessException("No tiene permiso para gestionar solicitudes ARCO.")
        If solicitud Is Nothing Then Throw New ArgumentNullException(NameOf(solicitud))
        If solicitud.ID <> 0 Then Throw New ArgumentException("Para registrar una solicitud nueva, el identificador debe ser cero.", NameOf(solicitud))
        Dim claveSolicitud As Guid
        If Not Guid.TryParse(solicitud.ClaveIdempotencia, claveSolicitud) Then Throw New ArgumentException("La clave de idempotencia de la solicitud ARCO no es válida.", NameOf(solicitud))
        solicitud.ClaveIdempotencia = claveSolicitud.ToString("D")
        ValidarSolicitudNueva(solicitud)
        Return EnTransaccion(
            Function(conexion As MySqlConnection, transaccion As MySqlTransaction) As Integer
                ValidarClienteSolicitudEnTransaccion(conexion, transaccion, solicitud.IDCliente)
                Dim nuevoId As Integer = InsertarYObtenerId(conexion, transaccion,
                    "INSERT INTO Solicitudes_ARCO (ID_Cliente, Tipo_Derecho, Fecha_Solicitud, Fecha_Vencimiento, " &
                    "Fecha_Vencimiento_Prorroga, Prorroga_Aplicada, Estado, Fecha_Respuesta, Detalle, Clave_Idempotencia) " &
                    "VALUES (@cliente, @derecho, @solicitud, @vencimiento, @prorroga, @aplicada, 'Pendiente', NULL, @detalle, @clave)",
                    Sub(comando As MySqlCommand)
                        Parametro(comando, "@cliente", solicitud.IDCliente)
                        Parametro(comando, "@derecho", solicitud.TipoDerecho)
                        Parametro(comando, "@solicitud", solicitud.FechaSolicitud)
                        Parametro(comando, "@vencimiento", solicitud.FechaVencimiento)
                        AgregarParametrosSolicitudEditable(comando, solicitud)
                        Parametro(comando, "@clave", solicitud.ClaveIdempotencia)
                    End Sub)
                AuditarEnTransaccion(conexion, transaccion, "CREAR", "Solicitudes_ARCO", nuevoId,
                    "Solicitud ARCO registrada")
                Return nuevoId
            End Function)
    End Function

    ''' <summary>Reconoce una solicitud ARCO confirmada mediante UUID y datos exactos.</summary>
    Public Function ReconciliarSolicitud(solicitud As SolicitudArco) As Boolean
        If Not Permisos.TieneAcceso("cumplimiento.arco") Then Throw New UnauthorizedAccessException("No tiene permiso para consultar solicitudes ARCO.")
        Dim clave As Guid
        If solicitud Is Nothing OrElse Not Guid.TryParse(solicitud.ClaveIdempotencia, clave) Then Return False
        If String.IsNullOrWhiteSpace(Sesion.NombreUsuario) Then
            Throw New UnauthorizedAccessException("No se pudo validar el usuario de la sesión.")
        End If
        Dim tabla As DataTable = Consultar(
            "SELECT s.*, (SELECT al.Usuario FROM Audit_Log al " &
            "WHERE al.Tabla_Afectada = 'Solicitudes_ARCO' AND al.ID_Registro = s.ID " &
            "AND al.Accion = 'CREAR' ORDER BY al.ID ASC LIMIT 1) AS Usuario_Creador " &
            "FROM Solicitudes_ARCO s WHERE s.Clave_Idempotencia = @clave",
            Sub(comando As MySqlCommand)
                Parametro(comando, "@clave", solicitud.ClaveIdempotencia)
            End Sub)
        If tabla.Rows.Count <> 1 Then Return False
        Dim fila As DataRow = tabla.Rows(0)
        If fila.IsNull("Usuario_Creador") OrElse
           Not String.Equals(Convert.ToString(fila("Usuario_Creador")), Sesion.NombreUsuario, StringComparison.Ordinal) Then Return False
        If Convert.ToInt32(fila("ID_Cliente")) <> solicitud.IDCliente OrElse
           Convert.ToString(fila("Tipo_Derecho")) <> solicitud.TipoDerecho OrElse
           Convert.ToDateTime(fila("Fecha_Solicitud")).Date <> solicitud.FechaSolicitud.Date OrElse
           Convert.ToBoolean(fila("Prorroga_Aplicada")) <> solicitud.ProrrogaAplicada OrElse
           If(fila.IsNull("Detalle"), "", Convert.ToString(fila("Detalle"))) <> If(solicitud.Detalle, "").Trim() Then Return False
        solicitud.ID = Convert.ToInt32(fila("ID"))
        solicitud.FechaVencimiento = Convert.ToDateTime(fila("Fecha_Vencimiento")).Date
        solicitud.FechaVencimientoProrroga = If(fila.IsNull("Fecha_Vencimiento_Prorroga"), CType(Nothing, Date?), Convert.ToDateTime(fila("Fecha_Vencimiento_Prorroga")).Date)
        solicitud.Estado = Convert.ToString(fila("Estado"))
        Return True
    End Function

    Public Function ActualizarSolicitud(solicitud As SolicitudArco) As Integer
        If Not Permisos.TieneAcceso("cumplimiento.arco") Then Throw New UnauthorizedAccessException("No tiene permiso para gestionar solicitudes ARCO.")
        If solicitud Is Nothing OrElse solicitud.ID <= 0 Then Throw New ArgumentException("La solicitud seleccionada no es válida.", NameOf(solicitud))
        If If(solicitud.Detalle, "").Length > 1000 Then Throw New ArgumentException("El detalle no puede superar 1000 caracteres.", NameOf(solicitud))
        Return EnTransaccion(
            Function(conexion As MySqlConnection, transaccion As MySqlTransaction) As Integer
                Dim filas As Integer = Ejecutar(conexion, transaccion,
                    "UPDATE Solicitudes_ARCO SET Fecha_Vencimiento_Prorroga = @prorroga, " &
                    "Prorroga_Aplicada = @aplicada, Detalle = @detalle " &
                    "WHERE ID = @id AND Estado IN ('Pendiente', 'Vencida') AND Fecha_Respuesta IS NULL " &
                    "AND (@aplicada = 0 OR (@prorroga IS NOT NULL AND @prorroga > Fecha_Vencimiento)) " &
                    "AND (Prorroga_Aplicada = 0 OR (@aplicada = 1 AND @prorroga = Fecha_Vencimiento_Prorroga))",
                    Sub(comando As MySqlCommand)
                        AgregarParametrosSolicitudEditable(comando, solicitud)
                        Parametro(comando, "@id", solicitud.ID)
                    End Sub)
                If filas > 0 Then
                    AuditarEnTransaccion(conexion, transaccion, "MODIFICAR",
                        "Solicitudes_ARCO", solicitud.ID, "Detalle/prórroga actualizados")
                    Return filas
                End If

                ' Una edición sin cambios puede producir cero filas afectadas
                ' en MySQL. Confirmar que la solicitud sigue siendo editable y
                ' que la prórroga solicitada continúa cumpliendo las reglas.
                Using comprobar As New MySqlCommand(
                    "SELECT COUNT(*) FROM Solicitudes_ARCO " &
                    "WHERE ID = @id AND Estado IN ('Pendiente', 'Vencida') AND Fecha_Respuesta IS NULL " &
                    "AND (@aplicada = 0 OR (@prorroga IS NOT NULL AND @prorroga > Fecha_Vencimiento)) " &
                    "AND (Prorroga_Aplicada = 0 OR (@aplicada = 1 AND @prorroga = Fecha_Vencimiento_Prorroga))",
                    conexion, transaccion)
                    Parametro(comprobar, "@id", solicitud.ID)
                    Parametro(comprobar, "@prorroga", If(solicitud.ProrrogaAplicada AndAlso solicitud.FechaVencimientoProrroga.HasValue,
                                                         CObj(solicitud.FechaVencimientoProrroga.Value), DBNull.Value))
                    Parametro(comprobar, "@aplicada", solicitud.ProrrogaAplicada)
                    Return If(Convert.ToInt32(comprobar.ExecuteScalar()) > 0, 1, 0)
                End Using
            End Function)
    End Function

    Public Function Responder(id As Integer, fechaRespuesta As Date) As Integer
        If Not Permisos.TieneAcceso("cumplimiento.arco") Then Throw New UnauthorizedAccessException("No tiene permiso para responder solicitudes ARCO.")
        If id <= 0 Then Return 0
        If fechaRespuesta = Date.MinValue OrElse fechaRespuesta.Date.Year < 1000 OrElse fechaRespuesta.Date > Date.Today Then
            Throw New ArgumentException("La fecha de respuesta no puede estar vacía ni ser futura.", NameOf(fechaRespuesta))
        End If
        Return EnTransaccion(
            Function(conexion As MySqlConnection, transaccion As MySqlTransaction) As Integer
                Dim filas As Integer = Ejecutar(conexion, transaccion,
                    "UPDATE Solicitudes_ARCO SET Estado = 'Respondida', Fecha_Respuesta = @fecha " &
                    "WHERE ID = @id AND Fecha_Solicitud <= @fecha " &
                    "AND Estado IN ('Pendiente', 'Vencida') AND Fecha_Respuesta IS NULL",
                    Sub(comando As MySqlCommand)
                        Parametro(comando, "@fecha", fechaRespuesta)
                        Parametro(comando, "@id", id)
                    End Sub)
                If filas > 0 Then AuditarEnTransaccion(conexion, transaccion, "RESPONDER ARCO",
                    "Solicitudes_ARCO", id, "Respuesta el " & fechaRespuesta.ToString("dd/MM/yyyy"))
                Return filas
            End Function)
    End Function

    ' ------------------------------------------------------------------
    ' Catálogos
    ' ------------------------------------------------------------------

    Public Function ClientesCombo() As DataTable
        If Not Permisos.TieneAccesoAlguno("cumplimiento.operaciones", "cumplimiento.arco") Then Return New DataTable()
        Return Consultar(
            "SELECT ID, CONCAT(Nombres, ' ', Apellidos) AS Nombre FROM Clientes " &
            "WHERE Activo = 1 ORDER BY Apellidos, Nombres")
    End Function

    Public Function CasosCombo() As DataTable
        If Not Permisos.TieneAccesoAlguno("cumplimiento.ver", "cumplimiento.operaciones") Then Return New DataTable()
        Return Consultar(
            "SELECT c.ID, CONCAT(c.Numero_Expediente, ' - ', cl.Nombres, ' ', cl.Apellidos) AS Nombre " &
            "FROM Casos c INNER JOIN Clientes cl ON cl.ID = c.ID_Cliente ORDER BY c.Numero_Expediente")
    End Function

    Public Function InstrumentosCombo() As DataTable
        If Not Permisos.TieneAccesoAlguno("cumplimiento.ver", "cumplimiento.operaciones") Then Return New DataTable()
        Return Consultar(
            "SELECT i.ID, CONCAT('Libro ', l.Numero_Libro, ' - Escritura ', i.Numero_Escritura) AS Nombre " &
            "FROM Instrumentos i INNER JOIN Libros_Protocolo l ON l.ID = i.ID_Libro " &
            "WHERE i.Estado = 'Vigente' ORDER BY l.Anio_Vigencia DESC, l.Numero_Libro, i.Numero_Escritura")
    End Function

    Private Sub ValidarDatosOperacion(operacion As OperacionLdaft)
        If operacion.IDCaso.HasValue AndAlso operacion.IDCaso.Value <= 0 Then
            Throw New ArgumentException("El caso asociado no es válido.", NameOf(operacion))
        End If
        If operacion.IDInstrumento.HasValue AndAlso operacion.IDInstrumento.Value <= 0 Then
            Throw New ArgumentException("El instrumento asociado no es válido.", NameOf(operacion))
        End If
        If Array.IndexOf(New String() {"Regulada", "Inusual", "Sospechosa"}, If(operacion.TipoOperacion, "")) < 0 Then
            Throw New ArgumentException("El tipo de operación no es válido.", NameOf(operacion))
        End If
        If operacion.Monto <= 0D OrElse operacion.Monto > 9999999999999999.99D Then
            Throw New ArgumentException("El monto de la operación está fuera del rango permitido.", NameOf(operacion))
        End If
        Dim moneda As String = If(operacion.Moneda, "").Trim().ToUpperInvariant()
        If moneda.Length < 3 OrElse moneda.Length > 5 Then Throw New ArgumentException("El código de moneda debe tener entre 3 y 5 letras.", NameOf(operacion))
        For Each caracter As Char In moneda
            If caracter < "A"c OrElse caracter > "Z"c Then Throw New ArgumentException("El código de moneda solo admite letras ASCII.", NameOf(operacion))
        Next
        If If(operacion.Descripcion, "").Length > 1000 OrElse If(operacion.Observaciones, "").Length > 500 Then
            Throw New ArgumentException("La descripción u observaciones superan la longitud permitida.", NameOf(operacion))
        End If
        If operacion.FechaOperacion = Date.MinValue OrElse operacion.FechaOperacion.Date.Year < 1000 OrElse operacion.FechaOperacion.Date > Date.Today Then
            Throw New ArgumentException("La fecha de la operación no puede estar vacía ni ser futura.", NameOf(operacion))
        End If
        If Not operacion.FechaVencimientoAnalisis.HasValue OrElse Not operacion.FechaVencimientoReporte.HasValue OrElse
           operacion.FechaVencimientoAnalisis.Value.Date.Year < 1000 OrElse
           operacion.FechaVencimientoReporte.Value.Date.Year < 1000 OrElse
           operacion.FechaVencimientoAnalisis.Value.Date < operacion.FechaOperacion.Date OrElse
           operacion.FechaVencimientoReporte.Value.Date < operacion.FechaVencimientoAnalisis.Value.Date Then
            Throw New ArgumentException("Los vencimientos de análisis y reporte no son válidos.", NameOf(operacion))
        End If
    End Sub

    Private Sub NormalizarDatosOperacion(operacion As OperacionLdaft)
        operacion.Moneda = operacion.Moneda.Trim().ToUpperInvariant()
        operacion.Descripcion = If(operacion.Descripcion, "").Trim()
        operacion.Observaciones = If(operacion.Observaciones, "").Trim()
    End Sub

    Private Sub AgregarParametrosOperacion(comando As MySqlCommand, operacion As OperacionLdaft)
        Parametro(comando, "@caso", If(operacion.IDCaso.HasValue, CObj(operacion.IDCaso.Value), DBNull.Value))
        Parametro(comando, "@instrumento", If(operacion.IDInstrumento.HasValue, CObj(operacion.IDInstrumento.Value), DBNull.Value))
        Parametro(comando, "@tipo", operacion.TipoOperacion)
        Parametro(comando, "@monto", operacion.Monto)
        Parametro(comando, "@moneda", operacion.Moneda)
        Parametro(comando, "@fecha", operacion.FechaOperacion)
        Parametro(comando, "@descripcion", operacion.Descripcion)
        Parametro(comando, "@analisis", If(operacion.FechaVencimientoAnalisis.HasValue, CObj(operacion.FechaVencimientoAnalisis.Value), DBNull.Value))
        Parametro(comando, "@reporte", If(operacion.FechaVencimientoReporte.HasValue, CObj(operacion.FechaVencimientoReporte.Value), DBNull.Value))
        Parametro(comando, "@observaciones", operacion.Observaciones)
    End Sub

    Private Sub ValidarSolicitudNueva(solicitud As SolicitudArco)
        If solicitud.IDCliente <= 0 Then Throw New ArgumentException("Seleccione un cliente válido.", NameOf(solicitud))
        If Array.IndexOf(New String() {"Acceso", "Rectificación", "Cancelación", "Oposición", "Portabilidad", "Olvido"},
                           If(solicitud.TipoDerecho, "")) < 0 Then
            Throw New ArgumentException("El tipo de derecho ARCO no es válido.", NameOf(solicitud))
        End If
        If solicitud.FechaSolicitud = Date.MinValue OrElse solicitud.FechaSolicitud.Date.Year < 1000 OrElse solicitud.FechaSolicitud.Date > Date.Today Then
            Throw New ArgumentException("La fecha de solicitud no puede estar vacía ni ser futura.", NameOf(solicitud))
        End If
        If solicitud.FechaVencimiento = Date.MinValue OrElse solicitud.FechaVencimiento.Date.Year < 1000 OrElse solicitud.FechaVencimiento.Date < solicitud.FechaSolicitud.Date Then
            Throw New ArgumentException("El vencimiento inicial no puede ser anterior a la fecha de solicitud.", NameOf(solicitud))
        End If
        If If(solicitud.Detalle, "").Length > 1000 Then Throw New ArgumentException("El detalle no puede superar 1000 caracteres.", NameOf(solicitud))
        If solicitud.ProrrogaAplicada AndAlso
           (Not solicitud.FechaVencimientoProrroga.HasValue OrElse
            solicitud.FechaVencimientoProrroga.Value.Date.Year < 1000 OrElse
            solicitud.FechaVencimientoProrroga.Value.Date <= solicitud.FechaVencimiento.Date) Then
            Throw New ArgumentException("La fecha de vencimiento de la prórroga no es válida.", NameOf(solicitud))
        End If
    End Sub

    Private Sub AgregarParametrosSolicitudEditable(comando As MySqlCommand, solicitud As SolicitudArco)
        Parametro(comando, "@prorroga", If(solicitud.ProrrogaAplicada AndAlso solicitud.FechaVencimientoProrroga.HasValue,
                                           CObj(solicitud.FechaVencimientoProrroga.Value), DBNull.Value))
        Parametro(comando, "@aplicada", solicitud.ProrrogaAplicada)
        Parametro(comando, "@detalle", If(solicitud.Detalle, "").Trim())
    End Sub


    ''' <summary>
    ''' Revalida la sesión una sola vez y consulta los permisos actuales.
    ''' Evita repetir lecturas de cuenta/rol cuando una consulta admite varios
    ''' perfiles funcionales de acceso.
    ''' </summary>
End Class
