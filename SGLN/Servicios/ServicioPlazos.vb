Imports System
Imports System.Data
Imports MySql.Data.MySqlClient

''' <summary>
''' Servicio de apoyo para proponer fechas de vencimiento con días hábiles
''' y feriados configurados. El cálculo es aritmético y referencial: no
''' determina el plazo legal aplicable ni sustituye la validación profesional
''' según la materia, jurisdicción y tipo de actuación.
''' </summary>
Public Class ServicioPlazos

    Private ReadOnly _repositorio As New CasoRepositorio()
    Private ReadOnly _catalogo As New CatalogoRepositorio()

    Private Function TienePermisoVigente(permiso As String) As Boolean
        Return Permisos.RevalidarSesion() AndAlso Permisos.Puede(permiso)
    End Function

    Public Function ObtenerCalculadora() As CalculadoraDiasHabiles
        If Not TienePermisoVigente("casos.confirmar_plazo") Then
            Throw New UnauthorizedAccessException("No tiene permiso para consultar el calendario de plazos procesales.")
        End If
        Return New CalculadoraDiasHabiles(_catalogo.FechasFeriadas())
    End Function

    Public Function CalcularVencimiento(fechaNotificacion As Date, diasHabiles As Integer) As Date
        If Not TienePermisoVigente("casos.confirmar_plazo") Then
            Throw New UnauthorizedAccessException("No tiene permiso para calcular plazos procesales.")
        End If
        Return CalcularVencimientoInterno(fechaNotificacion, diasHabiles)
    End Function

    Private Function CalcularVencimientoInterno(fechaNotificacion As Date, diasHabiles As Integer) As Date
        If fechaNotificacion = Date.MinValue OrElse fechaNotificacion.Date.Year < 1000 Then
            Throw New ArgumentOutOfRangeException(NameOf(fechaNotificacion),
                "La fecha de notificación debe estar dentro del rango admitido por MySQL (1000-01-01 o posterior).")
        End If
        If fechaNotificacion.Date > Date.Today Then
            Throw New ArgumentOutOfRangeException(NameOf(fechaNotificacion),
                "La fecha de notificación no puede ser futura.")
        End If
        If diasHabiles <= 0 OrElse diasHabiles > CalculadoraDiasHabiles.MaxDiasHabilesPermitidos Then
            Throw New ArgumentOutOfRangeException(NameOf(diasHabiles),
                "El plazo debe estar entre 1 y " & CalculadoraDiasHabiles.MaxDiasHabilesPermitidos.ToString() & " días hábiles.")
        End If
        Return New CalculadoraDiasHabiles(_catalogo.FechasFeriadas()).CalcularVencimiento(fechaNotificacion, diasHabiles)
    End Function

    Public Function Confirmar(actuacion As ActuacionProcesal) As Respuesta
        If Not TienePermisoVigente("casos.confirmar_plazo") Then Return Respuesta.Fallo("No tiene permiso para confirmar plazos.")

        If actuacion Is Nothing Then Return Respuesta.Fallo("Los datos de la actuación no son válidos.")
        If actuacion.ID < 0 Then Return Respuesta.Fallo("El identificador de la actuación no es válido.")
        If actuacion.ID = 0 Then
            Dim clave As Guid
            If Not Guid.TryParse(If(actuacion.ClaveIdempotencia, ""), clave) OrElse clave = Guid.Empty Then
                Return Respuesta.Fallo("La clave de confirmación no es válida. Vuelva a calcular el plazo.")
            End If
            actuacion.ClaveIdempotencia = clave.ToString("D")
        End If
        If actuacion.IDCaso <= 0 Then Return Respuesta.Fallo("Seleccione un caso.")
        If actuacion.IDTipoActuacion <= 0 Then Return Respuesta.Fallo("Seleccione el tipo de actuación.")
        If actuacion.PlazoLegalDias <= 0 OrElse actuacion.PlazoLegalDias > CalculadoraDiasHabiles.MaxDiasHabilesPermitidos Then
            Return Respuesta.Fallo("El plazo legal debe estar entre 1 y " & CalculadoraDiasHabiles.MaxDiasHabilesPermitidos.ToString() & " días hábiles.")
        End If
        If actuacion.FechaNotificacion = Date.MinValue OrElse actuacion.FechaNotificacion.Date.Year < 1000 Then
            Return Respuesta.Fallo("La fecha de notificación debe ser igual o posterior al 01/01/1000.")
        End If
        If actuacion.FechaNotificacion.Date > Date.Today Then
            Return Respuesta.Fallo("La fecha de notificación no puede ser futura.")
        End If
        If If(actuacion.Observaciones, "").Length > 500 Then
            Return Respuesta.Fallo("Las observaciones no pueden superar 500 caracteres.")
        End If

        Try
            ' Se recalcula en el servidor de aplicación para que la fecha no
            ' dependa de lo que muestre o modifique la interfaz.
            actuacion.FechaVencimiento = CalcularVencimientoInterno(actuacion.FechaNotificacion, actuacion.PlazoLegalDias)
            actuacion.ID = _repositorio.GuardarActuacion(actuacion)
            If actuacion.ID <= 0 Then Return Respuesta.Fallo("La actuación que intenta modificar ya no existe.")

            Return Respuesta.Ok(
                "Vencimiento confirmado para el " & actuacion.FechaVencimiento.Value.ToString("dd/MM/yyyy") &
                ". El cálculo quedó registrado en la auditoría.")
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As InvalidOperationException
            ' Las reglas de integridad del repositorio (por ejemplo, actuación
            ' asociada a otro expediente o estado ya cerrado) deben llegar a la
            ' interfaz como mensajes de negocio, no ocultarse como error técnico.
            Return Respuesta.Fallo(ex.Message)
        Catch ex As MySqlException When ManejoErroresMySql.EsConflictoTransitorio(ex)
            RegistroErrores.Escribir("Confirmar plazo - conflicto transitorio de base de datos", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeReintento("No se pudo confirmar el plazo"))
        Catch ex As MySqlException When ManejoErroresMySql.EsPerdidaConexion(ex)
            RegistroErrores.Escribir("Confirmar plazo - conexión interrumpida antes de COMMIT", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeConexionInterrumpida("No se pudo confirmar el plazo"))
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return ReconciliarResultadoIncierto(actuacion)
        Catch ex As MySqlException When ex.Number = 1062 AndAlso actuacion.ID = 0
            Try
                Dim idExistente As Integer = _repositorio.ReconciliarActuacion(actuacion)
                If idExistente > 0 Then
                    actuacion.ID = idExistente
                    Return Respuesta.Ok("La actuación ya estaba registrada. Se recuperó el resultado de la confirmación anterior.")
                End If
            Catch exReconciliacion As Exception
                RegistroErrores.Escribir("Reconciliar clave de actuación", exReconciliacion)
            End Try
            Return Respuesta.Fallo("La clave de confirmación ya está en uso y no se pudo verificar el registro. Revise el historial antes de crear otra actuación.")
        Catch ex As Exception
            RegistroErrores.Escribir("Confirmar plazo", ex)
            Return Respuesta.Fallo("No se pudo confirmar el plazo. Verifique los datos y la conexión con la base de datos.")
        End Try
    End Function

    Private Function ReconciliarResultadoIncierto(actuacion As ActuacionProcesal) As Respuesta
        Try
            Dim idExistente As Integer = _repositorio.ReconciliarActuacion(actuacion)
            If idExistente > 0 Then
                actuacion.ID = idExistente
                Return Respuesta.Ok("La actuación quedó registrada y se recuperó el resultado de la confirmación.")
            End If
        Catch ex As Exception
            RegistroErrores.Escribir("Reconciliar actuación después de COMMIT incierto", ex)
        End Try
        Return New Respuesta With {
            .Exito = False,
            .Mensaje = ManejoErroresMySql.MensajeResultadoIncierto() & " Mantenga abierto este formulario y vuelva a confirmar sin modificar los datos.",
            .ResultadoIncierto = True
        }
    End Function

    ''' <summary>
    ''' Consulta los intentos locales de actuaciones del usuario activo.
    ''' Solo elimina un archivo cuando MySQL confirma UUID, contenido y usuario.
    ''' No reejecuta escrituras.
    ''' </summary>
    Public Function ReconciliarPendientesLocales() As Integer
        If Not Permisos.RevalidarSesion() OrElse Not Permisos.Puede("casos.confirmar_plazo") Then Return 0
        Dim idUsuarioSesion As Integer = Sesion.UsuarioActual.ID
        Dim recuperadas As Integer = 0
        For Each pendiente As AlmacenIntentosPendientes.IntentoPendientePersistido In AlmacenIntentosPendientes.LeerTodos()
            If Not Permisos.RevalidarSesion() OrElse Sesion.UsuarioActual Is Nothing OrElse
               Sesion.UsuarioActual.ID <> idUsuarioSesion OrElse Not Permisos.Puede("casos.confirmar_plazo") Then Exit For
            If pendiente.Tipo <> "ACTUACION" OrElse pendiente.IdUsuario <> idUsuarioSesion Then Continue For
            Try
                Dim actuacion As New ActuacionProcesal With {
                    .ClaveIdempotencia = pendiente.Clave,
                    .IDCaso = pendiente.IDCaso,
                    .IDTipoActuacion = pendiente.IDTipoActuacion,
                    .FechaNotificacion = pendiente.FechaNotificacion,
                    .PlazoLegalDias = pendiente.PlazoLegalDias,
                    .Observaciones = pendiente.Observaciones
                }
                If _repositorio.ReconciliarActuacion(actuacion) > 0 Then
                    ' La sesión y el permiso se vuelven a comprobar antes de retirar el respaldo local.
                    If Not Permisos.RevalidarSesion() OrElse Sesion.UsuarioActual Is Nothing OrElse
                       Sesion.UsuarioActual.ID <> idUsuarioSesion OrElse Not Permisos.Puede("casos.confirmar_plazo") Then Exit For
                    AlmacenIntentosPendientes.Eliminar("ACTUACION", pendiente.Clave)
                    recuperadas += 1
                End If
            Catch ex As Exception
                RegistroErrores.Escribir("Reconciliar intento local de actuación", ex)
            End Try
        Next
        Return recuperadas
    End Function

    Public Function ActualizarVencidas() As Integer
        If Not TienePermisoVigente("casos.cumplir_plazo") Then Return 0
        Try
            Return _repositorio.MarcarVencidas()
        Catch ex As MySqlException When ManejoErroresMySql.EsConflictoTransitorio(ex)
            RegistroErrores.Escribir("Actualizar plazos vencidos - conflicto transitorio de base de datos", ex)
            ' Este método conserva el contrato numérico: -1 indica fallo de infraestructura.
            Return -1
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return -1
        Catch ex As Exception
            RegistroErrores.Escribir("Actualizar plazos vencidos", ex)
            ' -1 distingue un fallo de infraestructura de una ejecución correcta
            ' que simplemente no encontró plazos pendientes vencidos.
            Return -1
        End Try
    End Function

    Public Function MarcarCumplida(idActuacion As Integer) As Respuesta
        If Not TienePermisoVigente("casos.cumplir_plazo") Then Return Respuesta.Fallo("No tiene permiso para marcar actuaciones como cumplidas.")

        If idActuacion <= 0 Then Return Respuesta.Fallo("Seleccione una actuación.")
        Try
            Dim filas As Integer = _repositorio.MarcarCumplida(idActuacion)
            If filas = 0 Then Return Respuesta.Fallo("La actuación no existe, ya fue atendida o no está en un estado que permita marcarla como cumplida.")
            Return Respuesta.Ok("Actuación marcada como cumplida.")
        Catch ex As UnauthorizedAccessException
            Return Respuesta.Fallo("La sesión o los permisos cambiaron. Inicie sesión nuevamente o solicite el acceso correspondiente.")
        Catch ex As MySqlException When ManejoErroresMySql.EsConflictoTransitorio(ex)
            RegistroErrores.Escribir("Marcar actuación cumplida - conflicto transitorio de base de datos", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeReintento("No se pudo marcar la actuación como cumplida"))
        Catch ex As ResultadoTransaccionInciertoException
            RegistroErrores.Escribir("Resultado de transacción incierto", ex)
            Return Respuesta.Fallo(ManejoErroresMySql.MensajeResultadoIncierto())
        Catch ex As Exception
            RegistroErrores.Escribir("Marcar actuación cumplida", ex)
            Return Respuesta.Fallo("No se pudo actualizar la actuación. Verifique la conexión y vuelva a intentarlo.")
        End Try
    End Function

    Public Function Actuaciones(idCaso As Integer) As DataTable
        If Not TienePermisoVigente("casos.ver") OrElse idCaso <= 0 Then Return New DataTable()
        Return _repositorio.ActuacionesPorCaso(idCaso)
    End Function

End Class
