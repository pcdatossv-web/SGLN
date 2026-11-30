Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Runtime.Serialization
Imports System.Runtime.Serialization.Json
Imports System.Security.Cryptography
Imports System.Text

''' <summary>Almacén local cifrado de altas idempotentes; no guarda credenciales.</summary>
Public NotInheritable Class AlmacenIntentosPendientes
    Private Const VersionFormato As Integer = 1
    Private Const MaximoBytes As Integer = 262144
    Private Shared ReadOnly BloqueoAlmacen As New Object()
    Private Shared ReadOnly Entropia As Byte() = Encoding.UTF8.GetBytes("SGLN|IntentosPendientes|DPAPI|v1")
    Private Shared ReadOnly Carpeta As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SGLN\IntentosPendientes")
    Private Sub New()
    End Sub

    <DataContract>
    Public Class IntentoPendientePersistido
        <DataMember(Order:=1)> Public Property Version As Integer
        <DataMember(Order:=2)> Public Property Tipo As String
        <DataMember(Order:=3)> Public Property Clave As String
        <DataMember(Order:=4)> Public Property Usuario As String
        <DataMember(Order:=5)> Public Property IdUsuario As Integer
        <DataMember(Order:=6)> Public Property CreadoUtc As DateTime
        <DataMember(Order:=7)> Public Property IDCaso As Integer
        <DataMember(Order:=8)> Public Property IDTipoActuacion As Integer
        <DataMember(Order:=9)> Public Property FechaNotificacion As DateTime
        <DataMember(Order:=10)> Public Property PlazoLegalDias As Integer
        <DataMember(Order:=11)> Public Property Observaciones As String
        <DataMember(Order:=12)> Public Property IDInstrumento As Integer?
        <DataMember(Order:=13)> Public Property IDCliente As Integer
        <DataMember(Order:=14)> Public Property TipoOperacion As String
        <DataMember(Order:=15)> Public Property Monto As Decimal
        <DataMember(Order:=16)> Public Property Moneda As String
        <DataMember(Order:=17)> Public Property FechaOperacion As DateTime
        <DataMember(Order:=18)> Public Property Descripcion As String
        <DataMember(Order:=19)> Public Property TipoDerecho As String
        <DataMember(Order:=20)> Public Property FechaSolicitud As DateTime
        <DataMember(Order:=21)> Public Property ProrrogaAplicada As Boolean
        <DataMember(Order:=22)> Public Property Detalle As String

        ''' <summary>Texto breve para identificar el intento en el selector de recuperación.</summary>
        Public ReadOnly Property TextoLista As String
            Get
                Select Case Tipo
                    Case "ACTUACION"
                        Return "Actuación · Caso " & IDCaso.ToString() & " · " & FechaNotificacion.ToString("dd/MM/yyyy") & " · " & Clave
                    Case "LDAFT"
                        Return "LDA/FT · " & TipoOperacion & " · " & Monto.ToString("N2") & " " & Moneda & " · " & FechaOperacion.ToString("dd/MM/yyyy") & " · " & Clave
                    Case "ARCO"
                        Return "ARCO · Cliente " & IDCliente.ToString() & " · " & TipoDerecho & " · " & FechaSolicitud.ToString("dd/MM/yyyy") & " · " & Clave
                    Case Else
                        Return "Intento pendiente · " & Clave
                End Select
            End Get
        End Property
    End Class

    Public Shared Sub Guardar(a As ActuacionProcesal)
        If a Is Nothing Then Throw New ArgumentNullException(NameOf(a))
        GuardarInterno(New IntentoPendientePersistido With {.Tipo="ACTUACION", .Clave=ClaveValida(a.ClaveIdempotencia), .IDCaso=a.IDCaso, .IDTipoActuacion=a.IDTipoActuacion, .FechaNotificacion=a.FechaNotificacion.Date, .PlazoLegalDias=a.PlazoLegalDias, .Observaciones=If(a.Observaciones,"").Trim()})
    End Sub
    Public Shared Sub Guardar(o As OperacionLdaft)
        If o Is Nothing Then Throw New ArgumentNullException(NameOf(o))
        GuardarInterno(New IntentoPendientePersistido With {.Tipo="LDAFT", .Clave=ClaveValida(o.ClaveIdempotencia), .IDCaso=If(o.IDCaso,0), .IDInstrumento=o.IDInstrumento, .TipoOperacion=If(o.TipoOperacion,""), .Monto=o.Monto, .Moneda=If(o.Moneda,"").Trim().ToUpperInvariant(), .FechaOperacion=o.FechaOperacion.Date, .Descripcion=If(o.Descripcion,"").Trim(), .Observaciones=If(o.Observaciones,"").Trim()})
    End Sub
    Public Shared Sub Guardar(s As SolicitudArco)
        If s Is Nothing Then Throw New ArgumentNullException(NameOf(s))
        GuardarInterno(New IntentoPendientePersistido With {.Tipo="ARCO", .Clave=ClaveValida(s.ClaveIdempotencia), .IDCliente=s.IDCliente, .TipoDerecho=If(s.TipoDerecho,""), .FechaSolicitud=s.FechaSolicitud.Date, .ProrrogaAplicada=s.ProrrogaAplicada, .Detalle=If(s.Detalle,"").Trim()})
    End Sub

    Public Shared Function LeerTodos() As List(Of IntentoPendientePersistido)
        Dim salida As New List(Of IntentoPendientePersistido)()
        If Not Directory.Exists(Carpeta) Then Return salida
        For Each ruta In Directory.GetFiles(Carpeta,"*.sglnp",SearchOption.TopDirectoryOnly)
            Try
                salida.Add(LeerArchivoValidandoNombre(ruta))
            Catch ex As Exception
                ' Un archivo corrupto o de otra identidad DPAPI nunca se elimina automáticamente.
                RegistroErrores.Escribir("DPAPI - lectura fallida; archivo pendiente conservado",ex)
            End Try
        Next
        Return salida
    End Function

    Public Shared Sub Eliminar(tipo As String, clave As String)
        If Sesion.UsuarioActual Is Nothing OrElse Sesion.UsuarioActual.ID<=0 Then
            Throw New UnauthorizedAccessException("No hay una sesión válida para limpiar el intento pendiente.")
        End If
        Dim ruta=Path.Combine(Carpeta,Archivo(tipo,ClaveValida(clave)))
        SyncLock BloqueoAlmacen
            If Not File.Exists(ruta) Then Return
            Dim existente As IntentoPendientePersistido=LeerArchivo(ruta)
            If Not String.Equals(existente.Tipo,tipo,StringComparison.Ordinal) OrElse
               Not String.Equals(existente.Clave,ClaveValida(clave),StringComparison.OrdinalIgnoreCase) Then
                Throw New InvalidDataException("El archivo no corresponde al tipo y UUID solicitado; se conserva.")
            End If
            If existente.IdUsuario<>Sesion.UsuarioActual.ID Then
                Throw New UnauthorizedAccessException("No se puede limpiar un intento perteneciente a otro usuario.")
            End If
            File.Delete(ruta)
        End SyncLock
    End Sub
    ''' <summary>
    ''' Devuelve exclusivamente los intentos del usuario autenticado y del tipo solicitado.
    ''' Los archivos de otros usuarios permanecen inaccesibles desde la interfaz actual.
    ''' </summary>
    Public Shared Function LeerPendientesUsuario(tipo As String) As List(Of IntentoPendientePersistido)
        If Sesion.UsuarioActual Is Nothing OrElse Sesion.UsuarioActual.ID <= 0 Then
            Throw New UnauthorizedAccessException("No hay una sesión válida para recuperar intentos pendientes.")
        End If
        If tipo <> "ACTUACION" AndAlso tipo <> "LDAFT" AndAlso tipo <> "ARCO" Then
            Throw New ArgumentException("Tipo de intento pendiente no válido.", NameOf(tipo))
        End If

        Dim idUsuarioActual As Integer = Sesion.UsuarioActual.ID
        Dim salida As New List(Of IntentoPendientePersistido)()
        For Each item As IntentoPendientePersistido In LeerTodos()
            If item.IdUsuario = idUsuarioActual AndAlso String.Equals(item.Tipo, tipo, StringComparison.Ordinal) Then
                salida.Add(item)
            End If
        Next
        salida.Sort(Function(a, b) a.CreadoUtc.CompareTo(b.CreadoUtc))
        Return salida
    End Function

    ''' <summary>
    ''' Diagnostica los archivos locales sin exponer rutas, nombres ni contenido.
    ''' Los archivos que no pueden leerse se contabilizan, pero nunca se eliminan.
    ''' </summary>
    Public NotInheritable Class DiagnosticoAlmacen
        Public Property Total As Integer
        Public Property Legibles As Integer
        Public Property Ilegibles As Integer
    End Class

    Public Shared Function ObtenerDiagnostico() As DiagnosticoAlmacen
        Dim resultado As New DiagnosticoAlmacen()
        SyncLock BloqueoAlmacen
            If Not Directory.Exists(Carpeta) Then Return resultado
            Dim archivos As String() = Directory.GetFiles(Carpeta, "*.sglnp", SearchOption.TopDirectoryOnly)
            resultado.Total = archivos.Length
            For Each ruta As String In archivos
                Try
                    LeerArchivoValidandoNombre(ruta)
                    resultado.Legibles += 1
                Catch ex As Exception
                    resultado.Ilegibles += 1
                    RegistroErrores.Escribir("DPAPI - diagnóstico de intento local; archivo conservado", ex)
                End Try
            Next
        End SyncLock
        Return resultado
    End Function

    Public Shared Function CantidadPendiente() As Integer
        If Not Directory.Exists(Carpeta) Then Return 0
        Return Directory.GetFiles(Carpeta,"*.sglnp",SearchOption.TopDirectoryOnly).Length
    End Function

    Private Shared Sub GuardarInterno(item As IntentoPendientePersistido)
        If Sesion.UsuarioActual Is Nothing OrElse Sesion.UsuarioActual.ID<=0 Then Throw New UnauthorizedAccessException("No hay sesión válida para asociar el intento.")
        item.Version=VersionFormato : item.Usuario=Sesion.NombreUsuario : item.IdUsuario=Sesion.UsuarioActual.ID : item.CreadoUtc=DateTime.UtcNow
        Validar(item) : Directory.CreateDirectory(Carpeta)
        Dim plano As Byte()
        Using ms As New MemoryStream()
            Dim serializador As New DataContractJsonSerializer(GetType(IntentoPendientePersistido))
            serializador.WriteObject(ms, item)
            plano=ms.ToArray()
        End Using
        If plano.Length=0 OrElse plano.Length>MaximoBytes Then Throw New InvalidDataException("El intento supera el tamaño permitido.")
        Dim cifrado=ProtectedData.Protect(plano,Entropia,DataProtectionScope.CurrentUser)
        Dim destino=Path.Combine(Carpeta,Archivo(item.Tipo,item.Clave))
        Dim temporal=destino & "." & Guid.NewGuid().ToString("N") & ".tmp"
        SyncLock BloqueoAlmacen
            Try
                If File.Exists(destino) Then
                    Dim existente As IntentoPendientePersistido=LeerArchivo(destino)
                    If Not MismoContenido(existente,item) Then
                        Throw New InvalidOperationException("Ya existe un intento con este UUID y un contenido diferente. Se conserva el original y no se envía la escritura.")
                    End If
                    ' Reintento idéntico: conservar el archivo original y su fecha de creación.
                    Return
                End If
                Using fs As New FileStream(temporal,FileMode.CreateNew,FileAccess.Write,FileShare.None)
                    fs.Write(cifrado,0,cifrado.Length) : fs.Flush(True)
                End Using
                Try
                    File.Move(temporal,destino)
                Catch ex As IOException When File.Exists(destino)
                    ' Otro hilo/proceso pudo crear el mismo UUID entre la comprobación y el movimiento.
                    Dim existente As IntentoPendientePersistido=LeerArchivo(destino)
                    If Not MismoContenido(existente,item) Then
                        Throw New InvalidOperationException("Existe un intento concurrente con el mismo UUID y contenido diferente. Se conserva el original.",ex)
                    End If
                End Try
            Finally
                If File.Exists(temporal) Then
                    Try : File.Delete(temporal) : Catch : End Try
                End If
            End Try
        End SyncLock
    End Sub

    ''' <summary>
    ''' Impide que copias renombradas de un archivo válido generen intentos duplicados
    ''' durante la reconciliación. El nombre debe corresponder al tipo y UUID cifrados.
    ''' </summary>
    Private Shared Function LeerArchivoValidandoNombre(ruta As String) As IntentoPendientePersistido
        Dim item As IntentoPendientePersistido = LeerArchivo(ruta)
        Dim nombreEsperado As String = Archivo(item.Tipo, item.Clave)
        If Not String.Equals(Path.GetFileName(ruta), nombreEsperado, StringComparison.OrdinalIgnoreCase) Then
            Throw New InvalidDataException("El nombre del archivo no corresponde al tipo y UUID almacenados.")
        End If
        Return item
    End Function

    Private Shared Function LeerArchivo(ruta As String) As IntentoPendientePersistido
        Dim cifrado=File.ReadAllBytes(ruta)
        If cifrado.Length=0 OrElse cifrado.Length>MaximoBytes*2 Then Throw New InvalidDataException("Tamaño de intento cifrado no válido.")
        Dim plano=ProtectedData.Unprotect(cifrado,Entropia,DataProtectionScope.CurrentUser)
        If plano.Length=0 OrElse plano.Length>MaximoBytes Then Throw New InvalidDataException("Tamaño de intento descifrado no válido.")
        Using ms As New MemoryStream(plano,False)
            Dim ser As New DataContractJsonSerializer(GetType(IntentoPendientePersistido))
            Dim item=DirectCast(ser.ReadObject(ms),IntentoPendientePersistido)
            If ms.Position<>ms.Length Then Throw New InvalidDataException("El archivo contiene datos adicionales no admitidos.")
            Validar(item)
            Return item
        End Using
    End Function

    Private Shared Function MismoContenido(a As IntentoPendientePersistido,b As IntentoPendientePersistido) As Boolean
        If a Is Nothing OrElse b Is Nothing OrElse a.IdUsuario<>b.IdUsuario OrElse
           Not String.Equals(a.Usuario,b.Usuario,StringComparison.Ordinal) OrElse
           Not String.Equals(a.Tipo,b.Tipo,StringComparison.Ordinal) OrElse
           Not String.Equals(a.Clave,b.Clave,StringComparison.OrdinalIgnoreCase) Then Return False
        Select Case a.Tipo
            Case "ACTUACION"
                Return a.IDCaso=b.IDCaso AndAlso a.IDTipoActuacion=b.IDTipoActuacion AndAlso
                    a.FechaNotificacion.Date=b.FechaNotificacion.Date AndAlso
                    a.PlazoLegalDias=b.PlazoLegalDias AndAlso
                    String.Equals(If(a.Observaciones,""),If(b.Observaciones,""),StringComparison.Ordinal)
            Case "LDAFT"
                Return a.IDCaso=b.IDCaso AndAlso Nullable.Equals(a.IDInstrumento,b.IDInstrumento) AndAlso
                    String.Equals(a.TipoOperacion,b.TipoOperacion,StringComparison.Ordinal) AndAlso
                    a.Monto=b.Monto AndAlso String.Equals(a.Moneda,b.Moneda,StringComparison.Ordinal) AndAlso
                    a.FechaOperacion.Date=b.FechaOperacion.Date AndAlso
                    String.Equals(If(a.Descripcion,""),If(b.Descripcion,""),StringComparison.Ordinal) AndAlso
                    String.Equals(If(a.Observaciones,""),If(b.Observaciones,""),StringComparison.Ordinal)
            Case "ARCO"
                Return a.IDCliente=b.IDCliente AndAlso
                    String.Equals(a.TipoDerecho,b.TipoDerecho,StringComparison.Ordinal) AndAlso
                    a.FechaSolicitud.Date=b.FechaSolicitud.Date AndAlso
                    a.ProrrogaAplicada=b.ProrrogaAplicada AndAlso
                    String.Equals(If(a.Detalle,""),If(b.Detalle,""),StringComparison.Ordinal)
            Case Else
                Return False
        End Select
    End Function

    Private Shared Sub Validar(i As IntentoPendientePersistido)
        If i Is Nothing OrElse i.Version<>VersionFormato Then Throw New InvalidDataException("Versión de intento pendiente no compatible.")
        i.Clave=ClaveValida(i.Clave)
        If i.IdUsuario<=0 OrElse String.IsNullOrWhiteSpace(i.Usuario) Then Throw New InvalidDataException("Identidad del intento no válida.")
        Select Case i.Tipo
            Case "ACTUACION"
                If i.IDCaso<=0 OrElse i.IDTipoActuacion<=0 OrElse i.PlazoLegalDias<=0 OrElse i.FechaNotificacion=DateTime.MinValue Then Throw New InvalidDataException("Actuación pendiente incompleta.")
            Case "LDAFT"
                If i.Monto<=0D OrElse String.IsNullOrWhiteSpace(i.TipoOperacion) OrElse String.IsNullOrWhiteSpace(i.Moneda) OrElse i.FechaOperacion=DateTime.MinValue Then Throw New InvalidDataException("Operación pendiente incompleta.")
            Case "ARCO"
                If i.IDCliente<=0 OrElse String.IsNullOrWhiteSpace(i.TipoDerecho) OrElse i.FechaSolicitud=DateTime.MinValue Then Throw New InvalidDataException("Solicitud ARCO pendiente incompleta.")
            Case Else
                Throw New InvalidDataException("Tipo de intento pendiente desconocido.")
        End Select
    End Sub
    Private Shared Function ClaveValida(valor As String) As String
        Dim g As Guid
        If Not Guid.TryParse(If(valor,""),g) OrElse g=Guid.Empty Then Throw New ArgumentException("UUID de idempotencia no válido.")
        Return g.ToString("D")
    End Function
    Private Shared Function Archivo(tipo As String, clave As String) As String
        If tipo<>"ACTUACION" AndAlso tipo<>"LDAFT" AndAlso tipo<>"ARCO" Then Throw New ArgumentException("Tipo de intento no válido.")
        Return tipo & "_" & clave.Replace("-","") & ".sglnp"
    End Function
End Class
