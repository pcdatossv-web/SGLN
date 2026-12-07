Imports System
Imports System.Drawing.Printing
Imports System.Windows.Forms

''' <summary>
''' Captura medidas físicas del papel protocolo por impresora.
''' Solo guarda borradores; no habilita impresión hasta calibración física posterior.
''' </summary>
Public Class FrmCalibracionProtocolo

    Private Sub FrmCalibracionProtocolo_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        cboImpresora.Items.Clear()
        For Each nombre As String In PrinterSettings.InstalledPrinters
            cboImpresora.Items.Add(nombre)
        Next

        If cboImpresora.Items.Count > 0 Then
            Dim predeterminada As String = New PrinterSettings().PrinterName
            Dim indice As Integer = cboImpresora.FindStringExact(predeterminada)
            cboImpresora.SelectedIndex = If(indice >= 0, indice, 0)
        Else
            lblEstado.Text = "Windows no informa impresoras instaladas. Instale o conecte una impresora."
            btnGuardar.Enabled = False
        End If
    End Sub

    Private Sub cboImpresora_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cboImpresora.SelectedIndexChanged
        If cboImpresora.SelectedItem Is Nothing Then Return
        Try
            Dim perfil As PerfilPapelProtocolo = PerfilPapelProtocolo.Cargar(cboImpresora.SelectedItem.ToString())
            txtNombrePapel.Text = perfil.NombrePapel
            nudAncho.Value = Limitar(perfil.AnchoPapelMm, nudAncho)
            nudAlto.Value = Limitar(perfil.AltoPapelMm, nudAlto)
            nudIzquierdo.Value = Limitar(perfil.MargenIzquierdoMm, nudIzquierdo)
            nudSuperior.Value = Limitar(perfil.MargenSuperiorMm, nudSuperior)
            nudDerecho.Value = Limitar(perfil.MargenDerechoMm, nudDerecho)
            nudInferior.Value = Limitar(perfil.MargenInferiorMm, nudInferior)
            nudOffsetX.Value = Limitar(perfil.DesplazamientoXmm, nudOffsetX)
            nudOffsetY.Value = Limitar(perfil.DesplazamientoYmm, nudOffsetY)
            nudInterlineado.Value = Limitar(If(perfil.InterlineadoMm > 0D, perfil.InterlineadoMm, 6D), nudInterlineado)
            lblEstado.Text = If(perfil.Calibrado, "Existe un perfil calibrado. Al guardar cambios se conservará como borrador hasta repetir la prueba física.", "Perfil sin calibrar. La impresión permanece deshabilitada.")
        Catch ex As Exception
            lblEstado.Text = "No se pudo cargar el perfil: " & ex.Message
        End Try
    End Sub

    Private Shared Function Limitar(valor As Decimal, control As NumericUpDown) As Decimal
        Return Math.Max(control.Minimum, Math.Min(control.Maximum, valor))
    End Function

    Private Sub btnGuardar_Click(sender As Object, e As EventArgs) Handles btnGuardar.Click
        If cboImpresora.SelectedItem Is Nothing Then
            MessageBox.Show("Seleccione una impresora.", "Calibración de protocolo", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Dim perfil As New PerfilPapelProtocolo With {
            .NombreImpresora = cboImpresora.SelectedItem.ToString(),
            .NombrePapel = txtNombrePapel.Text.Trim(),
            .AnchoPapelMm = nudAncho.Value,
            .AltoPapelMm = nudAlto.Value,
            .MargenIzquierdoMm = nudIzquierdo.Value,
            .MargenSuperiorMm = nudSuperior.Value,
            .MargenDerechoMm = nudDerecho.Value,
            .MargenInferiorMm = nudInferior.Value,
            .DesplazamientoXmm = nudOffsetX.Value,
            .DesplazamientoYmm = nudOffsetY.Value,
            .InterlineadoMm = nudInterlineado.Value,
            .DpiHorizontal = 96,
            .DpiVertical = 96,
            .Calibrado = False
        }

        Try
            perfil.GuardarBorrador()
            lblEstado.Text = "Configuración guardada como borrador. No habilita impresión física."
            MessageBox.Show("Las medidas se guardaron localmente para esta impresora. La impresión continúa bloqueada hasta completar la calibración física.", "Calibración de protocolo", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Catch ex As Exception
            MessageBox.Show(ex.Message, "No se pudo guardar el perfil", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End Try
    End Sub

    Private Sub btnCerrar_Click(sender As Object, e As EventArgs) Handles btnCerrar.Click
        Close()
    End Sub

End Class
