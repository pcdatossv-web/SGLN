Imports MySql.Data.MySqlClient

''' <summary>
''' Clasifica fallos transitorios de concurrencia de MySQL sin confundirlos
''' con errores de autorización, integridad o reglas de negocio.
''' </summary>
Public Module ManejoErroresMySql

    Public Function EsConflictoTransitorio(ex As MySqlException) As Boolean
        If ex Is Nothing Then Return False

        ' 1205: lock wait timeout exceeded.
        ' 1213: deadlock found; transaction rolled back.
        Return ex.Number = 1205 OrElse ex.Number = 1213
    End Function

    ''' <summary>
    ''' Detecta códigos documentados de conexión perdida durante una operación
    ''' de confirmación. No confunde interbloqueos ni errores de integridad.
    ''' </summary>
    Public Function EsPerdidaConexion(ex As Exception) As Boolean
        Dim actual As Exception = ex
        While actual IsNot Nothing
            If TypeOf actual Is MySqlException Then
                Dim numero As Integer = DirectCast(actual, MySqlException).Number
                If numero = 2006 OrElse numero = 2013 OrElse numero = 2055 Then Return True
            End If

            ' MySql.Data puede propagar la causa de transporte como excepción
            ' interna en lugar de conservar un código MySQL específico.
            If TypeOf actual Is System.IO.IOException OrElse
               TypeOf actual Is System.Net.Sockets.SocketException OrElse
               TypeOf actual Is TimeoutException Then Return True

            actual = actual.InnerException
        End While
        Return False
    End Function

    Public Function MensajeResultadoIncierto() As String
        Return "Se perdió la conexión mientras se confirmaba el cambio. No es posible determinar " &
               "si la base de datos lo guardó. No repita la operación todavía: actualice la " &
               "información y compruebe si el cambio ya aparece. Si no puede verificarlo, " &
               "solicite revisión al administrador."
    End Function

    Public Function MensajeReintento(operacion As String) As String
        Dim nombre As String = If(String.IsNullOrWhiteSpace(operacion), "La operación", operacion.Trim())
        Return nombre & " no pudo completarse porque la base de datos detectó " &
               "un conflicto de concurrencia o agotó el tiempo de espera de un bloqueo. " &
               "El cambio afectado no se confirmó. Actualice la información antes de reintentar. " &
               "Si el problema persiste, contacte al administrador."
    End Function

End Module
