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

    Public Function MensajeReintento(operacion As String) As String
        Dim nombre As String = If(String.IsNullOrWhiteSpace(operacion), "La operación", operacion.Trim())
        Return nombre & " no pudo confirmarse porque la base de datos detectó " &
               "un conflicto de concurrencia o agotó el tiempo de espera de un bloqueo. " &
               "La transacción fue cancelada. Espere unos segundos, actualice la información " &
               "y vuelva a intentarlo. Si el problema persiste, contacte al administrador."
    End Function

End Module
