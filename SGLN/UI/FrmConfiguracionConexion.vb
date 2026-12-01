''' <summary>
''' Formulario para configurar la conexión al servidor MySQL.
''' Guarda los parámetros compartidos sin secretos en HKLM y las credenciales
''' cifradas con DPAPI CurrentUser en HKCU. Si no hay permisos de equipo,
''' guarda toda la configuración en el perfil Windows actual.
''' </summary>
Public Class FrmConfiguracionConexion

    Private Sub FrmConfiguracionConexion_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim datos As DatosConexion = Nothing
        Dim errorLectura As Boolean = False

        Try
            datos = ConfiguracionConexion.Cargar()
        Catch ex As Exception
            errorLectura = True
            RegistroErrores.Escribir("FrmConfiguracionConexion.Load", ex)
        End Try

        ' El asistente de recuperación debe seguir disponible incluso cuando
        ' el origen de configuración no se pueda leer.
        If datos Is Nothing Then
            datos = New DatosConexion()
            datos.Origen = "Defecto"
            errorLectura = True
        End If

        txtServidor.Text = datos.Servidor
        txtPuerto.Text = datos.Puerto.ToString()
        txtBaseDatos.Text = datos.BaseDatos
        txtUsuario.Text = datos.Usuario
        txtPassword.Text = datos.Password
        txtUsuarioRespaldo.Text = datos.UsuarioRespaldo
        txtPasswordRespaldo.Text = datos.PasswordRespaldo
        chkMostrarClaves.Checked = False
        txtPassword.UseSystemPasswordChar = True
        txtPasswordRespaldo.UseSystemPasswordChar = True
        txtCertificadoCa.Text = datos.CertificadoCa

        ' Preferred intenta cifrar si MySQL ofrece TLS, sin exigir certificados CA.
        Dim modoActual As String = If(String.IsNullOrWhiteSpace(datos.ModoSsl), "Preferred", datos.ModoSsl.Trim())
        If (String.Equals(modoActual, "VerifyCA", StringComparison.OrdinalIgnoreCase) OrElse
            String.Equals(modoActual, "VerifyFull", StringComparison.OrdinalIgnoreCase)) AndAlso
           String.IsNullOrWhiteSpace(datos.CertificadoCa) Then
            modoActual = "Preferred"
        End If
        If cmbModoSsl.Items.Contains(modoActual) Then
            cmbModoSsl.SelectedItem = modoActual
        Else
            cmbModoSsl.SelectedItem = "Preferred"
        End If
        ActualizarEstadoTls()

        ' Si solo existe configuración compartida, se conserva esa elección.
        chkEquipo.Checked = (datos.Origen = "HKLM" OrElse datos.Origen = "HKCU+HKLM")

        lblRuta.Text = "Origen actual: " & DescripcionOrigen(datos.Origen)
        lblEstado.ForeColor = System.Drawing.Color.DimGray

        If errorLectura Then
            lblEstado.ForeColor = System.Drawing.Color.Firebrick
            lblEstado.Text = "No se pudo leer la configuración anterior. Revise los datos, complete las credenciales y pruebe la conexión antes de guardar."
        ElseIf datos.Origen = "Defecto" Then
            lblEstado.ForeColor = System.Drawing.Color.DarkGoldenrod
            lblEstado.Text = "No se encontró una configuración guardada. Complete los parámetros del servidor y pruebe la conexión."
        ElseIf datos.Origen = "App.config" Then
            lblEstado.Text = "Se cargó una configuración heredada de App.config. Verifique los parámetros y guárdela para almacenarla de forma segura en el registro."
        ElseIf datos.Origen = "HKLM" Then
            lblEstado.Text = "Por seguridad, las contraseñas antiguas compartidas no se cargan. Ingrese las credenciales para este usuario Windows."
        Else
            lblEstado.Text = "Presione ""Probar conexión"" para verificar los datos."
        End If
    End Sub

    Private Sub FrmConfiguracionConexion_FormClosed(sender As Object, e As FormClosedEventArgs) Handles MyBase.FormClosed
        ' Las credenciales solo deben permanecer en los controles mientras
        ' el formulario está abierto; vaciarlas también al cancelar o cerrar.
        txtPassword.Clear()
        txtPasswordRespaldo.Clear()
        chkMostrarClaves.Checked = False
        txtPassword.UseSystemPasswordChar = True
        txtPasswordRespaldo.UseSystemPasswordChar = True
    End Sub

    Private Sub chkMostrarClaves_CheckedChanged(sender As Object, e As EventArgs) Handles chkMostrarClaves.CheckedChanged
        Dim mostrar As Boolean = chkMostrarClaves.Checked
        txtPassword.UseSystemPasswordChar = Not mostrar
        txtPasswordRespaldo.UseSystemPasswordChar = Not mostrar
    End Sub

    Private Function DescripcionOrigen(origen As String) As String
        Select Case origen
            Case "HKLM"
                Return "parámetros compartidos del equipo; faltan las credenciales de este usuario Windows"
            Case "HKCU"
                Return "solo el usuario de Windows actual (HKCU\SOFTWARE\SGLN\Conexion)"
            Case "HKCU+HKLM"
                Return "parámetros compartidos y credenciales privadas de este usuario Windows"
            Case "App.config"
                Return "App.config; se copiará al registro al guardar"
            Case Else
                Return "valores por defecto; se crearán en el registro al guardar"
        End Select
    End Function

    ''' <summary>Valida los campos y devuelve los datos listos para probar o guardar.</summary>
    Private Function LeerFormulario() As DatosConexion
        If String.IsNullOrWhiteSpace(txtServidor.Text) Then
            MessageBox.Show("Ingrese el nombre o la IP del servidor.", "Validación",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtServidor.Focus()
            Return Nothing
        End If

        Dim puerto As Integer
        If Not Integer.TryParse(txtPuerto.Text.Trim(), puerto) OrElse puerto < 1 OrElse puerto > 65535 Then
            MessageBox.Show("El puerto debe ser un número entre 1 y 65535.", "Validación",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtPuerto.Focus()
            Return Nothing
        End If

        If String.IsNullOrWhiteSpace(txtBaseDatos.Text) Then
            MessageBox.Show("Ingrese el nombre de la base de datos.", "Validación",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtBaseDatos.Focus()
            Return Nothing
        End If

        If Not String.Equals(txtBaseDatos.Text.Trim(), "sgln_sv", StringComparison.OrdinalIgnoreCase) Then
            MessageBox.Show("La instalación de producción debe utilizar la base de datos sgln_sv.",
                            "Base de datos no permitida", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtBaseDatos.Focus()
            Return Nothing
        End If

        If String.IsNullOrWhiteSpace(txtUsuario.Text) OrElse txtUsuario.Text.Trim().Length > 32 Then
            MessageBox.Show("El usuario de MySQL debe contener entre 1 y 32 caracteres.", "Validación",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtUsuario.Focus()
            Return Nothing
        End If

        If txtPassword.Text.Length > 128 Then
            MessageBox.Show("La contraseña de MySQL no puede superar 128 caracteres.", "Validación",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtPassword.Focus()
            Return Nothing
        End If

        If txtUsuarioRespaldo.Text.Trim().Length > 32 OrElse txtPasswordRespaldo.Text.Length > 128 Then
            MessageBox.Show("Las credenciales de respaldo admiten un usuario de hasta 32 caracteres y una contraseña de hasta 128.", "Validación",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtUsuarioRespaldo.Focus()
            Return Nothing
        End If

        If txtServidor.Text.Trim().Length > 255 Then
            MessageBox.Show("El servidor no puede superar 255 caracteres.", "Validación",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtServidor.Focus()
            Return Nothing
        End If

        Dim modoSsl As String = If(cmbModoSsl.SelectedItem Is Nothing, "Preferred",
                                   Convert.ToString(cmbModoSsl.SelectedItem))
        Dim servidorLocal As Boolean = DatosConexion.EsServidorLocal(txtServidor.Text)
        If String.Equals(modoSsl, "None", StringComparison.OrdinalIgnoreCase) AndAlso Not servidorLocal Then
            MessageBox.Show("La conexión sin TLS solo está permitida cuando MySQL está en este mismo equipo (localhost o una IP loopback). Para servidores remotos seleccione VerifyCA o VerifyFull.",
                            "Validación TLS", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            cmbModoSsl.Focus()
            Return Nothing
        End If
        If Not String.Equals(modoSsl, "None", StringComparison.OrdinalIgnoreCase) AndAlso
           Not String.Equals(modoSsl, "Preferred", StringComparison.OrdinalIgnoreCase) AndAlso
           Not String.Equals(modoSsl, "VerifyCA", StringComparison.OrdinalIgnoreCase) AndAlso
           Not String.Equals(modoSsl, "VerifyFull", StringComparison.OrdinalIgnoreCase) Then
            MessageBox.Show("Seleccione Preferred para conexiones sin certificado o VerifyCA/VerifyFull para validación estricta.",
                            "Validación TLS", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            cmbModoSsl.Focus()
            Return Nothing
        End If
        If (String.Equals(modoSsl, "VerifyCA", StringComparison.OrdinalIgnoreCase) OrElse
            String.Equals(modoSsl, "VerifyFull", StringComparison.OrdinalIgnoreCase)) AndAlso
           (String.IsNullOrWhiteSpace(txtCertificadoCa.Text) OrElse
            txtCertificadoCa.Text.Trim().Length > 500 OrElse
            Not System.IO.File.Exists(txtCertificadoCa.Text.Trim())) Then
            MessageBox.Show("Seleccione el certificado CA PEM válido que firmó el certificado TLS del servidor MySQL.",
                            "Validación TLS", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            txtCertificadoCa.Focus()
            Return Nothing
        End If

        Return New DatosConexion With {
            .Servidor = txtServidor.Text.Trim(),
            .Puerto = puerto,
            .BaseDatos = txtBaseDatos.Text.Trim(),
            .Usuario = txtUsuario.Text.Trim(),
            .Password = txtPassword.Text,
            .UsuarioRespaldo = txtUsuarioRespaldo.Text.Trim(),
            .PasswordRespaldo = txtPasswordRespaldo.Text,
            .ModoSsl = modoSsl,
            .CertificadoCa = If(String.Equals(modoSsl, "VerifyCA", StringComparison.OrdinalIgnoreCase) OrElse
                                 String.Equals(modoSsl, "VerifyFull", StringComparison.OrdinalIgnoreCase),
                                 txtCertificadoCa.Text.Trim(), "")
        }
    End Function

    Private Sub cmbModoSsl_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbModoSsl.SelectedIndexChanged
        ActualizarEstadoTls()
    End Sub

    Private Sub ActualizarEstadoTls()
        Dim modo As String = If(cmbModoSsl.SelectedItem Is Nothing, "", Convert.ToString(cmbModoSsl.SelectedItem))
        Dim requiereCa As Boolean =
            String.Equals(modo, "VerifyCA", StringComparison.OrdinalIgnoreCase) OrElse
            String.Equals(modo, "VerifyFull", StringComparison.OrdinalIgnoreCase)
        txtCertificadoCa.Enabled = requiereCa
        btnBuscarCertificado.Enabled = requiereCa
        lblCertificadoCa.Enabled = requiereCa
        If requiereCa Then
            lblAyuda.Text = "VerifyCA valida la CA. VerifyFull también valida el nombre del servidor contra el SAN del certificado."
        ElseIf String.Equals(modo, "Preferred", StringComparison.OrdinalIgnoreCase) Then
            lblAyuda.Text = "Preferred: intenta cifrar la conexión si MySQL ofrece TLS, pero no valida el certificado del servidor y puede permitir conexión sin cifrado."
        Else
            lblAyuda.Text = "None: conexión local sin TLS. No requiere certificado CA. Para servidores remotos use Preferred o validación estricta."
        End If
    End Sub

    Private Sub btnBuscarCertificado_Click(sender As Object, e As EventArgs) Handles btnBuscarCertificado.Click
        Using dialogo As New OpenFileDialog()
            dialogo.Title = "Seleccionar certificado CA de MySQL"
            dialogo.Filter = "Certificados PEM (*.pem)|*.pem|Todos los archivos (*.*)|*.*"
            dialogo.CheckFileExists = True
            dialogo.Multiselect = False
            If dialogo.ShowDialog(Me) = DialogResult.OK Then
                txtCertificadoCa.Text = dialogo.FileName
            End If
        End Using
    End Sub

    Private Sub btnProbar_Click(sender As Object, e As EventArgs) Handles btnProbar.Click
        Dim datos As DatosConexion = LeerFormulario()
        If datos Is Nothing Then Return

        Dim mensaje As String = ""
        Dim correcta As Boolean = False

        Try
            Cursor = Cursors.WaitCursor
            btnProbar.Enabled = False
            correcta = ConfiguracionConexion.Probar(datos, mensaje)
        Catch ex As Exception
            RegistroErrores.Escribir("FrmConfiguracionConexion.btnProbar", ex)
            correcta = False
            mensaje = "No se pudo completar la prueba de conexión. Revise el servidor, el certificado TLS y los registros de errores."
        Finally
            Cursor = Cursors.Default
            btnProbar.Enabled = True
        End Try

        lblEstado.ForeColor = If(correcta, System.Drawing.Color.ForestGreen, System.Drawing.Color.Firebrick)
        lblEstado.Text = mensaje
    End Sub

    Private Sub btnGuardar_Click(sender As Object, e As EventArgs) Handles btnGuardar.Click
        UtileriasUI.EjecutarUnaVez(btnGuardar, AddressOf GuardarConfiguracion)
    End Sub

    Private Sub GuardarConfiguracion()
        Dim datos As DatosConexion = LeerFormulario()
        If datos Is Nothing Then Return

        Try
            Cursor = Cursors.WaitCursor
            Dim ambito As String = ConfiguracionConexion.Guardar(datos, chkEquipo.Checked)

            ' Recarga en memoria para que la aplicación use la configuración nueva de inmediato.
            ConfiguracionConexion.Inicializar(True)

            Cursor = Cursors.Default

            Dim mensaje As String
            If ambito = "HKLM+HKCU" Then
                mensaje = "Parámetros del servidor guardados para todos los usuarios. Las contraseñas quedaron cifradas solo para el usuario Windows actual; cada usuario debe guardar sus propias credenciales."
            Else
                mensaje = "Configuración guardada solo para el usuario de Windows actual."
                If chkEquipo.Checked Then
                    mensaje &= Environment.NewLine & Environment.NewLine &
                               "No se pudo completar el guardado compartido. La configuración quedó disponible únicamente para este usuario de Windows. Revise los permisos del registro y vuelva a intentarlo si necesita compartir los parámetros."
                End If
            End If

            MessageBox.Show(mensaje & Environment.NewLine & Environment.NewLine &
                            "Servidor: " & datos.DescripcionCorta(),
                            "Configuración guardada", MessageBoxButtons.OK, MessageBoxIcon.Information)

            Me.DialogResult = DialogResult.OK
            Me.Close()
        Catch ex As Exception
            Cursor = Cursors.Default
            RegistroErrores.Escribir("FrmConfiguracionConexion.btnGuardar", ex)
            MessageBox.Show("No se pudo guardar la configuración de conexión. Verifique los datos y los permisos del registro de Windows.",
                            "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

End Class
