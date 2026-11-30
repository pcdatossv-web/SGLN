Imports System
Imports System.Data
Imports MySql.Data.MySqlClient

''' <summary>
''' Reglas de negocio de cumplimiento LDA/FT y derechos ARCO.
''' Los plazos son configurables y se calculan en días hábiles; deben
''' validarse con el oficial de cumplimiento antes de usarse formalmente.
''' </summary>
Public Class ServicioCumplimiento

    Private ReadOnly _repositorio As New CumplimientoRepositorio()
    Private ReadOnly _catalogo As New CatalogoRepositorio()

    ' ------------------------------------------------------------------
    ' Operaciones LDA/FT
    ' ------------------------------------------------------------------

    Public Function Operaciones(filtro As String) As DataTable
        If Not Permisos.TieneAccesoAlguno("cumplimiento.ver", "cumplimiento.operaciones", "cumplimiento.reportar_uif") Then Return New DataTable()
        Return _repositorio.Operaciones(filtro)
    End Function

    Public Function ObtenerOperacion(id As Integer) As DataTable
        If Not Permisos.TieneAccesoAlguno("cumplimiento.ver", "cumplimiento.operaciones", "cumplimiento.reportar_uif") OrElse id <= 0 Then Return New DataTable()
        Return _repositorio.ObtenerOperacion(id)
    End Function

    Public Function GuardarOperacion(operacion As OperacionLdaft) As Respuesta
        If Not Permisos.TieneAccesoAlguno("cumplimiento.operaciones") Then Return Respuesta.Fallo("No tiene permiso para gestionar operaciones LDA/FT.")
        If operacion Is Nothing Then Return Respuesta.Fallo("No se recibieron los datos de la operación.")
        If operacion.ID < 0 Then Return Respuesta.Fallo("El identificador de la operación no es válido.")
        If operacion.ID = 0 Then
            Dim clave As Guid
            If Not Guid.TryParse(operacion.ClaveIdempotencia, clave) Then Return Respuesta.Fallo("La clave del intento de registro no es válida.")
            operacion.ClaveIdempotencia = clave.ToString("D")
        End If
        If operacion.IDCaso.HasValue AndAlso operacion.IDCaso.Value <= 0 Then
            Return Respuesta.Fallo("El caso asociado no es válido.")
        End If
        If operacion.IDInstrumento.HasValue AndAlso operacion.IDInstrumento.Value <= 0 Then
            Return Respuesta.Fallo("El instrumento asociado no es válido.")
        End If

        If Not TipoOperacionValido(operacion.TipoOperacion) Then
            Return Respuesta.Fallo("El tipo de operación no es válido.")
        End If
        If operacion.Monto <= 0D OrElse operacion.Monto > 9999999999999999.99D Then
            Return Respuesta.Fallo("El monto debe estar dentro del rango permitido.")
        End If
        If String.IsNullOrWhiteSpace(operacion.Moneda) Then Return Respuesta.Fallo("Indique la moneda.")
        operacion.Moneda = operacion.Moneda.Trim().ToUpperInvariant()
        If operacion.Moneda.Length < 3 OrElse operacion.Moneda.Length > 5 Then
            Return Respuesta.Fallo("La moneda debe usar un código de 3 a 5 letras.")
        End If
        For Each caracter As Char In operacion.Moneda
            If caracter < "A"c OrElse caracter > "Z"c Then
                Return Respuesta.Fallo("El código de moneda solo puede contener letras ASCII de la A a la Z.")
            End If
        Next
        If If(operacion.Descripcion, "").Length > 1000 Then Return Respuesta.Fallo("La descripción no puede superar 1000 caracteres.")
        If If(operacion.Observaciones, "").Length > 500 Then Return Respuesta.Fallo("Las observaciones no pueden superar 500 caracteres.")
        If operacion.FechaOperacion = Date.MinValue OrElse operacion.FechaOperacion.Date.Year < 1000 Then Return Respuesta.Fallo("La fecha de la operación debe ser igual o posterior al 01/01/1000.")
        If operacion.FechaOperacion.Date > Date.Today Then
            Return Respuesta.Fallo("La fecha de la operación no puede ser futura.")
        End If

        Dim recalcularPlazos As Boolean = True
        If operacion.ID > 0 Then
            Dim actual As DataTable
            Try
                actual = _repositorio.ObtenerOperacion(operacion.ID)
            Catch ex As UnauthorizedAccessException
                Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
            Catch ex As ResultadoTransaccionInciertoException
                RegistroErrores.Escribir("Resultado de transacción incierto", ex)
                Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
            Catch ex As Exception
                RegistroErrores.Escribir("Cumplimiento - consultar operación para edición", ex)
                Return Respuesta.Fallo("No se pudo consultar la operación. Verifique la conexión.")
            End Try
            If actual.Rows.Count = 0 Then Return Respuesta.Fallo("La operación ya no existe.")
            Dim estadoActual As String = Convert.ToString(actual.Rows(0)("Estado"))
            If estadoActual = "Reportada" OrElse estadoActual = "Descartada" OrElse
               Convert.ToBoolean(actual.Rows(0)("Reportado_UIF")) Then
                Return Respuesta.Fallo("Una operación reportada o descartada no se puede modificar.")
            End If
            If estadoActual <> "Registrada" AndAlso estadoActual <> "En análisis" Then
                Return Respuesta.Fallo("El estado actual de la operación no permite modificarla.")
            End If
            operacion.Estado = estadoActual

            Dim fechaOriginal As Date = Convert.ToDateTime(actual.Rows(0)("Fecha_Operacion")).Date
            If operacion.FechaOperacion.Date = fechaOriginal AndAlso
               Not actual.Rows(0).IsNull("Fecha_Vencimiento_Analisis") AndAlso
               Not actual.Rows(0).IsNull("Fecha_Vencimiento_Reporte") Then
                operacion.FechaVencimientoAnalisis =
                    Convert.ToDateTime(actual.Rows(0)("Fecha_Vencimiento_Analisis")).Date
                operacion.FechaVencimientoReporte =
                    Convert.ToDateTime(actual.Rows(0)("Fecha_Vencimiento_Reporte")).Date
                recalcularPlazos = False
            End If
        Else
            operacion.Estado = "Registrada"
            operacion.FechaReporte = Nothing
            operacion.ReportadoUIF = False
        End If

        If recalcularPlazos Then
            Try
                Dim calculadora As CalculadoraDiasHabiles = NuevaCalculadora()
                operacion.FechaVencimientoAnalisis =
                    calculadora.CalcularVencimiento(operacion.FechaOperacion, DiasConfigurados("LDA_Analisis_Dias", 5))
                operacion.FechaVencimientoReporte =
                    calculadora.CalcularVencimiento(operacion.FechaOperacion, DiasConfigurados("LDA_Reporte_Dias", 15))
            Catch ex As UnauthorizedAccessException
                Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
            Catch ex As ResultadoTransaccionInciertoException
                RegistroErrores.Escribir("Resultado de transacción incierto", ex)
                Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
            Catch ex As Exception
                RegistroErrores.Escribir("Cumplimiento - calcular plazos LDA/FT", ex)
                Return Respuesta.Fallo("No se pudieron calcular los plazos de cumplimiento. Verifique la configuración de feriados y días hábiles.")
            End Try
        End If

        Try
            If operacion.ID = 0 Then
                operacion.ID = _repositorio.InsertarOperacion(operacion)
            Else
                If _repositorio.ActualizarOperacion(operacion) = 0 Then
                    Return Respuesta.Fallo("La operación cambió de estado y ya no puede modificarse.")
                End If
            End If
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As MySqlException When ManejoErroresMySql.EsConflictoTransitorio(ex)
            RegistroErrores.Escribir("Cumplimiento - guardar operación - conflicto transitorio de base de datos", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeReintento("No se pudo guardar la operación"))
        Catch ex As MySqlException When ManejoErroresMySql.EsPerdidaConexion(ex)
            RegistroErrores.Escribir("Cumplimiento - guardar operación - conexión interrumpida antes de COMMIT", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeConexionInterrumpida("No se pudo guardar la operación"))
        Catch ex As MySqlException When ex.Number = 1062 AndAlso operacion.ID = 0
            Try
                If _repositorio.ReconciliarOperacion(operacion) Then Return New Respuesta With {.Exito = True, .Mensaje = "La operación ya estaba registrada; se recuperó el resultado del intento anterior.", .ID = operacion.ID}
            Catch errorReconciliacion As Exception
                RegistroErrores.Escribir("Cumplimiento - reconciliar operación duplicada", errorReconciliacion)
            End Try
            Return Respuesta.Fallo("La clave del intento ya existe, pero los datos no coinciden. Revise el registro antes de continuar.")
        Catch ex As ResultadoTransaccionInciertoException
            Try
                If _repositorio.ReconciliarOperacion(operacion) Then Return New Respuesta With {.Exito = True, .Mensaje = "La operación quedó registrada y se recuperó su confirmación.", .ID = operacion.ID}
            Catch errorReconciliacion As Exception
                RegistroErrores.Escribir("Cumplimiento - reconciliar operación tras COMMIT incierto", errorReconciliacion)
            End Try
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return New Respuesta With {.Exito = False, .ResultadoIncierto = True, .Mensaje = ManejoErroresMySql.MensajeResultadoIncierto()}
        Catch ex As Exception
            RegistroErrores.Escribir("Cumplimiento - guardar operación", ex)
            Return Respuesta.Fallo("No se pudo guardar la operación. Verifique los datos y la conexión con la base de datos.")
        End Try

        Dim mensaje As String = "Operación guardada. Análisis: " &
            operacion.FechaVencimientoAnalisis.Value.ToString("dd/MM/yyyy") &
            " · Reporte: " & operacion.FechaVencimientoReporte.Value.ToString("dd/MM/yyyy") & "."

        If operacion.TipoOperacion = "Regulada" Then
            Try
                If operacion.Monto >= UmbralEfectivo() Then
                    mensaje &= " Supera el umbral de efectivo configurado."
                End If
            Catch ex As UnauthorizedAccessException
                mensaje &= " La operación quedó guardada, pero los permisos cambiaron y no fue posible verificar el umbral de efectivo."
            Catch ex As Exception
                RegistroErrores.Escribir("Cumplimiento - consultar umbral de efectivo", ex)
                mensaje &= " No fue posible verificar el umbral de efectivo; revise la configuración."
            End Try
        End If

        Return New Respuesta With {.Exito = True, .Mensaje = mensaje, .ID = operacion.ID}
    End Function

    ''' <summary>Reconcilia intentos locales de LDA/FT y ARCO sin repetir escrituras.</summary>
    Public Function ReconciliarPendientesLocales() As Integer
        If Not Permisos.RevalidarSesion() Then Return 0
        Dim idUsuarioSesion As Integer = Sesion.UsuarioActual.ID
        Dim recuperadas As Integer = 0
        For Each pendiente As AlmacenIntentosPendientes.IntentoPendientePersistido In AlmacenIntentosPendientes.LeerTodos()
            If Not Permisos.RevalidarSesion() OrElse Sesion.UsuarioActual Is Nothing OrElse
               Sesion.UsuarioActual.ID <> idUsuarioSesion Then Exit For
            If pendiente.IdUsuario <> idUsuarioSesion Then Continue For
            Try
                If pendiente.Tipo = "LDAFT" AndAlso Permisos.Puede("cumplimiento.operaciones") Then
                    Dim operacion As New OperacionLdaft With {
                        .ClaveIdempotencia = pendiente.Clave,
                        .IDCaso = If(pendiente.IDCaso > 0, CType(pendiente.IDCaso, Integer?), Nothing),
                        .IDInstrumento = pendiente.IDInstrumento,
                        .TipoOperacion = pendiente.TipoOperacion,
                        .Monto = pendiente.Monto,
                        .Moneda = pendiente.Moneda,
                        .FechaOperacion = pendiente.FechaOperacion,
                        .Descripcion = pendiente.Descripcion,
                        .Observaciones = pendiente.Observaciones
                    }
                    If _repositorio.ReconciliarOperacion(operacion) Then
                        If Not Permisos.RevalidarSesion() OrElse Sesion.UsuarioActual Is Nothing OrElse
                           Sesion.UsuarioActual.ID <> idUsuarioSesion OrElse Not Permisos.Puede("cumplimiento.operaciones") Then Exit For
                        AlmacenIntentosPendientes.Eliminar("LDAFT", pendiente.Clave)
                        recuperadas += 1
                    End If
                ElseIf pendiente.Tipo = "ARCO" AndAlso Permisos.Puede("cumplimiento.arco") Then
                    Dim solicitud As New SolicitudArco With {
                        .ClaveIdempotencia = pendiente.Clave,
                        .IDCliente = pendiente.IDCliente,
                        .TipoDerecho = pendiente.TipoDerecho,
                        .FechaSolicitud = pendiente.FechaSolicitud,
                        .ProrrogaAplicada = pendiente.ProrrogaAplicada,
                        .Detalle = pendiente.Detalle
                    }
                    If _repositorio.ReconciliarSolicitud(solicitud) Then
                        If Not Permisos.RevalidarSesion() OrElse Sesion.UsuarioActual Is Nothing OrElse
                           Sesion.UsuarioActual.ID <> idUsuarioSesion OrElse Not Permisos.Puede("cumplimiento.arco") Then Exit For
                        AlmacenIntentosPendientes.Eliminar("ARCO", pendiente.Clave)
                        recuperadas += 1
                    End If
                End If
            Catch ex As Exception
                RegistroErrores.Escribir("Reconciliar intento local de cumplimiento", ex)
            End Try
        Next
        Return recuperadas
    End Function

    Public Function MarcarReportada(id As Integer, fechaReporte As Date) As Respuesta
        If Not Permisos.TieneAccesoAlguno("cumplimiento.reportar_uif") Then Return Respuesta.Fallo("No tiene permiso para reportar operaciones a la UIF.")

        If id <= 0 Then Return Respuesta.Fallo("Seleccione una operación.")

        Dim tabla As DataTable
        Try
            tabla = _repositorio.ObtenerOperacion(id)
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As Exception
            RegistroErrores.Escribir("Cumplimiento - consultar operación para reporte", ex)
            Return Respuesta.Fallo("No se pudo consultar la operación. Verifique la conexión.")
        End Try
        If tabla.Rows.Count = 0 Then Return Respuesta.Fallo("La operación no existe.")

        If fechaReporte = Date.MinValue OrElse fechaReporte.Date.Year < 1000 Then Return Respuesta.Fallo("La fecha de reporte debe ser igual o posterior al 01/01/1000.")
        If fechaReporte.Date > Date.Today Then
            Return Respuesta.Fallo("La fecha de reporte no puede ser futura.")
        End If
        Dim fechaOperacion As Date = Convert.ToDateTime(tabla.Rows(0)("Fecha_Operacion")).Date
        If fechaReporte.Date < fechaOperacion Then
            Return Respuesta.Fallo("La fecha de reporte no puede ser anterior a la operación.")
        End If

        Dim estado As String = Convert.ToString(tabla.Rows(0)("Estado"))
        If estado = "Descartada" Then
            Return Respuesta.Fallo("No se puede reportar una operación descartada.")
        End If
        If estado = "Reportada" OrElse Convert.ToBoolean(tabla.Rows(0)("Reportado_UIF")) Then
            ' Reconciliar un reintento tras COMMIT incierto solo si el resultado
            ' persistido coincide exactamente con la fecha solicitada.
            If estado = "Reportada" AndAlso Convert.ToBoolean(tabla.Rows(0)("Reportado_UIF")) AndAlso
               Not tabla.Rows(0).IsNull("Fecha_Reporte") AndAlso
               Convert.ToDateTime(tabla.Rows(0)("Fecha_Reporte")).Date = fechaReporte.Date Then
                Return Respuesta.Ok("El reporte a la UIF ya estaba registrado el " & fechaReporte.ToString("dd/MM/yyyy") & ".")
            End If
            Return Respuesta.Fallo("La operación ya fue reportada a la UIF con un resultado distinto. Verifique el registro.")
        End If
        Try
            If _repositorio.MarcarReportada(id, fechaReporte.Date) = 0 Then
                Return Respuesta.Fallo("La operación cambió de estado. Actualice la lista.")
            End If
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As MySqlException When ManejoErroresMySql.EsConflictoTransitorio(ex)
            RegistroErrores.Escribir("Cumplimiento - marcar operación reportada - conflicto transitorio de base de datos", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeReintento("No se pudo marcar la operación como reportada"))
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As Exception
            RegistroErrores.Escribir("Cumplimiento - marcar operación reportada", ex)
            Return Respuesta.Fallo("No se pudo registrar el reporte. Verifique la conexión.")
        End Try
        Return Respuesta.Ok("Reporte a la UIF registrado el " & fechaReporte.ToString("dd/MM/yyyy") & ".")
    End Function

    Public Function Descartar(id As Integer) As Respuesta
        If Not Permisos.TieneAccesoAlguno("cumplimiento.operaciones") Then Return Respuesta.Fallo("No tiene permiso para gestionar operaciones LDA/FT.")

        If id <= 0 Then Return Respuesta.Fallo("Seleccione una operación.")
        Dim actual As DataTable
        Try
            actual = _repositorio.ObtenerOperacion(id)
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As Exception
            RegistroErrores.Escribir("Cumplimiento - consultar operación para descarte", ex)
            Return Respuesta.Fallo("No se pudo consultar la operación. Verifique la conexión.")
        End Try
        If actual.Rows.Count = 0 Then Return Respuesta.Fallo("La operación no existe.")
        Dim estado As String = Convert.ToString(actual.Rows(0)("Estado"))
        If estado = "Reportada" OrElse Convert.ToBoolean(actual.Rows(0)("Reportado_UIF")) Then
            Return Respuesta.Fallo("Una operación reportada a la UIF no se puede descartar.")
        End If
        ' Descartar es una transición terminal: si ya está descartada, el
        ' reintento no crea otra auditoría ni modifica el registro.
        If estado = "Descartada" Then Return Respuesta.Ok("La operación ya estaba descartada.")
        Try
            If _repositorio.Descartar(id) = 0 Then Return Respuesta.Fallo("La operación cambió de estado. Actualice la lista.")
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As MySqlException When ManejoErroresMySql.EsConflictoTransitorio(ex)
            RegistroErrores.Escribir("Cumplimiento - descartar operación - conflicto transitorio de base de datos", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeReintento("No se pudo descartar la operación"))
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As Exception
            RegistroErrores.Escribir("Cumplimiento - descartar operación", ex)
            Return Respuesta.Fallo("No se pudo descartar la operación. Verifique la conexión.")
        End Try
        Return Respuesta.Ok("Operación descartada. El registro se conserva para auditoría.")
    End Function

    Public Function UmbralEfectivo() As Decimal
        If Not Permisos.TieneAccesoAlguno("cumplimiento.ver", "cumplimiento.operaciones", "cumplimiento.reportar_uif") Then
            Throw New UnauthorizedAccessException("No tiene permiso para consultar el umbral de efectivo.")
        End If
        Dim valor As String = _catalogo.ObtenerConfig("Umbral_Efectivo")
        Dim monto As Decimal
        If Decimal.TryParse(valor, monto) AndAlso monto > 0 Then Return monto
        Return 10000D
    End Function

    ' ------------------------------------------------------------------
    ' Solicitudes ARCO
    ' ------------------------------------------------------------------

    Public Function SolicitudesArco(filtro As String) As DataTable
        If Not Permisos.TieneAccesoAlguno("cumplimiento.ver", "cumplimiento.arco") Then Return New DataTable()
        Return _repositorio.SolicitudesArco(filtro)
    End Function

    Public Function ObtenerSolicitud(id As Integer) As DataTable
        If Not Permisos.TieneAccesoAlguno("cumplimiento.ver", "cumplimiento.arco") OrElse id <= 0 Then Return New DataTable()
        Return _repositorio.ObtenerSolicitud(id)
    End Function

    Public Function GuardarSolicitud(solicitud As SolicitudArco) As Respuesta
        If Not Permisos.TieneAccesoAlguno("cumplimiento.arco") Then Return Respuesta.Fallo("No tiene permiso para gestionar solicitudes ARCO.")
        If solicitud Is Nothing Then Return Respuesta.Fallo("No se recibieron los datos de la solicitud.")
        If solicitud.ID < 0 Then Return Respuesta.Fallo("El identificador de la solicitud ARCO no es válido.")
        If solicitud.ID = 0 Then
            Dim clave As Guid
            If Not Guid.TryParse(solicitud.ClaveIdempotencia, clave) Then Return Respuesta.Fallo("La clave del intento ARCO no es válida.")
            solicitud.ClaveIdempotencia = clave.ToString("D")
        End If
        If If(solicitud.Detalle, "").Length > 1000 Then Return Respuesta.Fallo("El detalle no puede superar 1000 caracteres.")

        If solicitud.IDCliente <= 0 Then Return Respuesta.Fallo("Seleccione el cliente.")
        If solicitud.FechaSolicitud = Date.MinValue OrElse solicitud.FechaSolicitud.Date.Year < 1000 Then Return Respuesta.Fallo("La fecha de solicitud no es válida: debe ser igual o posterior al 01/01/1000.")
        If solicitud.FechaSolicitud.Date > Date.Today Then Return Respuesta.Fallo("La fecha de solicitud no puede ser futura.")
        If Not TipoDerechoValido(solicitud.TipoDerecho) Then
            Return Respuesta.Fallo("El tipo de derecho ARCO no es válido.")
        End If
        Dim solicitudNueva As Boolean = solicitud.ID = 0
        Dim prorrogaExistente As Boolean = False
        If Not solicitudNueva Then
            Dim actual As DataTable
            Try
                actual = _repositorio.ObtenerSolicitud(solicitud.ID)
            Catch ex As UnauthorizedAccessException
                Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
            Catch ex As ResultadoTransaccionInciertoException
                RegistroErrores.Escribir("Resultado de transacción incierto", ex)
                Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
            Catch ex As Exception
                RegistroErrores.Escribir("Cumplimiento - consultar solicitud ARCO para edición", ex)
                Return Respuesta.Fallo("No se pudo consultar la solicitud. Verifique la conexión.")
            End Try
            If actual.Rows.Count = 0 Then Return Respuesta.Fallo("La solicitud ya no existe.")

            ' La persona titular y el derecho ejercido forman parte del hecho
            ' histórico de recepción: no se pueden sustituir al editar detalles.
            Dim clienteOriginal As Integer = Convert.ToInt32(actual.Rows(0)("ID_Cliente"))
            Dim derechoOriginal As String = Convert.ToString(actual.Rows(0)("Tipo_Derecho"))
            If solicitud.IDCliente <> clienteOriginal Then
                Return Respuesta.Fallo("No se puede cambiar el cliente titular de una solicitud ARCO ya registrada.")
            End If
            If Not String.Equals(solicitud.TipoDerecho, derechoOriginal, StringComparison.Ordinal) Then
                Return Respuesta.Fallo("No se puede cambiar el derecho ejercido de una solicitud ARCO ya registrada.")
            End If

            If Not actual.Rows(0).IsNull("Fecha_Respuesta") OrElse
               Convert.ToString(actual.Rows(0)("Estado")) = "Respondida" Then
                Return Respuesta.Fallo("Una solicitud ARCO respondida no se puede modificar.")
            End If

            solicitud.FechaSolicitud = Convert.ToDateTime(actual.Rows(0)("Fecha_Solicitud")).Date
            solicitud.FechaVencimiento = Convert.ToDateTime(actual.Rows(0)("Fecha_Vencimiento")).Date
            solicitud.Estado = Convert.ToString(actual.Rows(0)("Estado"))
            solicitud.FechaRespuesta = Nothing
            prorrogaExistente = Convert.ToBoolean(actual.Rows(0)("Prorroga_Aplicada"))
            If prorrogaExistente Then
                solicitud.ProrrogaAplicada = True
                If actual.Rows(0).IsNull("Fecha_Vencimiento_Prorroga") Then
                    Return Respuesta.Fallo("La solicitud tiene una prórroga marcada sin fecha de vencimiento. Revise el registro antes de modificarlo.")
                End If
                solicitud.FechaVencimientoProrroga =
                    Convert.ToDateTime(actual.Rows(0)("Fecha_Vencimiento_Prorroga")).Date
            End If
        Else
            solicitud.Estado = "Pendiente"
            solicitud.FechaRespuesta = Nothing
            Try
                solicitud.FechaVencimiento = NuevaCalculadora().CalcularVencimiento(
                    solicitud.FechaSolicitud, DiasConfigurados("ARCO_Dias_Respuesta", 10))
            Catch ex As UnauthorizedAccessException
                Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
            Catch ex As ResultadoTransaccionInciertoException
                RegistroErrores.Escribir("Resultado de transacción incierto", ex)
                Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
            Catch ex As Exception
                RegistroErrores.Escribir("Cumplimiento - calcular plazo inicial ARCO", ex)
                Return Respuesta.Fallo("No se pudo calcular el vencimiento ARCO. Verifique la configuración de días hábiles y feriados.")
            End Try
        End If

        If solicitud.ProrrogaAplicada Then
            If Not prorrogaExistente Then
                Try
                    solicitud.FechaVencimientoProrroga = NuevaCalculadora().CalcularVencimiento(
                        solicitud.FechaVencimiento, DiasConfigurados("ARCO_Dias_Prorroga", 5))
                Catch ex As UnauthorizedAccessException
                    Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
                Catch ex As ResultadoTransaccionInciertoException
                    RegistroErrores.Escribir("Resultado de transacción incierto", ex)
                    Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
                Catch ex As Exception
                    RegistroErrores.Escribir("Cumplimiento - calcular prórroga ARCO", ex)
                    Return Respuesta.Fallo("No se pudo calcular la prórroga ARCO. Verifique la configuración de días hábiles y feriados.")
                End Try
            End If
        Else
            solicitud.FechaVencimientoProrroga = Nothing
        End If

        Try
            If solicitud.ID = 0 Then
                solicitud.ID = _repositorio.InsertarSolicitud(solicitud)
            Else
                If _repositorio.ActualizarSolicitud(solicitud) = 0 Then
                    Return Respuesta.Fallo("La solicitud cambió de estado y ya no puede modificarse.")
                End If
            End If
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As MySqlException When ManejoErroresMySql.EsConflictoTransitorio(ex)
            RegistroErrores.Escribir("Cumplimiento - guardar solicitud ARCO - conflicto transitorio de base de datos", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeReintento("No se pudo guardar la solicitud ARCO"))
        Catch ex As MySqlException When ManejoErroresMySql.EsPerdidaConexion(ex)
            RegistroErrores.Escribir("Cumplimiento - guardar solicitud ARCO - conexión interrumpida antes de COMMIT", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeConexionInterrumpida("No se pudo guardar la solicitud ARCO"))
        Catch ex As MySqlException When ex.Number = 1062 AndAlso solicitud.ID = 0
            Try
                If _repositorio.ReconciliarSolicitud(solicitud) Then Return New Respuesta With {.Exito = True, .Mensaje = "La solicitud ARCO ya estaba registrada; se recuperó el resultado anterior.", .ID = solicitud.ID}
            Catch errorReconciliacion As Exception
                RegistroErrores.Escribir("Cumplimiento - reconciliar solicitud ARCO duplicada", errorReconciliacion)
            End Try
            Return Respuesta.Fallo("La clave del intento ya existe, pero los datos no coinciden. Revise la solicitud antes de continuar.")
        Catch ex As ResultadoTransaccionInciertoException
            Try
                If _repositorio.ReconciliarSolicitud(solicitud) Then Return New Respuesta With {.Exito = True, .Mensaje = "La solicitud ARCO quedó registrada y se recuperó su confirmación.", .ID = solicitud.ID}
            Catch errorReconciliacion As Exception
                RegistroErrores.Escribir("Cumplimiento - reconciliar solicitud ARCO tras COMMIT incierto", errorReconciliacion)
            End Try
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return New Respuesta With {.Exito = False, .ResultadoIncierto = True, .Mensaje = ManejoErroresMySql.MensajeResultadoIncierto()}
        Catch ex As Exception
            RegistroErrores.Escribir("Cumplimiento - guardar solicitud ARCO", ex)
            Return Respuesta.Fallo("No se pudo guardar la solicitud. Verifique los datos y la conexión con la base de datos.")
        End Try

        Dim mensaje As String = "Solicitud guardada. Vence el " & solicitud.FechaVencimiento.ToString("dd/MM/yyyy")
        If solicitud.FechaVencimientoProrroga.HasValue Then
            mensaje &= " (prórroga hasta " & solicitud.FechaVencimientoProrroga.Value.ToString("dd/MM/yyyy") & ")"
        End If

        Return New Respuesta With {.Exito = True, .Mensaje = mensaje & ".", .ID = solicitud.ID}
    End Function

    Public Function ResponderSolicitud(id As Integer, fechaRespuesta As Date) As Respuesta
        If Not Permisos.TieneAccesoAlguno("cumplimiento.arco") Then Return Respuesta.Fallo("No tiene permiso para responder solicitudes ARCO.")

        If id <= 0 Then Return Respuesta.Fallo("Seleccione una solicitud.")

        Dim tabla As DataTable
        Try
            tabla = _repositorio.ObtenerSolicitud(id)
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As Exception
            RegistroErrores.Escribir("Cumplimiento - consultar solicitud ARCO para respuesta", ex)
            Return Respuesta.Fallo("No se pudo consultar la solicitud. Verifique la conexión.")
        End Try
        If tabla.Rows.Count = 0 Then Return Respuesta.Fallo("La solicitud no existe.")

        If fechaRespuesta = Date.MinValue OrElse fechaRespuesta.Date.Year < 1000 Then Return Respuesta.Fallo("La fecha de respuesta debe ser igual o posterior al 01/01/1000.")
        If fechaRespuesta.Date > Date.Today Then
            Return Respuesta.Fallo("La fecha de respuesta no puede ser futura.")
        End If
        Dim fechaSolicitud As Date = Convert.ToDateTime(tabla.Rows(0)("Fecha_Solicitud")).Date
        If fechaRespuesta.Date < fechaSolicitud Then
            Return Respuesta.Fallo("La fecha de respuesta no puede ser anterior a la solicitud.")
        End If

        If Not tabla.Rows(0).IsNull("Fecha_Respuesta") OrElse
           Convert.ToString(tabla.Rows(0)("Estado")) = "Respondida" Then
            ' Reconciliar únicamente la misma respuesta confirmada. Una fecha
            ' distinta representa un conflicto que requiere revisión manual.
            If Convert.ToString(tabla.Rows(0)("Estado")) = "Respondida" AndAlso
               Not tabla.Rows(0).IsNull("Fecha_Respuesta") AndAlso
               Convert.ToDateTime(tabla.Rows(0)("Fecha_Respuesta")).Date = fechaRespuesta.Date Then
                Return Respuesta.Ok("La solicitud ARCO ya estaba respondida el " & fechaRespuesta.ToString("dd/MM/yyyy") & ".")
            End If
            Return Respuesta.Fallo("La solicitud ARCO ya fue respondida con una fecha distinta. Verifique el registro.")
        End If
        Try
            If _repositorio.Responder(id, fechaRespuesta.Date) = 0 Then
                Return Respuesta.Fallo("La solicitud cambió de estado. Actualice la lista.")
            End If
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As MySqlException When ManejoErroresMySql.EsConflictoTransitorio(ex)
            RegistroErrores.Escribir("Cumplimiento - responder solicitud ARCO - conflicto transitorio de base de datos", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeReintento("No se pudo registrar la respuesta ARCO"))
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As Exception
            RegistroErrores.Escribir("Cumplimiento - responder solicitud ARCO", ex)
            Return Respuesta.Fallo("No se pudo registrar la respuesta. Verifique la conexión.")
        End Try
        Return Respuesta.Ok("Solicitud ARCO marcada como respondida.")
    End Function

    Public Function ClientesCombo() As DataTable
        If Not Permisos.TieneAccesoAlguno("cumplimiento.operaciones", "cumplimiento.arco") Then Return New DataTable()
        Return _repositorio.ClientesCombo()
    End Function

    Public Function CalcularVencimientoArco(fechaSolicitud As Date) As Date
        If Not Permisos.TieneAccesoAlguno("cumplimiento.arco") Then Throw New UnauthorizedAccessException("No tiene permiso para consultar plazos ARCO.")
        Return NuevaCalculadora().CalcularVencimiento(
            fechaSolicitud, DiasConfigurados("ARCO_Dias_Respuesta", 10))
    End Function

    Public Function CalcularProrrogaArco(fechaVencimiento As Date) As Date
        If Not Permisos.TieneAccesoAlguno("cumplimiento.arco") Then Throw New UnauthorizedAccessException("No tiene permiso para consultar plazos ARCO.")
        Return NuevaCalculadora().CalcularVencimiento(
            fechaVencimiento, DiasConfigurados("ARCO_Dias_Prorroga", 5))
    End Function

    Public Function CasosCombo() As DataTable
        If Not Permisos.TieneAccesoAlguno("cumplimiento.ver", "cumplimiento.operaciones") Then Return New DataTable()
        Return _repositorio.CasosCombo()
    End Function

    Public Function InstrumentosCombo() As DataTable
        If Not Permisos.TieneAccesoAlguno("cumplimiento.ver", "cumplimiento.operaciones") Then Return New DataTable()
        Return _repositorio.InstrumentosCombo()
    End Function

    ' ------------------------------------------------------------------
    ' Utilidades internas
    ' ------------------------------------------------------------------

    Private Function NuevaCalculadora() As CalculadoraDiasHabiles
        Return New CalculadoraDiasHabiles(_catalogo.FechasFeriadas())
    End Function

    Private Function DiasConfigurados(clave As String, valorPorDefecto As Integer) As Integer
        Dim valor As String = _catalogo.ObtenerConfig(clave)
        Dim dias As Integer
        If Integer.TryParse(valor, dias) AndAlso dias > 0 Then Return dias
        Return valorPorDefecto
    End Function

    Private Function TipoOperacionValido(tipo As String) As Boolean
        Select Case tipo
            Case "Regulada", "Inusual", "Sospechosa"
                Return True
            Case Else
                Return False
        End Select
    End Function

    Private Function TipoDerechoValido(tipo As String) As Boolean
        Select Case tipo
            Case "Acceso", "Rectificación", "Cancelación", "Oposición", "Portabilidad", "Olvido"
                Return True
            Case Else
                Return False
        End Select
    End Function

End Class
