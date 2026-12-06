Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Imports System.Text.RegularExpressions

''' <summary>
''' Vista de referencia del papel protocolo. No contiene código de impresión:
''' las líneas dibujadas aquí son exclusivamente una guía visual.
''' </summary>
Public Class FrmVistaPreviaProtocolo

    Private ReadOnly _contenido As String
    Private ReadOnly _numeroEscritura As Integer
    Private ReadOnly _version As Integer

    Public Sub New(contenido As String, numeroEscritura As Integer, version As Integer)
        InitializeComponent()
        _contenido = If(contenido, String.Empty)
        _numeroEscritura = numeroEscritura
        _version = version
        Text = "Vista previa de protocolo - Escritura " & numeroEscritura.ToString()
        AddHandler pnlHoja.Paint, AddressOf pnlHoja_Paint
    End Sub

    Private Sub pnlHoja_Paint(sender As Object, e As PaintEventArgs)
        Dim superficie As Graphics = e.Graphics
        superficie.Clear(Color.FromArgb(238, 240, 243))
        superficie.SmoothingMode = SmoothingMode.AntiAlias
        superficie.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit

        Const proporcionAnchoAlto As Single = 638.0F / 800.0F
        Dim anchoDisponible As Single = Math.Max(100.0F, pnlHoja.ClientSize.Width - 50.0F)
        Dim altoDisponible As Single = Math.Max(100.0F, pnlHoja.ClientSize.Height - 50.0F)
        Dim anchoHoja As Single = Math.Min(anchoDisponible, altoDisponible * proporcionAnchoAlto)
        Dim altoHoja As Single = anchoHoja / proporcionAnchoAlto
        Dim escala As Single = anchoHoja / 638.0F
        Dim xHoja As Single = (pnlHoja.ClientSize.Width - anchoHoja) / 2.0F
        Dim yHoja As Single = (pnlHoja.ClientSize.Height - altoHoja) / 2.0F
        Dim hoja As New RectangleF(xHoja, yHoja, anchoHoja, altoHoja)

        Using sombra As New SolidBrush(Color.FromArgb(35, 0, 0, 0))
            superficie.FillRectangle(sombra, hoja.X + 5.0F * escala, hoja.Y + 6.0F * escala, hoja.Width, hoja.Height)
        End Using
        superficie.FillRectangle(Brushes.White, hoja)
        superficie.DrawRectangle(Pens.Gray, hoja.X, hoja.Y, hoja.Width, hoja.Height)

        Dim estadoAnterior As System.Drawing.Drawing2D.GraphicsState = superficie.Save()
        superficie.TranslateTransform(hoja.X, hoja.Y)
        superficie.ScaleTransform(escala, escala)

        Using fuenteTitulo As New Font("Segoe UI", 10.0F, FontStyle.Bold, GraphicsUnit.Pixel)
            Using formato As New StringFormat()
                formato.Alignment = StringAlignment.Center
                superficie.DrawString("PAPEL PARA PROTOCOLO", fuenteTitulo, Brushes.RoyalBlue,
                                      New RectangleF(100.0F, 18.0F, 438.0F, 24.0F), formato)
            End Using
        End Using

        Using fuenteDatos As New Font("Segoe UI", 8.0F, FontStyle.Regular, GraphicsUnit.Pixel)
            superficie.DrawString("Escritura N.º " & _numeroEscritura.ToString() &
                                  "    |    Versión " & If(_version > 0, _version.ToString(), "borrador"),
                                  fuenteDatos, Brushes.DimGray, 92.0F, 120.0F)
        End Using

        Const xInicio As Single = 90.0F
        Const xFin As Single = 600.0F
        Const yInicio As Single = 153.0F
        Const yFin As Single = 731.0F
        Dim separacion As Single = (yFin - yInicio) / 23.0F

        Using lapizGuia As New Pen(Color.FromArgb(125, 65, 95, 190), 0.8F)
            Using fuenteNumero As New Font("Segoe UI", 8.0F, FontStyle.Regular, GraphicsUnit.Pixel)
                For indice As Integer = 0 To 23
                    Dim y As Single = yInicio + indice * separacion
                    superficie.DrawLine(lapizGuia, xInicio, y, xFin, y)
                    superficie.DrawString((indice + 1).ToString(), fuenteNumero,
                                          Brushes.RoyalBlue, 78.0F, y - 6.0F)
                Next
            End Using
        End Using

        Dim lineas As List(Of String) = AjustarTexto(_contenido, 488.0F)
        Using fuenteContenido As New Font("Times New Roman", 13.0F, FontStyle.Regular, GraphicsUnit.Pixel)
            Dim cantidad As Integer = Math.Min(24, lineas.Count)
            For indice As Integer = 0 To cantidad - 1
                Dim y As Single = yInicio + indice * separacion - fuenteContenido.GetHeight(superficie) + 2.0F
                superficie.DrawString(lineas(indice), fuenteContenido, Brushes.Black,
                                      New PointF(96.0F, y))
            Next
        End Using

        If lineas.Count > 24 Then
            Using fuenteAviso As New Font("Segoe UI", 9.0F, FontStyle.Bold, GraphicsUnit.Pixel)
                superficie.DrawString("El contenido continúa en folios posteriores.",
                                      fuenteAviso, Brushes.DarkRed, 95.0F, 746.0F)
            End Using
        ElseIf lineas.Count = 0 Then
            Using fuenteVacia As New Font("Segoe UI", 10.0F, FontStyle.Italic, GraphicsUnit.Pixel)
                superficie.DrawString("No hay contenido redactado para previsualizar.",
                                      fuenteVacia, Brushes.Gray, 96.0F, yInicio - 15.0F)
            End Using
        End If

        superficie.Restore(estadoAnterior)
    End Sub

    Private Shared Function AjustarTexto(contenido As String,
                                         anchoMaximo As Single) As List(Of String)
        Dim resultado As New List(Of String)()
        If String.IsNullOrWhiteSpace(contenido) Then Return resultado

        Using fuenteMedida As New Font("Times New Roman", 13.0F, FontStyle.Regular, GraphicsUnit.Pixel)
            Dim textoNormalizado As String = Regex.Replace(contenido, "\r\n?", "\n")
            Dim parrafos As String() = textoNormalizado.Split(New Char() {Convert.ToChar(10)}, StringSplitOptions.None)
            For Each parrafo As String In parrafos
                If String.IsNullOrWhiteSpace(parrafo) Then
                    resultado.Add(String.Empty)
                    Continue For
                End If

                Dim actual As String = String.Empty
                Dim palabras As String() = parrafo.Split(New Char() {" "c, Convert.ToChar(9)}, StringSplitOptions.RemoveEmptyEntries)
                For Each palabra As String In palabras
                    Dim candidato As String = If(actual.Length = 0, palabra, actual & " " & palabra)
                    If actual.Length > 0 AndAlso
                       TextRenderer.MeasureText(candidato, fuenteMedida,
                           New Size(CInt(anchoMaximo), 1000),
                           TextFormatFlags.NoPadding Or TextFormatFlags.SingleLine).Width > anchoMaximo Then
                        resultado.Add(actual)
                        actual = palabra
                    Else
                        actual = candidato
                    End If
                Next
                If actual.Length > 0 Then resultado.Add(actual)
            Next
        End Using

        Return resultado
    End Function

End Class

''' <summary>Panel de vista previa con doble búfer para evitar parpadeos al redimensionar.</summary>
Public Class PanelVistaProtocolo
    Inherits Panel

    Public Sub New()
        SetStyle(ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint Or
                 ControlStyles.OptimizedDoubleBuffer Or ControlStyles.ResizeRedraw, True)
        UpdateStyles()
    End Sub
End Class
