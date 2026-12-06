Imports System
Imports System.Data
Imports System.Security.Cryptography
Imports System.Text
Imports MySql.Data.MySqlClient

''' <summary>
''' Conserva el contenido de cada instrumento como versiones inmutables.
''' La versión esperada actúa como control optimista entre estaciones.
''' </summary>
Public Class ContenidoInstrumentoRepositorio
    Inherits RepositorioBase

    Private Const LongitudMaximaContenido As Integer = 1000000

    Public Function ObtenerVersiones(idInstrumento As Integer) As DataTable
        If idInstrumento <= 0 OrElse Not Permisos.TieneAccesoAlguno(
            "protocolo.ver", "protocolo.gestionar", "protocolo.testimonios") Then Return New DataTable()

        Return Consultar(
            "SELECT ID, ID_Instrumento, Numero_Version, Contenido, Hash_SHA256, Fecha_Creacion, Usuario " &
            "FROM Contenido_Instrumento_Versiones WHERE ID_Instrumento = @id " &
            "ORDER BY Numero_Version DESC",
            Sub(comando As MySqlCommand)
                Parametro(comando, "@id", idInstrumento)
            End Sub)
    End Function

    Public Function ObtenerUltimaVersion(idInstrumento As Integer) As DataTable
        If idInstrumento <= 0 OrElse Not Permisos.TieneAccesoAlguno(
            "protocolo.ver", "protocolo.gestionar", "protocolo.testimonios") Then Return New DataTable()

        Return Consultar(
            "SELECT ID, ID_Instrumento, Numero_Version, Contenido, Hash_SHA256, Fecha_Creacion, Usuario " &
            "FROM Contenido_Instrumento_Versiones WHERE ID_Instrumento = @id " &
            "ORDER BY Numero_Version DESC LIMIT 1",
            Sub(comando As MySqlCommand)
                Parametro(comando, "@id", idInstrumento)
            End Sub)
    End Function

    Public Function GuardarNuevaVersion(idInstrumento As Integer,
                                        contenido As String,
                                        versionEsperada As Integer,
                                        ByRef nuevaVersion As Integer,
                                        ByRef motivo As String) As Boolean
        If Not Permisos.TieneAcceso("protocolo.gestionar") Then
            Throw New UnauthorizedAccessException("No tiene permiso para redactar instrumentos notariales.")
        End If
        If idInstrumento <= 0 Then Throw New ArgumentOutOfRangeException(NameOf(idInstrumento))
        If versionEsperada < 0 Then Throw New ArgumentOutOfRangeException(NameOf(versionEsperada))
        If String.IsNullOrWhiteSpace(contenido) Then Throw New ArgumentException("El contenido de la escritura no puede estar vacío.", NameOf(contenido))
        If contenido.Length > LongitudMaximaContenido Then
            Throw New ArgumentException("El contenido supera el máximo permitido de 1,000,000 caracteres.", NameOf(contenido))
        End If

        nuevaVersion = 0
        motivo = String.Empty
        Dim hash As String = CalcularHash(contenido)

        Using conexion As MySqlConnection = CrearConexion()
            Using transaccion As MySqlTransaction = conexion.BeginTransaction(IsolationLevel.ReadCommitted)
                Try
                    Dim idLibro As Integer = 0
                    Using comando As New MySqlCommand(
                        "SELECT ID_Libro FROM Instrumentos WHERE ID = @id",
                        conexion, transaccion)
                        Parametro(comando, "@id", idInstrumento)
                        Dim valor As Object = comando.ExecuteScalar()
                        If valor IsNot Nothing AndAlso Not Convert.IsDBNull(valor) Then idLibro = Convert.ToInt32(valor)
                    End Using
                    If idLibro <= 0 Then
                        motivo = "El instrumento seleccionado ya no existe."
                        transaccion.Rollback()
                        Return False
                    End If

                    Dim estadoLibro As String = Nothing
                    Using comando As New MySqlCommand(
                        "SELECT Estado FROM Libros_Protocolo WHERE ID = @id FOR UPDATE",
                        conexion, transaccion)
                        Parametro(comando, "@id", idLibro)
                        Dim valor As Object = comando.ExecuteScalar()
                        If valor IsNot Nothing AndAlso Not Convert.IsDBNull(valor) Then estadoLibro = Convert.ToString(valor)
                    End Using
                    If estadoLibro <> "Vigente" Then
                        motivo = "No se puede redactar ni modificar el contenido de un libro cerrado o entregado."
                        transaccion.Rollback()
                        Return False
                    End If

                    Dim estadoInstrumento As String = Nothing
                    Using comando As New MySqlCommand(
                        "SELECT Estado FROM Instrumentos WHERE ID = @id AND ID_Libro = @libro FOR UPDATE",
                        conexion, transaccion)
                        Parametro(comando, "@id", idInstrumento)
                        Parametro(comando, "@libro", idLibro)
                        Dim valor As Object = comando.ExecuteScalar()
                        If valor IsNot Nothing AndAlso Not Convert.IsDBNull(valor) Then estadoInstrumento = Convert.ToString(valor)
                    End Using
                    If estadoInstrumento <> "Vigente" Then
                        motivo = "No se puede redactar ni modificar una escritura inexistente o anulada."
                        transaccion.Rollback()
                        Return False
                    End If

                    Dim testimonios As Integer
                    Using comando As New MySqlCommand(
                        "SELECT COUNT(*) FROM Testimonios_Expedidos WHERE ID_Instrumento = @id",
                        conexion, transaccion)
                        Parametro(comando, "@id", idInstrumento)
                        testimonios = Convert.ToInt32(comando.ExecuteScalar())
                    End Using
                    If testimonios > 0 Then
                        motivo = "La escritura ya tiene testimonios expedidos. Su contenido queda bloqueado para conservar el historial."
                        transaccion.Rollback()
                        Return False
                    End If

                    Dim versionActual As Integer
                    Using comando As New MySqlCommand(
                        "SELECT COALESCE(MAX(Numero_Version), 0) FROM Contenido_Instrumento_Versiones " &
                        "WHERE ID_Instrumento = @id",
                        conexion, transaccion)
                        Parametro(comando, "@id", idInstrumento)
                        versionActual = Convert.ToInt32(comando.ExecuteScalar())
                    End Using
                    If versionActual <> versionEsperada Then
                        motivo = "El contenido fue actualizado desde otra estación. Recargue la última versión antes de guardar."
                        transaccion.Rollback()
                        Return False
                    End If

                    nuevaVersion = versionActual + 1
                    Using comando As New MySqlCommand(
                        "INSERT INTO Contenido_Instrumento_Versiones " &
                        "(ID_Instrumento, Numero_Version, Contenido, Hash_SHA256, Usuario) " &
                        "VALUES (@instrumento, @version, @contenido, @hash, @usuario)",
                        conexion, transaccion)
                        Parametro(comando, "@instrumento", idInstrumento)
                        Parametro(comando, "@version", nuevaVersion)
                        Parametro(comando, "@contenido", contenido)
                        Parametro(comando, "@hash", hash)
                        Parametro(comando, "@usuario", Sesion.NombreUsuario)
                        comando.ExecuteNonQuery()
                    End Using

                    AuditarEnTransaccion(conexion, transaccion,
                        If(versionActual = 0, "CREAR_CONTENIDO", "NUEVA_VERSION_CONTENIDO"),
                        "Contenido_Instrumento_Versiones", idInstrumento,
                        "Versión " & nuevaVersion.ToString() & "; SHA-256: " & hash)
                    ConfirmarTransaccion(transaccion)
                Catch ex As ResultadoTransaccionInciertoException
                    Throw
                Catch
                    Try
                        transaccion.Rollback()
                    Catch
                        ' Se conserva la excepción original.
                    End Try
                    Throw
                End Try
            End Using
        End Using

        Return True
    End Function

    Private Shared Function CalcularHash(contenido As String) As String
        Using sha As SHA256 = SHA256.Create()
            Dim bytes As Byte() = Encoding.UTF8.GetBytes(contenido)
            Dim hash As Byte() = sha.ComputeHash(bytes)
            Return BitConverter.ToString(hash).Replace("-", String.Empty).ToLowerInvariant()
        End Using
    End Function
End Class
