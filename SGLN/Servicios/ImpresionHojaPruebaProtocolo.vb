Imports System
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Printing
Imports System.Windows.Forms

''' <summary>
''' Imprime una hoja de medición en papel común de descarte.
''' Nunca utiliza ni habilita la impresión de escrituras notariales.
''' </summary>
Public NotInheritable Class ImpresionHojaPruebaProtocolo

    Private Const CENTESIMAS_POR_MM As Single = 100.0F / 25.4F

    Private Sub New()
    End Sub

    Public Shared Function Imprimir(
        propietario As IWin32Window,
        nombreImpresora As String,
        nombrePapel As String,
        anchoMm As Decimal,
        altoMm As Decimal) As Boolean

        If String.IsNullOrWhiteSpace(nombreImpresora) Then
            Throw New InvalidOperationException("Seleccione una impresora.")
        End If
        If String.IsNullOrWhiteSpace(nombrePapel) Then
            Throw New InvalidOperationException("Indique el nombre exacto del papel configurado en Windows.")
        End If
        If anchoMm <= 100D OrElse anchoMm > 500D OrElse altoMm <= 100D OrElse altoMm > 600D Then
            Throw New InvalidOperationException("Indique las dimensiones físicas del papel antes de imprimir la hoja de prueba.")
        End If

        Dim confirmacion As DialogResult = MessageBox.Show(
            propietario,
            "Esta función imprimirá una hoja de medición de una sola página." & Environment.NewLine & Environment.NewLine &
            "Confirme que ha colocado PAPEL COMÚN DE DESCARTE, de las mismas dimensiones configuradas. " &
            "No coloque papel protocolo oficial." & Environment.NewLine & Environment.NewLine &
            "¿Confirma que desea enviar la hoja de prueba a la impresora seleccionada?",
            "Confirmación de impresión de calibración",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2)

        If confirmacion <> DialogResult.Yes Then Return False

        Dim configuracion As New PrinterSettings()
        configuracion.PrinterName = nombreImpresora
            If Not configuracion.IsValid Then
                Throw New InvalidOperationException("La impresora seleccionada no está disponible en Windows.")
            End If

            Dim papelSeleccionado As PaperSize = BuscarPapel(
                configuracion, nombrePapel, anchoMm, altoMm)

            If papelSeleccionado Is Nothing Then
                Throw New InvalidOperationException(
                    "El controlador no ofrece el papel '" & nombrePapel & "' con las dimensiones indicadas. " &
                    "Configure el tamaño personalizado desde las propiedades de Windows; no se sustituirá por otro formato.")
            End If

            Using documento As New PrintDocument()
                documento.DocumentName = "Hoja de prueba - papel protocolo"
                documento.PrinterSettings = configuracion
                documento.DefaultPageSettings.PaperSize = papelSeleccionado
                documento.DefaultPageSettings.Landscape = False
                documento.DefaultPageSettings.Margins = New Margins(0, 0, 0, 0)
                documento.OriginAtMargins = False
                documento.PrintController = New StandardPrintController()
                AddHandler documento.PrintPage, AddressOf DibujarHoja

                Try
                    documento.Print()
                Finally
                    RemoveHandler documento.PrintPage, AddressOf DibujarHoja
                End Try
            End Using
        Return True
    End Function

    Private Shared Function BuscarPapel(
        configuracion As PrinterSettings,
        nombrePapel As String,
        anchoMm As Decimal,
        altoMm As Decimal) As PaperSize

        For Each disponible As PaperSize In configuracion.PaperSizes
            Dim anchoDisponible As Double = CDbl(disponible.Width) * 25.4R / 100.0R
            Dim altoDisponible As Double = CDbl(disponible.Height) * 25.4R / 100.0R

            If String.Equals(disponible.PaperName, nombrePapel.Trim(), StringComparison.OrdinalIgnoreCase) AndAlso
               Math.Abs(anchoDisponible - CDbl(anchoMm)) <= 0.5R AndAlso
               Math.Abs(altoDisponible - CDbl(altoMm)) <= 0.5R Then
                Return disponible
            End If
        Next

        Return Nothing
    End Function

    Private Shared Sub DibujarHoja(sender As Object, e As PrintPageEventArgs)
        If e Is Nothing OrElse e.Graphics Is Nothing Then
            Throw New InvalidOperationException("El controlador no proporcionó un área gráfica para imprimir.")
        End If

        Dim grafico As Graphics = e.Graphics
        Dim unidadAnterior As GraphicsUnit = grafico.PageUnit
        Dim suavizadoAnterior As SmoothingMode = grafico.SmoothingMode

        Try
            grafico.PageUnit = GraphicsUnit.Display
            grafico.SmoothingMode = SmoothingMode.None

            Dim area As RectangleF = grafico.VisibleClipBounds
            Dim ancho As Single = area.Width
            Dim alto As Single = area.Height
            Dim margen As Single = 8.0F * CENTESIMAS_POR_MM

            If ancho <= margen * 2.0F OrElse alto <= margen * 2.0F Then
                Throw New InvalidOperationException("El área imprimible informada por el controlador es demasiado pequeña.")
            End If

            Using pluma As New Pen(Color.Black, 0.35F)
                Using plumaFina As New Pen(Color.DimGray, 0.2F)
                    Using fuente As New Font("Arial", 8.0F, FontStyle.Regular, GraphicsUnit.Point)
                        Using fuenteTitulo As New Font("Arial", 10.0F, FontStyle.Bold, GraphicsUnit.Point)
                            Dim titulo As String = "HOJA DE PRUEBA DE ALINEACIÓN - NO ES DOCUMENTO NOTARIAL"
                            grafico.DrawString(titulo, fuenteTitulo, Brushes.Black, margen, margen)

                            Dim ejeY As Single = alto / 2.0F
                            Dim ejeX As Single = ancho / 2.0F
                            grafico.DrawLine(pluma, margen, ejeY, ancho - margen, ejeY)
                            grafico.DrawLine(pluma, ejeX, margen + 18.0F, ejeX, alto - margen)

                            DibujarMarcasHorizontales(grafico, plumaFina, fuente, margen, ancho - margen, ejeY)
                            DibujarMarcasVerticales(grafico, plumaFina, fuente, margen + 18.0F, alto - margen, ejeX)

                            Dim tamanoCruz As Single = 3.0F * CENTESIMAS_POR_MM
                            DibujarCruz(grafico, pluma, margen + 12.0F * CENTESIMAS_POR_MM, margen + 24.0F * CENTESIMAS_POR_MM, tamanoCruz)
                            DibujarCruz(grafico, pluma, ancho - margen - 12.0F * CENTESIMAS_POR_MM, margen + 24.0F * CENTESIMAS_POR_MM, tamanoCruz)
                            DibujarCruz(grafico, pluma, margen + 12.0F * CENTESIMAS_POR_MM, alto - margen - 12.0F * CENTESIMAS_POR_MM, tamanoCruz)
                            DibujarCruz(grafico, pluma, ancho - margen - 12.0F * CENTESIMAS_POR_MM, alto - margen - 12.0F * CENTESIMAS_POR_MM, tamanoCruz)

                            grafico.DrawString(
                                "Las divisiones numeradas representan intervalos de 10 mm. Mida con regla; no ajuste por estimación visual.",
                                fuente, Brushes.Black, margen, alto - margen + 1.0F)
                        End Using
                    End Using
                End Using
            End Using

            e.HasMorePages = False
        Finally
            grafico.PageUnit = unidadAnterior
            grafico.SmoothingMode = suavizadoAnterior
        End Try
    End Sub

    Private Shared Sub DibujarMarcasHorizontales(
        grafico As Graphics, pluma As Pen, fuente As Font,
        inicio As Single, fin As Single, eje As Single)

        Dim paso As Single = 5.0F * CENTESIMAS_POR_MM
        Dim posicion As Single = inicio
        Dim indice As Integer = 0

        While posicion <= fin
            Dim longitud As Single = If(indice Mod 2 = 0, 5.0F, 2.5F) * CENTESIMAS_POR_MM
            grafico.DrawLine(pluma, posicion, eje - longitud, posicion, eje + longitud)

            If indice Mod 2 = 0 AndAlso indice > 0 Then
                grafico.DrawString((indice * 5).ToString(), fuente, Brushes.Black, posicion - 5.0F, eje + longitud + 2.0F)
            End If

            posicion += paso
            indice += 1
        End While
    End Sub

    Private Shared Sub DibujarMarcasVerticales(
        grafico As Graphics, pluma As Pen, fuente As Font,
        inicio As Single, fin As Single, eje As Single)

        Dim paso As Single = 5.0F * CENTESIMAS_POR_MM
        Dim posicion As Single = inicio
        Dim indice As Integer = 0

        While posicion <= fin
            Dim longitud As Single = If(indice Mod 2 = 0, 5.0F, 2.5F) * CENTESIMAS_POR_MM
            grafico.DrawLine(pluma, eje - longitud, posicion, eje + longitud, posicion)

            If indice Mod 2 = 0 AndAlso indice > 0 Then
                grafico.DrawString((indice * 5).ToString(), fuente, Brushes.Black, eje + longitud + 2.0F, posicion - 4.0F)
            End If

            posicion += paso
            indice += 1
        End While
    End Sub

    Private Shared Sub DibujarCruz(grafico As Graphics, pluma As Pen, x As Single, y As Single, tamano As Single)
        grafico.DrawLine(pluma, x - tamano, y, x + tamano, y)
        grafico.DrawLine(pluma, x, y - tamano, x, y + tamano)
    End Sub

End Class
