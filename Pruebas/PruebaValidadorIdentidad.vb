' Pruebas puras del validador de identidad; no requieren conexión MySQL.
Imports System
Imports System.IO
Imports System.IO.Compression
Imports System.Reflection
Imports SGLN

Module PruebaValidadorIdentidad

    Sub Main()
        Verificar(ValidadorIdentidad.EsDigitoDuiValido("03096201-2"),
                  "DUI conocido con guion")
        Verificar(Not ValidadorIdentidad.EsDigitoDuiValido("03096201-3"),
                  "DUI con dígito verificador incorrecto")
        Verificar(ValidadorIdentidad.EsDigitoDuiValido("030962012"),
                  "DUI conocido sin guion")
        Verificar(Not ValidadorIdentidad.EsDigitoDuiValido("0-30962012"),
                  "DUI con guion en posición incorrecta")
        Verificar(ValidadorIdentidad.EsFormatoNitValido("06140108081001"),
                  "NIT compacto de 14 dígitos")
        Verificar(ValidadorIdentidad.EsFormatoNitValido("0614-010808-100-1"),
                  "NIT con separadores correctos")
        Verificar(Not ValidadorIdentidad.EsFormatoNitValido("06140-10808-100-1"),
                  "NIT con separadores incorrectos")
        Verificar(Not ValidadorIdentidad.EsFormatoNitValido("ABCD06140108081001"),
                  "NIT con letras")
        Verificar(ValidadorIdentidad.FormatearNit("06140108081001") = "0614-010808-100-1",
                  "Normalización de NIT")
        Verificar(ValidadorIdentidad.FormatearDui("030962012") = "03096201-2",
                  "Normalización de DUI")
        Verificar(ValidadorIdentidad.EsFormatoDuiValido("0309 6201-2"),
                  "DUI con espacios de presentación")
        Verificar(Not ValidadorIdentidad.EsFormatoDuiValido("03096201--2"),
                  "DUI con separador duplicado")
        Verificar(Not ValidadorIdentidad.EsFormatoDuiValido("٠٣٠٩٦٢٠١٢"),
                  "DUI con dígitos Unicode no ASCII")
        Verificar(Not ValidadorIdentidad.EsFormatoNitValido("٠٦١٤٠١٠٨٠٨١٠٠١"),
                  "NIT con dígitos Unicode no ASCII")
        Verificar(ValidadorIdentidad.FormatearNit("0614-010808-100-1") = "0614-010808-100-1",
                  "Normalización idempotente de NIT")

        ' El perfil del papel protocolo debe validar sus medidas sin depender
        ' de impresoras instaladas ni de disponer de papel físico.
        Dim perfilBase As PerfilPapelProtocolo = CrearPerfilProtocoloValido()
        Verificar(perfilBase.ValidarConfiguracion() = "",
                  "El perfil de protocolo acepta dimensiones y márgenes coherentes")

        Dim perfilSinCalibrar As PerfilPapelProtocolo = CrearPerfilProtocoloValido()
        perfilSinCalibrar.Calibrado = False
        Verificar(perfilSinCalibrar.Validar() <> "",
                  "Un perfil sin prueba física nunca se considera listo para imprimir")

        Dim perfilCalibrado As PerfilPapelProtocolo = CrearPerfilProtocoloValido()
        Verificar(perfilCalibrado.Validar() = "",
                  "Un perfil con resolución y fecha válidas supera la validación lógica")

        Dim perfilPendienteConfirmacion As PerfilPapelProtocolo = CrearPerfilProtocoloValido()
        perfilPendienteConfirmacion.Calibrado = False
        perfilPendienteConfirmacion.FechaCalibracion = DateTime.MinValue
        Verificar(perfilPendienteConfirmacion.ConfirmarCalibracionFisica(False, 300, 300) <> "" AndAlso
                  Not perfilPendienteConfirmacion.Calibrado,
                  "La calibración no se activa sin confirmación explícita de medición en papel común")

        Verificar(perfilPendienteConfirmacion.ConfirmarCalibracionFisica(True, 0, 300) <> "" AndAlso
                  Not perfilPendienteConfirmacion.Calibrado,
                  "La calibración rechaza una resolución real inválida sin alterar el estado")

        Verificar(perfilPendienteConfirmacion.ConfirmarCalibracionFisica(True, 300, 300) = "" AndAlso
                  perfilPendienteConfirmacion.Validar() = "",
                  "La confirmación física válida registra DPI y fecha y habilita el perfil lógico")

        Dim perfilSinResolucion As PerfilPapelProtocolo = CrearPerfilProtocoloValido()
        perfilSinResolucion.DpiHorizontal = 0
        Verificar(perfilSinResolucion.Validar() <> "",
                  "El perfil rechaza una resolución no registrada")

        Dim perfilAnchoInvalido As PerfilPapelProtocolo = CrearPerfilProtocoloValido()
        perfilAnchoInvalido.AnchoPapelMm = 100D
        Verificar(perfilAnchoInvalido.ValidarConfiguracion() <> "",
                  "El perfil rechaza dimensiones fuera del rango permitido")

        Dim perfilMargenesInvalidos As PerfilPapelProtocolo = CrearPerfilProtocoloValido()
        perfilMargenesInvalidos.MargenIzquierdoMm = 110D
        perfilMargenesInvalidos.MargenDerechoMm = 110D
        Verificar(perfilMargenesInvalidos.ValidarConfiguracion() <> "",
                  "El perfil rechaza márgenes que consumen el ancho del papel")

        Dim perfilDesplazamientoInvalido As PerfilPapelProtocolo = CrearPerfilProtocoloValido()
        perfilDesplazamientoInvalido.DesplazamientoXmm = 30.1D
        Verificar(perfilDesplazamientoInvalido.ValidarConfiguracion() <> "",
                  "El perfil rechaza desplazamientos excesivos")

        Dim perfilFueraHojaX As PerfilPapelProtocolo = CrearPerfilProtocoloValido()
        perfilFueraHojaX.MargenDerechoMm = 5D
        perfilFueraHojaX.DesplazamientoXmm = 6D
        Verificar(perfilFueraHojaX.ValidarConfiguracion() <> "",
                  "El perfil rechaza desplazamiento horizontal que rebasa el borde del papel")

        Dim perfilFueraHojaY As PerfilPapelProtocolo = CrearPerfilProtocoloValido()
        perfilFueraHojaY.MargenInferiorMm = 5D
        perfilFueraHojaY.DesplazamientoYmm = 6D
        Verificar(perfilFueraHojaY.ValidarConfiguracion() <> "",
                  "El perfil rechaza desplazamiento vertical que rebasa el borde del papel")

        Dim perfilInterlineadoInvalido As PerfilPapelProtocolo = CrearPerfilProtocoloValido()
        perfilInterlineadoInvalido.InterlineadoMm = 1.9D
        Verificar(perfilInterlineadoInvalido.ValidarConfiguracion() <> "",
                  "El perfil rechaza interlineados fuera del rango permitido")

        Verificar(ValidadorImpresionProtocolo.Validar(Nothing, Nothing, Nothing).Count > 0,
                  "El validador de impresión bloquea una configuración inexistente")

        Dim areaCompleta As String = ValidadorImpresionProtocolo.ValidarAreaImprimible(
            perfilBase, 0D, 0D, 216D, 330D)
        Verificar(areaCompleta = "",
                  "El área de texto se acepta dentro del área imprimible del controlador")

        Dim areaIzquierdaInsuficiente As String = ValidadorImpresionProtocolo.ValidarAreaImprimible(
            perfilBase, 16D, 0D, 216D, 330D)
        Verificar(areaIzquierdaInsuficiente <> "",
                  "Se rechaza un área imprimible que recorta el margen izquierdo del texto")

        Dim areaSuperiorInsuficiente As String = ValidadorImpresionProtocolo.ValidarAreaImprimible(
            perfilBase, 0D, 16D, 216D, 330D)
        Verificar(areaSuperiorInsuficiente <> "",
                  "Se rechaza un área imprimible que recorta el margen superior del texto")

        Dim areaDerechaInsuficiente As String = ValidadorImpresionProtocolo.ValidarAreaImprimible(
            perfilBase, 0D, 0D, 200D, 330D)
        Verificar(areaDerechaInsuficiente <> "",
                  "Se rechaza un área imprimible que recorta el margen derecho del texto")

        Dim areaInferiorInsuficiente As String = ValidadorImpresionProtocolo.ValidarAreaImprimible(
            perfilBase, 0D, 0D, 216D, 300D)
        Verificar(areaInferiorInsuficiente <> "",
                  "Se rechaza un área imprimible que recorta el margen inferior del texto")

        Verificar(ValidadorImpresionProtocolo.ValidarAreaImprimible(
                      perfilBase, 20D, 20D, 10D, 10D) <> "",
                  "Se rechaza un área imprimible inválida")

        ' La inspección del paquete DOCX se prueba sin base de datos ni Office instalado.
        Dim docxValido As String = CrearDocxTemporal("")
        Dim docxConRutaPeligrosa As String = CrearDocxTemporal("../archivo_fuera.txt")
        Dim docxConMacro As String = CrearDocxTemporal("word/vbaProject.bin")
        Dim docxConSeparadorDuplicado As String = CrearDocxTemporal("word//archivo.xml")
        Dim docxConUnidadAbsoluta As String = CrearDocxTemporal("C:/archivo.xml")
        Dim docxConXmlMalformado As String = CrearDocxTemporal("", "<document>")
        Dim docxConDtd As String = CrearDocxTemporal("",
            "<!DOCTYPE document [<!ENTITY contenido 'no permitido'>]><document>&contenido;</document>")
        Try
            Dim metodoDocx As MethodInfo = GetType(ServicioDocumentos).GetMethod(
                "ValidarPaqueteDocx", BindingFlags.NonPublic Or BindingFlags.Static)
            Verificar(metodoDocx IsNot Nothing,
                      "El validador estructural DOCX está disponible para pruebas")
            If metodoDocx IsNot Nothing Then
                Verificar(CBool(metodoDocx.Invoke(Nothing, New Object() {docxValido})),
                          "Se acepta un paquete DOCX mínimo y estructuralmente válido")
                Verificar(Not CBool(metodoDocx.Invoke(Nothing, New Object() {docxConRutaPeligrosa})),
                          "Se rechaza un paquete DOCX con rutas relativas peligrosas")
                Verificar(Not CBool(metodoDocx.Invoke(Nothing, New Object() {docxConMacro})),
                          "Se rechaza un paquete DOCX que contiene macros")
                Verificar(Not CBool(metodoDocx.Invoke(Nothing, New Object() {docxConSeparadorDuplicado})),
                          "Se rechazan rutas DOCX con segmentos vacíos ambiguos")
                Verificar(Not CBool(metodoDocx.Invoke(Nothing, New Object() {docxConUnidadAbsoluta})),
                          "Se rechazan nombres DOCX con prefijo de unidad de Windows")
                Verificar(Not CBool(metodoDocx.Invoke(Nothing, New Object() {docxConXmlMalformado})),
                          "Se rechazan partes XML obligatorias mal formadas")
                Verificar(Not CBool(metodoDocx.Invoke(Nothing, New Object() {docxConDtd})),
                          "Se rechazan DTD y declaraciones de entidades XML")
            End If
        Finally
            For Each rutaTemporal As String In New String() {
                docxValido, docxConRutaPeligrosa, docxConMacro,
                docxConSeparadorDuplicado, docxConUnidadAbsoluta, docxConXmlMalformado,
                docxConDtd}
                If File.Exists(rutaTemporal) Then File.Delete(rutaTemporal)
            Next
        End Try

        Console.WriteLine("Todas las pruebas puras de validación finalizaron correctamente.")
    End Sub


    Private Function CrearDocxTemporal(entradaAdicional As String,
                                       Optional documentoXml As String = "<document/>") As String
        Dim ruta As String = Path.Combine(Path.GetTempPath(), "SGLN_DOCX_" &
            Guid.NewGuid().ToString("N") & ".docx")
        Using flujo As New FileStream(ruta, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None)
            Using archivoZip As New ZipArchive(flujo, ZipArchiveMode.Create, True)
                AgregarEntradaZip(archivoZip, "[Content_Types].xml", "<Types/>")
                AgregarEntradaZip(archivoZip, "word/document.xml", documentoXml)
                If Not String.IsNullOrWhiteSpace(entradaAdicional) Then
                    AgregarEntradaZip(archivoZip, entradaAdicional, "test")
                End If
            End Using
        End Using
        Return ruta
    End Function

    Private Sub AgregarEntradaZip(archivoZip As ZipArchive, nombre As String, contenido As String)
        Dim entrada As ZipArchiveEntry = archivoZip.CreateEntry(nombre)
        Using escritor As New StreamWriter(entrada.Open())
            escritor.Write(contenido)
        End Using
    End Sub


    Private Function CrearPerfilProtocoloValido() As PerfilPapelProtocolo
        Return New PerfilPapelProtocolo With {
            .NombreImpresora = "Impresora de pruebas",
            .NombrePapel = "Protocolo personalizado",
            .AnchoPapelMm = 216D,
            .AltoPapelMm = 330D,
            .MargenIzquierdoMm = 15D,
            .MargenSuperiorMm = 15D,
            .MargenDerechoMm = 15D,
            .MargenInferiorMm = 15D,
            .DesplazamientoXmm = 0D,
            .DesplazamientoYmm = 0D,
            .InterlineadoMm = 8D,
            .DpiHorizontal = 300,
            .DpiVertical = 300,
            .Calibrado = True,
            .FechaCalibracion = DateTime.Now
        }
    End Function

    Private Sub Verificar(condicion As Boolean, nombre As String)
        If Not condicion Then
            Throw New InvalidOperationException("FALLA: " & nombre)
        End If
        Console.WriteLine("OK: " & nombre)
    End Sub

End Module
