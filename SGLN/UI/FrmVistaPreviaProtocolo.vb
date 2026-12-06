Imports System
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Drawing.Imaging
Imports System.Runtime.InteropServices
Imports System.Collections.Generic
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
    Private ReadOnly _iniciosPagina As New List(Of Integer)()
    Private _paginaActual As Integer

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
        AddHandler btnPaginaAnterior.Click, AddressOf btnPaginaAnterior_Click
        AddHandler btnPaginaSiguiente.Click, AddressOf btnPaginaSiguiente_Click
        CalcularPaginacion()
        ActualizarNavegacion()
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

            Dim inicioCaracter As Integer = If(_iniciosPagina.Count > 0, _iniciosPagina(_paginaActual), 0)
            DibujarContenidoRtf(superficie, inicioCaracter)
            If rtbRenderizador.TextLength = 0 Then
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
    Private Function DibujarContenidoRtf(superficie As Graphics, inicioCaracter As Integer) As Integer
        Using pagina As New Bitmap(638, 800, PixelFormat.Format32bppRgb)
            pagina.SetResolution(96.0F, 96.0F)
            Dim siguiente As Integer = 0
            Using lienzo As Graphics = Graphics.FromImage(pagina)
                lienzo.Clear(Color.White)
                Dim hdc As IntPtr = lienzo.GetHdc()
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
                    formato.chrg = New CHARRANGE With {.cpMin = inicioCaracter, .cpMax = -1}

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

    Private Sub CalcularPaginacion()
        _iniciosPagina.Clear()
        _iniciosPagina.Add(0)

        If rtbRenderizador.TextLength <= 0 Then Return

        Dim inicio As Integer = 0
        Dim intentos As Integer = 0
        While inicio < rtbRenderizador.TextLength AndAlso intentos < 1000
            Dim siguiente As Integer
            Using prueba As New Bitmap(638, 800, PixelFormat.Format32bppRgb)
                prueba.SetResolution(96.0F, 96.0F)
                Using lienzo As Graphics = Graphics.FromImage(prueba)
                    siguiente = DibujarContenidoRtf(lienzo, inicio)
                End Using
            End Using

            If siguiente <= inicio Then Exit While
            If siguiente < rtbRenderizador.TextLength Then _iniciosPagina.Add(siguiente)
            inicio = siguiente
            intentos += 1
        End While

        If inicio < rtbRenderizador.TextLength Then
            lblNota.Text = "No se pudo calcular toda la paginación del contenido. Revise el formato RTF antes de imprimir."
        End If
    End Sub

    Private Sub ActualizarNavegacion()
        Dim total As Integer = Math.Max(1, _iniciosPagina.Count)
        lblPagina.Text = "Folio " & (_paginaActual + 1).ToString() & " de " & total.ToString()
        btnPaginaAnterior.Enabled = _paginaActual > 0
        btnPaginaSiguiente.Enabled = _paginaActual < total - 1
    End Sub

    Private Sub btnPaginaAnterior_Click(sender As Object, e As EventArgs)
        If _paginaActual <= 0 Then Return
        _paginaActual -= 1
        ActualizarNavegacion()
        pnlHoja.Invalidate()
    End Sub

    Private Sub btnPaginaSiguiente_Click(sender As Object, e As EventArgs)
        If _paginaActual >= _iniciosPagina.Count - 1 Then Return
        _paginaActual += 1
        ActualizarNavegacion()
        pnlHoja.Invalidate()
    End Sub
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
