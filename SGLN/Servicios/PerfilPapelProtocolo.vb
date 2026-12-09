Imports System
Imports System.Drawing.Printing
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
        DpiHorizontal = 0
        DpiVertical = 0
        Calibrado = False
        FechaCalibracion = DateTime.MinValue
    End Sub

    Public Function ValidarConfiguracion() As String
        If String.IsNullOrWhiteSpace(NombreImpresora) Then Return "Seleccione una impresora."
        If NombreImpresora.Trim().Length > 255 Then Return "El nombre de impresora no es válido."
        If String.IsNullOrWhiteSpace(NombrePapel) Then Return "Indique el tipo o nombre del papel protocolo."
        If NombrePapel.Trim().Length > 100 Then Return "El nombre del papel no puede superar 100 caracteres."

        If AnchoPapelMm <= 100D OrElse AnchoPapelMm > 500D Then Return "El ancho del papel debe estar entre 100 y 500 mm."
        If AltoPapelMm <= 100D OrElse AltoPapelMm > 600D Then Return "El alto del papel debe estar entre 100 y 600 mm."

        If MargenIzquierdoMm < 0D OrElse MargenSuperiorMm < 0D OrElse
           MargenDerechoMm < 0D OrElse MargenInferiorMm < 0D Then
            Return "Los márgenes no pueden ser negativos."
        End If

        If MargenIzquierdoMm + MargenDerechoMm >= AnchoPapelMm Then Return "Los márgenes horizontales consumen todo el ancho del papel."
        If MargenSuperiorMm + MargenInferiorMm >= AltoPapelMm Then Return "Los márgenes verticales consumen todo el alto del papel."
        If Math.Abs(DesplazamientoXmm) > 30D OrElse Math.Abs(DesplazamientoYmm) > 30D Then
            Return "Los desplazamientos de calibración no pueden superar 30 mm."
        End If

        ' Validar el área resultante, no solo cada margen por separado.
        ' Un desplazamiento puede empujar el texto fuera de la hoja aunque
        ' los márgenes individuales sean correctos.
        Dim inicioTextoX As Decimal = MargenIzquierdoMm + DesplazamientoXmm
        Dim finTextoX As Decimal = AnchoPapelMm - MargenDerechoMm + DesplazamientoXmm
        Dim inicioTextoY As Decimal = MargenSuperiorMm + DesplazamientoYmm
        Dim finTextoY As Decimal = AltoPapelMm - MargenInferiorMm + DesplazamientoYmm

        If inicioTextoX < 0D OrElse finTextoX > AnchoPapelMm OrElse finTextoX <= inicioTextoX Then
            Return "Los márgenes y el desplazamiento horizontal sitúan el área de texto fuera del papel."
        End If
        If inicioTextoY < 0D OrElse finTextoY > AltoPapelMm OrElse finTextoY <= inicioTextoY Then
            Return "Los márgenes y el desplazamiento vertical sitúan el área de texto fuera del papel."
        End If

        If InterlineadoMm < 2D OrElse InterlineadoMm > 20D Then Return "El interlineado debe estar entre 2 y 20 mm."
        Return ""
    End Function

    Public Function Validar() As String
        Dim errorConfiguracion As String = ValidarConfiguracion()
        If errorConfiguracion <> "" Then Return errorConfiguracion
        If Not Calibrado Then Return "El perfil todavía no está calibrado con una hoja física."
        If DpiHorizontal < 72 OrElse DpiHorizontal > 1200 OrElse
           DpiVertical < 72 OrElse DpiVertical > 1200 Then
            Return "La resolución real de la impresora no está registrada."
        End If
        If FechaCalibracion = DateTime.MinValue OrElse FechaCalibracion > DateTime.Now.AddMinutes(5) Then
            Return "La fecha de calibración no es válida."
        End If
        Return ""
    End Function

    ''' <summary>
    ''' Habilita el estado calibrado únicamente después de que el operador confirme
    ''' que imprimió y midió la hoja de prueba en papel común de descarte.
    ''' La persistencia se realiza después mediante Guardar().
    ''' </summary>
    Public Function ConfirmarCalibracionFisica(
        confirmacionMedicionEnPapelComun As Boolean,
        dpiHorizontalReal As Integer,
        dpiVerticalReal As Integer) As String

        If Not confirmacionMedicionEnPapelComun Then
            Return "Debe confirmar que imprimió y midió la hoja de prueba en papel común de descarte."
        End If

        Dim errorConfiguracion As String = ValidarConfiguracion()
        If errorConfiguracion <> "" Then Return errorConfiguracion

        If dpiHorizontalReal < 72 OrElse dpiHorizontalReal > 1200 OrElse
           dpiVerticalReal < 72 OrElse dpiVerticalReal > 1200 Then
            Return "La resolución real debe estar entre 72 y 1200 DPI en ambos ejes."
        End If

        Dim dpiAnteriorX As Integer = DpiHorizontal
        Dim dpiAnteriorY As Integer = DpiVertical
        Dim estadoAnterior As Boolean = Calibrado
        Dim fechaAnterior As DateTime = FechaCalibracion

        DpiHorizontal = dpiHorizontalReal
        DpiVertical = dpiVerticalReal
        Calibrado = True
        FechaCalibracion = DateTime.Now

        Dim errorFinal As String = Validar()
        If errorFinal <> "" Then
            DpiHorizontal = dpiAnteriorX
            DpiVertical = dpiAnteriorY
            Calibrado = estadoAnterior
            FechaCalibracion = fechaAnterior
            Return errorFinal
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


''' <summary>
''' Verifica que el perfil calibrado corresponda exactamente con la impresora,
''' el papel y el área imprimible que informa el controlador de Windows.
''' No imprime ni modifica el perfil.
''' </summary>
Public NotInheritable Class ValidadorImpresionProtocolo

    Private Sub New()
    End Sub

    Public Shared Function Validar(
        perfil As PerfilPapelProtocolo,
        configuracion As PrinterSettings,
        pagina As PageSettings) As List(Of String)

        Dim errores As New List(Of String)()

        If perfil Is Nothing Then
            errores.Add("No existe un perfil de papel protocolo.")
            Return errores
        End If

        Dim errorPerfil As String = perfil.Validar()
        If Not String.IsNullOrWhiteSpace(errorPerfil) Then errores.Add(errorPerfil)

        If configuracion Is Nothing Then
            errores.Add("No se recibió la configuración de la impresora.")
            Return errores
        End If

        If Not configuracion.IsValid Then
            errores.Add("Windows informa que la impresora seleccionada no está disponible.")
            Return errores
        End If

        If Not String.Equals(configuracion.PrinterName, perfil.NombreImpresora,
                             StringComparison.OrdinalIgnoreCase) Then
            errores.Add("El perfil calibrado pertenece a otra impresora.")
        End If

        If pagina Is Nothing Then
            errores.Add("No se recibió la configuración de página.")
            Return errores
        End If

        If pagina.PrinterSettings Is Nothing OrElse
           Not String.Equals(pagina.PrinterSettings.PrinterName, configuracion.PrinterName,
                             StringComparison.OrdinalIgnoreCase) Then
            errores.Add("La configuración de página no corresponde a la impresora seleccionada.")
            Return errores
        End If

        If pagina.Landscape Then
            errores.Add("El perfil de papel protocolo está definido en orientación vertical; desactive la orientación horizontal.")
        End If

        Dim papel As PaperSize = pagina.PaperSize
        If papel Is Nothing Then
            errores.Add("El controlador no informó un tamaño de papel seleccionado.")
            Return errores
        End If

        If Not String.Equals(papel.PaperName, perfil.NombrePapel, StringComparison.OrdinalIgnoreCase) Then
            errores.Add("El papel seleccionado en Windows no coincide con el nombre guardado en el perfil.")
        End If

        ' PageSettings puede contener un PaperSize asignado manualmente. Exigir
        ' que el controlador lo publique en PrinterSettings.PaperSizes evita
        ' aceptar un tamaño que Windows termine sustituyendo al imprimir.
        Dim papelPublicadoPorControlador As Boolean = False
        Try
            For Each papelDisponible As PaperSize In configuracion.PaperSizes
                If String.Equals(papelDisponible.PaperName, papel.PaperName,
                                 StringComparison.OrdinalIgnoreCase) AndAlso
                   papelDisponible.Width = papel.Width AndAlso
                   papelDisponible.Height = papel.Height Then
                    papelPublicadoPorControlador = True
                    Exit For
                End If
            Next
        Catch ex As Exception
            errores.Add("No se pudo verificar que el tamaño de papel esté disponible en el controlador.")
        End Try

        If Not papelPublicadoPorControlador Then
            errores.Add("El tamaño de papel seleccionado no aparece entre los formatos que admite el controlador. Configure primero el tamaño en las propiedades de Windows.")
        End If

        Dim anchoRealMm As Double = CDbl(papel.Width) * 25.4R / 100.0R
        Dim altoRealMm As Double = CDbl(papel.Height) * 25.4R / 100.0R
        If Math.Abs(anchoRealMm - CDbl(perfil.AnchoPapelMm)) > 0.5R OrElse
           Math.Abs(altoRealMm - CDbl(perfil.AltoPapelMm)) > 0.5R Then
            errores.Add("Las dimensiones que informa el controlador no coinciden con las medidas físicas guardadas (tolerancia máxima 0.5 mm).")
        End If

        Try
            Dim resolucion As PrinterResolution = pagina.PrinterResolution
            If resolucion Is Nothing OrElse resolucion.X < 72 OrElse resolucion.Y < 72 Then
                errores.Add("El controlador no informa una resolución de impresión verificable.")
            ElseIf resolucion.X <> perfil.DpiHorizontal OrElse resolucion.Y <> perfil.DpiVertical Then
                errores.Add("La resolución actual de la impresora cambió respecto de la resolución usada para calibrar el perfil.")
            End If
        Catch ex As Exception
            errores.Add("No se pudo consultar la resolución actual de la impresora.")
        End Try

        Try
            Dim area As RectangleF = pagina.PrintableArea
            Dim escalaMm As Double = 25.4R / 100.0R
            Dim errorArea As String = ValidarAreaImprimible(
                perfil,
                CDec(CDbl(area.Left) * escalaMm),
                CDec(CDbl(area.Top) * escalaMm),
                CDec(CDbl(area.Right) * escalaMm),
                CDec(CDbl(area.Bottom) * escalaMm))
            If errorArea <> "" Then errores.Add(errorArea)
        Catch ex As Exception
            errores.Add("No se pudo determinar el área imprimible real del controlador.")
        End Try

        Return errores
    End Function

    ''' <summary>
    ''' Comprueba el área efectiva del texto contra los límites físicos que
    ''' comunica el controlador, en milímetros. Es independiente del hardware.
    ''' </summary>
    Public Shared Function ValidarAreaImprimible(
        perfil As PerfilPapelProtocolo,
        izquierdaImprimibleMm As Decimal,
        superiorImprimibleMm As Decimal,
        derechaImprimibleMm As Decimal,
        inferiorImprimibleMm As Decimal) As String

        If perfil Is Nothing Then Return "No existe un perfil de papel protocolo."
        If perfil.ValidarConfiguracion() <> "" Then Return "El perfil de papel protocolo no tiene una geometría válida."
        If derechaImprimibleMm <= izquierdaImprimibleMm OrElse
           inferiorImprimibleMm <= superiorImprimibleMm Then
            Return "El controlador informó un área imprimible vacía o inválida."
        End If

        Dim izquierdaTexto As Decimal = perfil.MargenIzquierdoMm + perfil.DesplazamientoXmm
        Dim superiorTexto As Decimal = perfil.MargenSuperiorMm + perfil.DesplazamientoYmm
        Dim derechaTexto As Decimal = perfil.AnchoPapelMm - perfil.MargenDerechoMm + perfil.DesplazamientoXmm
        Dim inferiorTexto As Decimal = perfil.AltoPapelMm - perfil.MargenInferiorMm + perfil.DesplazamientoYmm

        If izquierdaTexto < izquierdaImprimibleMm OrElse
           superiorTexto < superiorImprimibleMm OrElse
           derechaTexto > derechaImprimibleMm OrElse
           inferiorTexto > inferiorImprimibleMm Then
            Return "El área de texto configurada invade una zona que el controlador de la impresora no puede imprimir."
        End If

        Return ""
    End Function

End Class
