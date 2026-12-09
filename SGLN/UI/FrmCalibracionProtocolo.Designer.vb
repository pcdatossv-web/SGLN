<Global.Microsoft.VisualBasic.CompilerServices.DesignerGenerated()>
Partial Class FrmCalibracionProtocolo
    Inherits System.Windows.Forms.Form

    <System.Diagnostics.DebuggerNonUserCode()>
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        Try
            If disposing AndAlso components IsNot Nothing Then components.Dispose()
        Finally
            MyBase.Dispose(disposing)
        End Try
    End Sub

    Private components As System.ComponentModel.IContainer

    <System.Diagnostics.DebuggerStepThrough()>
    Private Sub InitializeComponent()
        Me.lblTitulo = New System.Windows.Forms.Label()
        Me.lblImpresora = New System.Windows.Forms.Label()
        Me.cboImpresora = New System.Windows.Forms.ComboBox()
        Me.lblPapel = New System.Windows.Forms.Label()
        Me.txtNombrePapel = New System.Windows.Forms.TextBox()
        Me.lblAncho = New System.Windows.Forms.Label()
        Me.nudAncho = New System.Windows.Forms.NumericUpDown()
        Me.lblAlto = New System.Windows.Forms.Label()
        Me.nudAlto = New System.Windows.Forms.NumericUpDown()
        Me.lblIzquierdo = New System.Windows.Forms.Label()
        Me.nudIzquierdo = New System.Windows.Forms.NumericUpDown()
        Me.lblSuperior = New System.Windows.Forms.Label()
        Me.nudSuperior = New System.Windows.Forms.NumericUpDown()
        Me.lblDerecho = New System.Windows.Forms.Label()
        Me.nudDerecho = New System.Windows.Forms.NumericUpDown()
        Me.lblInferior = New System.Windows.Forms.Label()
        Me.nudInferior = New System.Windows.Forms.NumericUpDown()
        Me.lblOffsetX = New System.Windows.Forms.Label()
        Me.nudOffsetX = New System.Windows.Forms.NumericUpDown()
        Me.lblOffsetY = New System.Windows.Forms.Label()
        Me.nudOffsetY = New System.Windows.Forms.NumericUpDown()
        Me.lblInterlineado = New System.Windows.Forms.Label()
        Me.nudInterlineado = New System.Windows.Forms.NumericUpDown()
        Me.lblEstado = New System.Windows.Forms.Label()
        Me.btnGuardar = New System.Windows.Forms.Button()
        Me.btnCerrar = New System.Windows.Forms.Button()
        Me.btnHojaPrueba = New System.Windows.Forms.Button()
        CType(Me.nudAncho, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudAlto, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudIzquierdo, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudSuperior, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudDerecho, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudInferior, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudOffsetX, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudOffsetY, System.ComponentModel.ISupportInitialize).BeginInit()
        CType(Me.nudInterlineado, System.ComponentModel.ISupportInitialize).BeginInit()
        Me.SuspendLayout()
        '
        ' labels and fields
        '
        Me.lblTitulo.AutoSize = True
        Me.lblTitulo.Font = New System.Drawing.Font("Segoe UI", 12.0!, System.Drawing.FontStyle.Bold)
        Me.lblTitulo.Location = New System.Drawing.Point(18, 15)
        Me.lblTitulo.Text = "Configuración del papel protocolo"
        Me.lblImpresora.AutoSize = True
        Me.lblImpresora.Location = New System.Drawing.Point(20, 55)
        Me.lblImpresora.Text = "Impresora"
        Me.cboImpresora.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList
        Me.cboImpresora.Location = New System.Drawing.Point(160, 51)
        Me.cboImpresora.Size = New System.Drawing.Size(430, 23)
        Me.lblPapel.AutoSize = True
        Me.lblPapel.Location = New System.Drawing.Point(20, 88)
        Me.lblPapel.Text = "Tipo / nombre de papel"
        Me.txtNombrePapel.Location = New System.Drawing.Point(160, 84)
        Me.txtNombrePapel.Size = New System.Drawing.Size(430, 23)
        '
        ' Measurement labels
        '
        Me.lblAncho.AutoSize = True
        Me.lblAncho.Location = New System.Drawing.Point(20, 132)
        Me.lblAncho.Text = "Ancho (mm)"
        Me.nudAncho.Location = New System.Drawing.Point(160, 128)
        Me.lblAlto.AutoSize = True
        Me.lblAlto.Location = New System.Drawing.Point(310, 132)
        Me.lblAlto.Text = "Alto (mm)"
        Me.nudAlto.Location = New System.Drawing.Point(420, 128)
        Me.lblIzquierdo.AutoSize = True
        Me.lblIzquierdo.Location = New System.Drawing.Point(20, 168)
        Me.lblIzquierdo.Text = "Margen izquierdo (mm)"
        Me.nudIzquierdo.Location = New System.Drawing.Point(160, 164)
        Me.lblSuperior.AutoSize = True
        Me.lblSuperior.Location = New System.Drawing.Point(310, 168)
        Me.lblSuperior.Text = "Margen superior (mm)"
        Me.nudSuperior.Location = New System.Drawing.Point(455, 164)
        Me.lblDerecho.AutoSize = True
        Me.lblDerecho.Location = New System.Drawing.Point(20, 204)
        Me.lblDerecho.Text = "Margen derecho (mm)"
        Me.nudDerecho.Location = New System.Drawing.Point(160, 200)
        Me.lblInferior.AutoSize = True
        Me.lblInferior.Location = New System.Drawing.Point(310, 204)
        Me.lblInferior.Text = "Margen inferior (mm)"
        Me.nudInferior.Location = New System.Drawing.Point(455, 200)
        Me.lblOffsetX.AutoSize = True
        Me.lblOffsetX.Location = New System.Drawing.Point(20, 240)
        Me.lblOffsetX.Text = "Ajuste horizontal (mm)"
        Me.nudOffsetX.Location = New System.Drawing.Point(160, 236)
        Me.lblOffsetY.AutoSize = True
        Me.lblOffsetY.Location = New System.Drawing.Point(310, 240)
        Me.lblOffsetY.Text = "Ajuste vertical (mm)"
        Me.nudOffsetY.Location = New System.Drawing.Point(455, 236)
        Me.lblInterlineado.AutoSize = True
        Me.lblInterlineado.Location = New System.Drawing.Point(20, 276)
        Me.lblInterlineado.Text = "Interlineado (mm)"
        Me.nudInterlineado.Location = New System.Drawing.Point(160, 272)
        '
        ' NumericUpDown defaults
        '
        For Each control As System.Windows.Forms.NumericUpDown In New System.Windows.Forms.NumericUpDown() {Me.nudAncho, Me.nudAlto}
            control.DecimalPlaces = 2
            control.Maximum = New Decimal(New Integer() {500, 0, 0, 0})
            control.Minimum = New Decimal(New Integer() {0, 0, 0, 0})
            control.Size = New System.Drawing.Size(110, 23)
        Next
        Me.nudAlto.Maximum = New Decimal(New Integer() {600, 0, 0, 0})
        For Each control As System.Windows.Forms.NumericUpDown In New System.Windows.Forms.NumericUpDown() {Me.nudIzquierdo, Me.nudSuperior, Me.nudDerecho, Me.nudInferior}
            control.DecimalPlaces = 2
            control.Maximum = New Decimal(New Integer() {100, 0, 0, 0})
            control.Size = New System.Drawing.Size(110, 23)
        Next
        For Each control As System.Windows.Forms.NumericUpDown In New System.Windows.Forms.NumericUpDown() {Me.nudOffsetX, Me.nudOffsetY}
            control.DecimalPlaces = 2
            control.Minimum = New Decimal(New Integer() {-30, 0, 0, -2147483648})
            control.Maximum = New Decimal(New Integer() {30, 0, 0, 0})
            control.Size = New System.Drawing.Size(110, 23)
        Next
        Me.nudInterlineado.DecimalPlaces = 2
        Me.nudInterlineado.Minimum = New Decimal(New Integer() {0, 0, 0, 0})
        Me.nudInterlineado.Maximum = New Decimal(New Integer() {20, 0, 0, 0})
        Me.nudInterlineado.Size = New System.Drawing.Size(110, 23)
        '
        ' status and buttons
        '
        Me.lblEstado.Anchor = CType(((System.Windows.Forms.AnchorStyles.Bottom Or System.Windows.Forms.AnchorStyles.Left) Or System.Windows.Forms.AnchorStyles.Right), System.Windows.Forms.AnchorStyles)
        Me.lblEstado.Location = New System.Drawing.Point(20, 320)
        Me.lblEstado.Size = New System.Drawing.Size(570, 48)
        Me.lblEstado.Text = "Introduzca medidas tomadas de la hoja física. Los campos inician vacíos; guardar solo crea un borrador y no habilita impresión."
        Me.btnGuardar.Location = New System.Drawing.Point(370, 390)
        Me.btnGuardar.Size = New System.Drawing.Size(105, 32)
        Me.btnGuardar.Text = "Guardar borrador"
        Me.btnGuardar.UseVisualStyleBackColor = True
        Me.btnCerrar.Location = New System.Drawing.Point(485, 390)
        Me.btnCerrar.Size = New System.Drawing.Size(105, 32)
        Me.btnCerrar.Text = "Cerrar"
        Me.btnCerrar.UseVisualStyleBackColor = True
        Me.btnHojaPrueba.Location = New System.Drawing.Point(20, 390)
        Me.btnHojaPrueba.Size = New System.Drawing.Size(180, 32)
        Me.btnHojaPrueba.Text = "Imprimir hoja de prueba"
        Me.btnHojaPrueba.UseVisualStyleBackColor = True
        '
        ' FrmCalibracionProtocolo
        '
        Me.AcceptButton = Me.btnGuardar
        Me.AutoScaleDimensions = New System.Drawing.SizeF(7.0!, 15.0!)
        Me.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font
        Me.ClientSize = New System.Drawing.Size(610, 440)
        Me.Controls.AddRange(New System.Windows.Forms.Control() {Me.lblTitulo, Me.lblImpresora, Me.cboImpresora, Me.lblPapel, Me.txtNombrePapel, Me.lblAncho, Me.nudAncho, Me.lblAlto, Me.nudAlto, Me.lblIzquierdo, Me.nudIzquierdo, Me.lblSuperior, Me.nudSuperior, Me.lblDerecho, Me.nudDerecho, Me.lblInferior, Me.nudInferior, Me.lblOffsetX, Me.nudOffsetX, Me.lblOffsetY, Me.nudOffsetY, Me.lblInterlineado, Me.nudInterlineado, Me.lblEstado, Me.btnGuardar, Me.btnCerrar, Me.btnHojaPrueba})
        Me.Font = New System.Drawing.Font("Segoe UI", 9.0!)
        Me.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog
        Me.MaximizeBox = False
        Me.MinimizeBox = False
        Me.Name = "FrmCalibracionProtocolo"
        Me.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent
        Me.Text = "Calibración de papel protocolo"
        CType(Me.nudAncho, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudAlto, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudIzquierdo, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudSuperior, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudDerecho, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudInferior, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudOffsetX, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudOffsetY, System.ComponentModel.ISupportInitialize).EndInit()
        CType(Me.nudInterlineado, System.ComponentModel.ISupportInitialize).EndInit()
        Me.ResumeLayout(False)
        Me.PerformLayout()
    End Sub

    Friend WithEvents lblTitulo As System.Windows.Forms.Label
    Friend WithEvents lblImpresora As System.Windows.Forms.Label
    Friend WithEvents cboImpresora As System.Windows.Forms.ComboBox
    Friend WithEvents lblPapel As System.Windows.Forms.Label
    Friend WithEvents txtNombrePapel As System.Windows.Forms.TextBox
    Friend WithEvents lblAncho As System.Windows.Forms.Label
    Friend WithEvents nudAncho As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblAlto As System.Windows.Forms.Label
    Friend WithEvents nudAlto As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblIzquierdo As System.Windows.Forms.Label
    Friend WithEvents nudIzquierdo As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblSuperior As System.Windows.Forms.Label
    Friend WithEvents nudSuperior As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblDerecho As System.Windows.Forms.Label
    Friend WithEvents nudDerecho As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblInferior As System.Windows.Forms.Label
    Friend WithEvents nudInferior As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblOffsetX As System.Windows.Forms.Label
    Friend WithEvents nudOffsetX As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblOffsetY As System.Windows.Forms.Label
    Friend WithEvents nudOffsetY As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblInterlineado As System.Windows.Forms.Label
    Friend WithEvents nudInterlineado As System.Windows.Forms.NumericUpDown
    Friend WithEvents lblEstado As System.Windows.Forms.Label
    Friend WithEvents btnGuardar As System.Windows.Forms.Button
    Friend WithEvents btnCerrar As System.Windows.Forms.Button
    Friend WithEvents btnHojaPrueba As System.Windows.Forms.Button
End Class
