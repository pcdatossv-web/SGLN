' Pruebas puras del validador de identidad; no requieren conexión MySQL.
Imports System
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

        Dim perfilInterlineadoInvalido As PerfilPapelProtocolo = CrearPerfilProtocoloValido()
        perfilInterlineadoInvalido.InterlineadoMm = 1.9D
        Verificar(perfilInterlineadoInvalido.ValidarConfiguracion() <> "",
                  "El perfil rechaza interlineados fuera del rango permitido")

        Verificar(ValidadorImpresionProtocolo.Validar(Nothing, Nothing, Nothing).Count > 0,
                  "El validador de impresión bloquea una configuración inexistente")

        Console.WriteLine("Todas las pruebas puras de validación finalizaron correctamente.")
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
