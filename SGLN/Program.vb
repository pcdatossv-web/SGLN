Imports System
Imports System.Windows.Forms
Imports System.Threading

''' <summary>
''' Punto de entrada del sistema. Resuelve la conexión, prepara la base de datos
''' y mantiene el ciclo inicio de sesión -> aplicación -> cierre de sesión.
''' </summary>
Public Module Program

    ' Número máximo de fallos reales al resolver o abrir la conexión.
    Private Const IntentosConexion As Integer = 3

    <STAThread>
    Public Sub Main()
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException)
        AddHandler Application.ThreadException, AddressOf ManejarExcepcionInterfaz
        AddHandler AppDomain.CurrentDomain.UnhandledException, AddressOf ManejarExcepcionProceso

        If Not PrepararBaseDeDatos() Then Return

        ' Una instalación nueva exige crear una clave única; no hay credencial predeterminada.
        If Not InicializadorBD.HayUsuarios() Then
            Using primerAdmin As New FrmPrimerAdministrador()
                If primerAdmin.ShowDialog() <> DialogResult.OK Then Return
            End Using
        End If

        Do
            Sesion.UsuarioActual = Nothing
            Sesion.CerrarSesionSolicitado = False

            Using login As New FrmLogin()
                If login.ShowDialog() <> DialogResult.OK Then Return
            End Using

            Application.Run(New FrmPrincipal())
            Sesion.Limpiar()

            If Not Sesion.CerrarSesionSolicitado Then Exit Do
        Loop
    End Sub

    Private Sub ManejarExcepcionInterfaz(sender As Object, e As ThreadExceptionEventArgs)
        RegistrarExcepcionGlobal("Excepción no controlada en la interfaz", e.Exception)
        MessageBox.Show(
            "Se produjo un error inesperado. El detalle quedó registrado localmente. " &
            "Por seguridad, SGLN se cerrará para evitar continuar con la interfaz en un estado inconsistente.",
            "SGLN El Salvador", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Application.Exit()
    End Sub

    Private Sub ManejarExcepcionProceso(sender As Object, e As UnhandledExceptionEventArgs)
        Dim ex As Exception = TryCast(e.ExceptionObject, Exception)
        If ex Is Nothing Then ex = New Exception(Convert.ToString(e.ExceptionObject))
        RegistrarExcepcionGlobal("Excepción no controlada del proceso", ex)
    End Sub

    Private Sub RegistrarExcepcionGlobal(contexto As String, ex As Exception)
        Try
            RegistroErrores.Escribir(contexto, ex)
        Catch
            ' El registro global nunca debe provocar una segunda excepción.
        End Try
    End Sub

    ''' <summary>
    ''' Separa la conectividad de la preparación del esquema. El asistente de
    ''' conexión solo se ofrece cuando no se puede resolver/abrir la conexión;
    ''' los errores de esquema, permisos o integridad se muestran como tales.
    ''' </summary>
    Private Function PrepararBaseDeDatos() As Boolean
        Dim intento As Integer = 0

        Do
            ' La lectura de HKCU/HKLM/App.config puede fallar si el registro
            ' está dañado o si DPAPI no puede descifrar las credenciales.
            Try
                ConfiguracionConexion.Inicializar()
            Catch ex As Exception
                intento += 1
                RegistrarExcepcionGlobal("Inicio - lectura de configuración de conexión", ex)

                If intento >= IntentosConexion Then
                    MostrarErrorConfiguracion(ex)
                    Return False
                End If

                If Not PreguntarConfigurarConexion(ex.Message) Then Return False
                Continue Do
            End Try

            ' Esta prueba solo comprueba que las credenciales permiten abrir
            ' una sesión MySQL. No valida tablas, triggers ni permisos DDL.
            If Not ConexionBD.ProbarConexion() Then
                intento += 1

                If intento >= IntentosConexion Then
                    MostrarErrorConexion()
                    Return False
                End If

                If Not PreguntarConfigurarConexion(
                    "No se pudo abrir una conexión con MySQL usando la configuración guardada.") Then
                    Return False
                End If

                Continue Do
            End If

            ' La conexión ya fue comprobada. Si falla la preparación posterior,
            ' no se debe volver a pedir al usuario que valide credenciales:
            ' aquí se reportan errores de esquema, permisos, triggers o datos.
            Try
                InicializadorBD.AsegurarBaseDeDatos()
                Return True
            Catch ex As Exception
                RegistrarExcepcionGlobal("Inicio - preparación de base de datos", ex)
                MostrarErrorPreparacion(ex)
                Return False
            End Try
        Loop
    End Function

    Private Function PreguntarConfigurarConexion(detalle As String) As Boolean
        Dim mensaje As String =
            "SGLN no pudo establecer conexión con la base de datos." & Environment.NewLine & Environment.NewLine &
            detalle & Environment.NewLine & Environment.NewLine &
            "Compruebe que MySQL esté iniciado y que el servidor, puerto, usuario y contraseña sean correctos." &
            Environment.NewLine & Environment.NewLine &
            "¿Desea revisar la configuración de conexión?"

        If MessageBox.Show(mensaje, "SGLN El Salvador",
                           MessageBoxButtons.YesNo, MessageBoxIcon.Warning) <> DialogResult.Yes Then
            Return False
        End If

        Using formulario As New FrmConfiguracionConexion()
            Return formulario.ShowDialog() = DialogResult.OK
        End Using
    End Function

    Private Sub MostrarErrorConfiguracion(ex As Exception)
        MessageBox.Show(
            "No se pudo leer la configuración de conexión de SGLN." &
            Environment.NewLine & Environment.NewLine &
            ex.Message & Environment.NewLine & Environment.NewLine &
            "Revise los permisos del registro de Windows y el registro local de errores.",
            "SGLN El Salvador", MessageBoxButtons.OK, MessageBoxIcon.Error)
    End Sub

    Private Sub MostrarErrorConexion()
        MessageBox.Show(
            "No se pudo establecer conexión con MySQL después de varios intentos." &
            Environment.NewLine & Environment.NewLine &
            "Verifique el servicio, el servidor, el puerto, el usuario, la contraseña y la disponibilidad de la base sgln_sv." &
            Environment.NewLine & Environment.NewLine &
            "El detalle técnico quedó registrado localmente.",
            "SGLN El Salvador", MessageBoxButtons.OK, MessageBoxIcon.Error)
    End Sub

    Private Sub MostrarErrorPreparacion(ex As Exception)
        MessageBox.Show(
            "La conexión con MySQL fue establecida, pero SGLN no pudo completar la preparación de la base de datos." &
            Environment.NewLine & Environment.NewLine &
            ex.Message & Environment.NewLine & Environment.NewLine &
            "Este problema no se resuelve volviendo a validar las credenciales. Revise el esquema, los permisos y los triggers indicados en el mensaje.",
            "SGLN El Salvador", MessageBoxButtons.OK, MessageBoxIcon.Error)
    End Sub

End Module
