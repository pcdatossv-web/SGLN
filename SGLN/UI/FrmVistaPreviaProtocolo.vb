Imports System
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Imaging
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

''' <summary>
''' Vista previa tipográfica del contenido RTF sobre una hoja esquemática.
''' Las líneas son exclusivamente una guía de pantalla y nunca se imprimen.
''' </summary>
Public Class FrmVistaPreviaProtocolo

    Private Const EM_FORMATRANGE As Integer = &H439

    <StructLayout(LayoutKind.Sequential)>
    Private Structure RECT
        Public Left As Integer
        Public Top As Integer
        Public Right As Integer
        Public Bottom As Integer
    End Structure

    <StructLayout(LayoutKind.Sequential)>
    Private Structure CHARRANGE
        Public cpMin As Integer
        Public cpMax As Integer
    End Structure

    <StructLayout(LayoutKind.Sequential)>
    Private Structure FORMATRANGE
        Public hdc As IntPtr
        Public hdcTarget As IntPtr
        Public rc As RECT
        Public rcPage As RECT
        Public chrg As CHARRANGE
    End Structure

    <DllImport("user32.dll", CharSet:=CharSet.Auto)>
    Private Shared Function SendMessage(hWnd As IntPtr, msg As Integer,
                                         wParam As IntPtr, lParam As IntPtr) As IntPtr
    End Function

    Private ReadOnly _numeroEscritura As Integer
    Private ReadOnly _version As Integer

    Public Sub New(contenidoRtf As String, numeroEscritura As Integer, version As Integer)
        InitializeComponent()
        _numeroEscritura = numeroEscritura
        _version = version
        Text = "Vista previa de protocolo - Escritura " & numeroEscritura.ToString()

        Try
            If String.IsNullOrWhiteSpace(contenidoRtf) Then
                rtbRenderizador.Clear()
            Else
                rtbRenderizador.Rtf = contenidoRtf
            End If
        Catch ex As ArgumentException
            rtbRenderizador.Text = contenidoRtf
            lblNota.Text = "El contenido almacenado no contiene RTF válido; se muestra como texto plano. " &
                           "La vista sigue siendo referencial y no habilita impresión."
        End Try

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
            superficie.FillRectangle(sombra, hoja.X + 5.0F * escala,
                                      hoja.Y + 6.0F * escala, hoja.Width, hoja.Height)
        End Using
        superficie.FillRectangle(Brushes.White, hoja)
        superficie.DrawRectangle(Pens.Gray, hoja.X, hoja.Y, hoja.Width, hoja.Height)

        Dim estadoAnterior As GraphicsState = superficie.Save()
        Try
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

            Dim siguienteCaracter As Integer = DibujarContenidoRtf(superficie)
            If siguienteCaracter < rtbRenderizador.TextLength Then
                Using fuenteAviso As New Font("Segoe UI", 9.0F, FontStyle.Bold, GraphicsUnit.Pixel)
                    superficie.DrawString("El contenido continúa en folios posteriores.",
                                          fuenteAviso, Brushes.DarkRed, 95.0F, 746.0F)
                End Using
            ElseIf rtbRenderizador.TextLength = 0 Then
                Using fuenteVacia As New Font("Segoe UI", 10.0F, FontStyle.Italic, GraphicsUnit.Pixel)
                    superficie.DrawString("No hay contenido redactado para previsualizar.",
                                          fuenteVacia, Brushes.Gray, 96.0F, yInicio - 15.0F)
                End Using
            End If
        Finally
            superficie.Restore(estadoAnterior)
        End Try
    End Sub

    ''' <summary>
    ''' Usa el motor nativo de RichTextBox para respetar formato, fuentes y párrafos RTF.
    ''' El bitmap temporal contiene solo texto; no incluye las líneas del papel.
    ''' </summary>
    Private Function DibujarContenidoRtf(superficie As Graphics) As Integer
        Using pagina As New Bitmap(638, 800, PixelFormat.Format32bppRgb)
            pagina.SetResolution(96.0F, 96.0F)
            Using lienzo As Graphics = Graphics.FromImage(pagina)
                lienzo.Clear(Color.White)
                Dim hdc As IntPtr = lienzo.GetHdc()
                Dim siguiente As Integer = 0
                Dim memoria As IntPtr = IntPtr.Zero
                Try
                    Dim formato As New FORMATRANGE()
                    formato.hdc = hdc
                    formato.hdcTarget = hdc
                    formato.rc = New RECT With {
                        .Left = PixelesATwips(96),
                        .Top = PixelesATwips(137),
                        .Right = PixelesATwips(596),
                        .Bottom = PixelesATwips(731)
                    }
                    formato.rcPage = New RECT With {
                        .Left = 0,
                        .Top = 0,
                        .Right = PixelesATwips(638),
                        .Bottom = PixelesATwips(800)
                    }
                    formato.chrg = New CHARRANGE With {.cpMin = 0, .cpMax = -1}

                    memoria = Marshal.AllocHGlobal(Marshal.SizeOf(GetType(FORMATRANGE)))
                    Marshal.StructureToPtr(formato, memoria, False)
                    siguiente = CInt(SendMessage(rtbRenderizador.Handle, EM_FORMATRANGE,
                                                 New IntPtr(1), memoria).ToInt64())
                Finally
                    If memoria <> IntPtr.Zero Then Marshal.FreeHGlobal(memoria)
                    lienzo.ReleaseHdc(hdc)
                    SendMessage(rtbRenderizador.Handle, EM_FORMATRANGE, IntPtr.Zero, IntPtr.Zero)
                End Try
            End Using
            pagina.MakeTransparent(Color.White)
            superficie.DrawImage(pagina, 0.0F, 0.0F)
            Return siguiente
        End Using
    End Function

    Private Shared Function PixelesATwips(valor As Integer) As Integer
        Return CInt(Math.Round(CDbl(valor) * 15.0R))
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
