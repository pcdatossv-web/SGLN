<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class FrmVistaPreviaProtocolo
    Inherits System.Windows.Forms.Form

    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then
                components.Dispose()
            End If
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    Private components As System.ComponentModel.IContainer

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.lblNota = New System.Windows.Forms.Label()
        Me.rtbRenderizador = New System.Windows.Forms.RichTextBox()
        Me.pnlHoja = New PanelVistaProtocolo()
        Me.btnCerrar = New System.Windows.Forms.Button()
        Me.btnPaginaAnterior = New System.Windows.Forms.Button()
        Me.btnPaginaSiguiente = New System.Windows.Forms.Button()
        Me.lblPagina = New System.Windows.Forms.Label()
        Me.SuspendLayout()
        '
        ' rtbRenderizador
        '
        Me.rtbRenderizador.BorderStyle = System.Windows.Forms.BorderStyle.None
        Me.rtbRenderizador.DetectUrls = False
        Me.rtbRenderizador.Location = New System.Drawing.Point(0, 0)
        Me.rtbRenderizador.Name = "rtbRenderizador"
        Me.rtbRenderizador.Size = New System.Drawing.Size(1, 1)
        Me.rtbRenderizador.TabStop = False
        Me.rtbRenderizador.Visible = False
        '
        ' lblNota
        '
        Me.lblNota.Anchor = CType(((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.lblNota.Location = New System.Drawing.Point(12, 12)
        Me.lblNota.Name = "lblNota"
        Me.lblNota.Size = New System.Drawing.Size(860, 36)
        Me.lblNota.TabIndex = 0
        Me.lblNota.Text = "Vista esquemática basada en la referencia de 24 líneas. No reproduce el sello ni medidas oficiales; las líneas no se imprimirán. El texto usa formato tipográfico de referencia y requiere calibración física."
        '
        ' pnlHoja
        '
        Me.pnlHoja.Anchor = CType((((System.Windows.Forms.AnchorStyles.Top Or System.Windows.Forms.AnchorStyles.Bottom) Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.pnlHoja.BackColor = System.Drawing.Color.FromArgb(238, 240, 243)
        Me.pnlHoja.Location = New System.Drawing.Point(12, 55)
        Me.pnlHoja.Name = "pnlHoja"
        Me.pnlHoja.Size = New System.Drawing.Size(860, 620)
        Me.pnlHoja.TabIndex = 1
        '
        ' btnPaginaAnterior
        Me.btnPaginaAnterior.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
        Me.btnPaginaAnterior.Location = New System.Drawing.Point(520, 684)
        Me.btnPaginaAnterior.Name = "btnPaginaAnterior"
        Me.btnPaginaAnterior.Size = New System.Drawing.Size(100, 30)
        Me.btnPaginaAnterior.TabIndex = 2
        Me.btnPaginaAnterior.Text = "Anterior"
        Me.btnPaginaAnterior.UseVisualStyleBackColor = True
        '
        ' lblPagina
        Me.lblPagina.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
        Me.lblPagina.Location = New System.Drawing.Point(625, 689)
        Me.lblPagina.Name = "lblPagina"
        Me.lblPagina.Size = New System.Drawing.Size(90, 20)
        Me.lblPagina.TabIndex = 3
        Me.lblPagina.Text = "Folio 1 de 1"
        Me.lblPagina.TextAlign = System.Drawing.ContentAlignment.MiddleCenter
        '
        ' btnPaginaSiguiente
        Me.btnPaginaSiguiente.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left), System.Windows.Forms.AnchorStyles)
        Me.btnPaginaSiguiente.Location = New System.Drawing.Point(715, 684)
        Me.btnPaginaSiguiente.Name = "btnPaginaSiguiente"
        Me.btnPaginaSiguiente.Size = New System.Drawing.Size(100, 30)
        Me.btnPaginaSiguiente.TabIndex = 4
        Me.btnPaginaSiguiente.Text = "Siguiente"
        Me.btnPaginaSiguiente.UseVisualStyleBackColor = True
        '
        ' btnCerrar
        '
        Me.btnCerrar.Anchor = CType((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.btnCerrar.DialogResult = System.Windows.Forms.DialogResult.Cancel
        Me.btnCerrar.Location = New System.Drawing.Point(772, 684)
        Me.btnCerrar.Name = "btnCerrar"
        Me.btnCerrar.Size = New System.Drawing.Size(100, 30)
        Me.btnCerrar.TabIndex = 2
        Me.btnCerrar.Text = "Cerrar"
        Me.btnCerrar.UseVisualStyleBackColor = True
        '
        ' FrmVistaPreviaProtocolo
        '
        Me.AcceptButton = Me.btnCerrar
        Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.CancelButton = Me.btnCerrar
        Me.ClientSize = New System.Drawing.Size(884, 726)
        Me.Controls.Add(Me.rtbRenderizador)
        Me.Controls.Add(Me.btnPaginaSiguiente)
        Me.Controls.Add(Me.lblPagina)
        Me.Controls.Add(Me.btnPaginaAnterior)
        Me.Controls.Add(Me.btnCerrar)
        Me.Controls.Add(Me.pnlHoja)
        Me.Controls.Add(Me.lblNota)
        Me.Font = New System.Drawing.Font("Segoe UI", 9.0!)
        Me.MinimumSize = New System.Drawing.Size(700, 600)
        Me.Name = "FrmVistaPreviaProtocolo"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Vista previa de papel protocolo"
        Me.ResumeLayout(False)
    End Sub

    Friend WithEvents lblNota As System.Windows.Forms.Label
    Friend WithEvents rtbRenderizador As System.Windows.Forms.RichTextBox
    Friend WithEvents pnlHoja As PanelVistaProtocolo
    Friend WithEvents btnCerrar As System.Windows.Forms.Button
    Friend WithEvents btnPaginaAnterior As System.Windows.Forms.Button
    Friend WithEvents btnPaginaSiguiente As System.Windows.Forms.Button
    Friend WithEvents lblPagina As System.Windows.Forms.Label
End Class
