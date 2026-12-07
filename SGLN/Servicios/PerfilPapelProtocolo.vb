Imports System
Imports System.Globalization
Imports System.IO
Imports System.Security.Cryptography
Imports System.Text
Imports System.Xml.Serialization

''' <summary>
''' Perfil físico de papel protocolo asociado a una impresora de Windows.
''' Los valores no se presumen: el perfil nace sin calibrar y no habilita impresión.
''' </summary>
<Serializable()>
Public Class PerfilPapelProtocolo

    Public Property NombreImpresora As String
    Public Property NombrePapel As String
    Public Property AnchoPapelMm As Decimal
    Public Property AltoPapelMm As Decimal
    Public Property MargenIzquierdoMm As Decimal
    Public Property MargenSuperiorMm As Decimal
    Public Property MargenDerechoMm As Decimal
    Public Property MargenInferiorMm As Decimal
    Public Property DesplazamientoXmm As Decimal
    Public Property DesplazamientoYmm As Decimal
    Public Property InterlineadoMm As Decimal
    Public Property DpiHorizontal As Integer
    Public Property DpiVertical As Integer
    Public Property Calibrado As Boolean
    Public Property FechaCalibracion As DateTime

    Public Sub New()
        NombreImpresora = ""
        NombrePapel = ""
        DpiHorizontal = 96
        DpiVertical = 96
        Calibrado = False
        FechaCalibracion = DateTime.MinValue
    End Sub

    Public Function ValidarConfiguracion() As String
        If String.IsNullOrWhiteSpace(NombreImpresora) Then Return "Seleccione una impresora."
        If NombreImpresora.Trim().Length > 255 Then Return "El nombre de impresora no es válido."
        If String.IsNullOrWhiteSpace(NombrePapel) Then Return "Indique el tipo o nombre del papel protocolo."
        If NombrePapel.Trim().Length > 100 Then Return "El nombre del papel no puede superar 100 caracteres."

        If AnchoPapelMm < 100D OrElse AnchoPapelMm > 500D Then Return "El ancho del papel debe estar entre 100 y 500 mm."
        If AltoPapelMm < 100D OrElse AltoPapelMm > 600D Then Return "El alto del papel debe estar entre 100 y 600 mm."

        If MargenIzquierdoMm < 0D OrElse MargenSuperiorMm < 0D OrElse
           MargenDerechoMm < 0D OrElse MargenInferiorMm < 0D Then
            Return "Los márgenes no pueden ser negativos."
        End If

        If MargenIzquierdoMm + MargenDerechoMm >= AnchoPapelMm Then Return "Los márgenes horizontales consumen todo el ancho del papel."
        If MargenSuperiorMm + MargenInferiorMm >= AltoPapelMm Then Return "Los márgenes verticales consumen todo el alto del papel."
        If Math.Abs(DesplazamientoXmm) > 30D OrElse Math.Abs(DesplazamientoYmm) > 30D Then
            Return "Los desplazamientos de calibración no pueden superar 30 mm."
        End If
        If InterlineadoMm < 2D OrElse InterlineadoMm > 20D Then Return "El interlineado debe estar entre 2 y 20 mm."
        If DpiHorizontal < 72 OrElse DpiHorizontal > 1200 OrElse
           DpiVertical < 72 OrElse DpiVertical > 1200 Then
            Return "La resolución de impresión debe estar entre 72 y 1200 DPI."
        End If
        Return ""
    End Function

    Public Function Validar() As String
        Dim errorConfiguracion As String = ValidarConfiguracion()
        If errorConfiguracion <> "" Then Return errorConfiguracion
        If Not Calibrado Then Return "El perfil todavía no está calibrado con una hoja física."
        If FechaCalibracion = DateTime.MinValue OrElse FechaCalibracion > DateTime.Now.AddMinutes(5) Then
            Return "La fecha de calibración no es válida."
        End If
        Return ""
    End Function

    Public Shared Function CrearSinCalibrar(nombreImpresora As String) As PerfilPapelProtocolo
        Return New PerfilPapelProtocolo With {
            .NombreImpresora = If(nombreImpresora, "").Trim(),
            .Calibrado = False
        }
    End Function

    ''' <summary>
    ''' Carga el perfil local de la impresora. Si no existe, devuelve uno sin calibrar.
    ''' No consulta ni modifica MySQL.
    ''' </summary>
    Public Shared Function Cargar(nombreImpresora As String) As PerfilPapelProtocolo
        Dim nombre As String = If(nombreImpresora, "").Trim()
        If nombre = "" Then Return CrearSinCalibrar("")

        Dim ruta As String = ObtenerRuta(nombre)
        If Not File.Exists(ruta) Then Return CrearSinCalibrar(nombre)

        Dim serializador As New XmlSerializer(GetType(PerfilPapelProtocolo))
        Using flujo As New FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.Read)
            Dim perfil As PerfilPapelProtocolo = DirectCast(serializador.Deserialize(flujo), PerfilPapelProtocolo)
            If Not String.Equals(perfil.NombreImpresora, nombre, StringComparison.OrdinalIgnoreCase) Then
                Throw New InvalidDataException("El perfil encontrado no corresponde a la impresora seleccionada.")
            End If
            Return perfil
        End Using
    End Function

    ''' <summary>
    ''' Guarda medidas como borrador. Un borrador nunca se considera calibrado ni habilita impresión.
    ''' </summary>
    Public Sub GuardarBorrador()
        Dim errorValidacion As String = ValidarConfiguracion()
        If errorValidacion <> "" Then Throw New InvalidOperationException(errorValidacion)
        Calibrado = False
        FechaCalibracion = DateTime.MinValue
        GuardarArchivo()
    End Sub

    ''' <summary>
    ''' Guarda atómicamente un perfil que ya fue calibrado físicamente.
    ''' </summary>
    Public Sub Guardar()
        Dim errorValidacion As String = Validar()
        If errorValidacion <> "" Then Throw New InvalidOperationException(errorValidacion)
        GuardarArchivo()
    End Sub

    Private Sub GuardarArchivo()
        Dim carpeta As String = Path.GetDirectoryName(ObtenerRuta(NombreImpresora))
        Directory.CreateDirectory(carpeta)
        Dim destino As String = ObtenerRuta(NombreImpresora)
        Dim temporal As String = destino & "." & Guid.NewGuid().ToString("N") & ".tmp"
        Dim serializador As New XmlSerializer(GetType(PerfilPapelProtocolo))

        Try
            Using flujo As New FileStream(temporal, FileMode.CreateNew, FileAccess.Write, FileShare.None)
                serializador.Serialize(flujo, Me)
                flujo.Flush(True)
            End Using

            If File.Exists(destino) Then
                File.Replace(temporal, destino, Nothing)
            Else
                File.Move(temporal, destino)
            End If
        Finally
            If File.Exists(temporal) Then File.Delete(temporal)
        End Try
    End Sub

    Private Shared Function ObtenerRuta(nombreImpresora As String) As String
        Dim bytes As Byte() = Encoding.UTF8.GetBytes(If(nombreImpresora, "").Trim().ToUpperInvariant())
        Dim hash As String
        Using sha As SHA256 = SHA256.Create()
            hash = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant()
        End Using

        Dim carpeta As String = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PCDatosSV", "SGLN", "PerfilesProtocolo")
        Return Path.Combine(carpeta, hash & ".xml")
    End Function

End Class
