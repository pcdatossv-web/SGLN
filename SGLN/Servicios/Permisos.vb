Imports System
Imports System.Collections.Generic
Imports System.Data
Imports System.Windows.Forms

''' <summary>
''' Control de acceso por roles. Cada opción del sistema tiene un código
''' (ej. "casos.confirmar_plazo") y cada rol tiene un conjunto de códigos en
''' Rol_Permiso. Los permisos se cargan una vez al iniciar sesión.
'''
''' Ocultar un menú NO basta: cada formulario sensible debe llamar a
''' Permisos.Exigir(...) en su Load y Permisos.ExigirAccion(...) antes de las
''' acciones críticas.
''' </summary>
Public NotInheritable Class Permisos

    Private Shared ReadOnly _activos As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
    Private Shared ReadOnly _sync As New Object()
    Private Shared ReadOnly _revalidacionSync As New Object()
    Private Shared _accesoTotal As Boolean

    Private Sub New()
    End Sub

    ''' <summary>
    ''' En pruebas automatizadas se desactivan los cuadros de mensaje para que
    ''' la batería no quede esperando una confirmación.
    ''' </summary>
    Public Shared Property Silencioso As Boolean

    Public Shared ReadOnly Property AccesoTotal As Boolean
        Get
            SyncLock _sync
                Return _accesoTotal
            End SyncLock
        End Get
    End Property

    Public Shared ReadOnly Property CantidadPermisos As Integer
        Get
            SyncLock _sync
                Return _activos.Count
            End SyncLock
        End Get
    End Property

    ''' <summary>
    ''' Carga los permisos del rol del usuario que inicia sesión. El rol
    ''' protegido (Administrador) tiene acceso total aunque su matriz esté
    ''' incompleta: así nunca se queda fuera del sistema.
    ''' </summary>
    Public Shared Function Cargar(idRol As Integer, esRolProtegido As Boolean) As Boolean
        Dim permisosNuevos As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim accesoTotalNuevo As Boolean = False
        Dim cargaCorrecta As Boolean = False

        If idRol > 0 Then
            Try
                ' Una sola consulta confirma rol activo, marca protegida y
                ' permisos bajo la misma lectura de MySQL; evita inconsistencias
                ' entre varias conexiones si el rol cambia durante la carga.
                Dim tabla As DataTable = New RolRepositorio().CargarPermisosDeRol(idRol)
                If tabla.Rows.Count > 0 Then
                    cargaCorrecta = True
                    accesoTotalNuevo = Convert.ToInt32(tabla.Rows(0)("Protegido")) = 1
                    For Each fila As DataRow In tabla.Rows
                        If fila.IsNull("Codigo") Then Continue For
                        Dim codigo As String = Convert.ToString(fila("Codigo"))
                        If Not String.IsNullOrWhiteSpace(codigo) Then permisosNuevos.Add(codigo.Trim())
                    Next
                End If
            Catch ex As Exception
                ' Si no se puede verificar el rol, no se concede acceso total.
                accesoTotalNuevo = False
                permisosNuevos.Clear()
                RegistroErrores.Escribir("Permisos - cargar", ex)
            End Try
        End If

        ' La carga puede ejecutarse desde acciones concurrentes; sustituir la
        ' colección bajo un único bloqueo evita enumeraciones/modificaciones cruzadas.
        SyncLock _sync
            _activos.Clear()
            For Each codigo As String In permisosNuevos
                _activos.Add(codigo)
            Next
            _accesoTotal = accesoTotalNuevo
        End SyncLock

        Return cargaCorrecta
    End Function

    Public Shared Sub Limpiar()
        SyncLock _sync
            _activos.Clear()
            _accesoTotal = False
        End SyncLock
    End Sub

    ''' <summary>
    ''' Revalida que la cuenta y su rol sigan activos y actualiza los permisos
    ''' de la sesión. También se usa al volver de formularios modales.
    ''' </summary>
    Public Shared Function RevalidarSesion() As Boolean
        SyncLock _revalidacionSync
            Return RevalidarSesionInterna()
        End SyncLock
    End Function

    Private Shared Function RevalidarSesionInterna() As Boolean
        Dim usuarioSesion As UsuarioSesion = Sesion.UsuarioActual
        If usuarioSesion Is Nothing OrElse usuarioSesion.ID <= 0 Then
            ' Una sesión ausente nunca debe dejar permisos de una sesión anterior.
            Limpiar()
            Return False
        End If

        Try
            ' Identidad, rol, huella y matriz se obtienen mediante una sola
            ' consulta. No se mezclan permisos antiguos con un rol recién asignado
            ' si otra estación modifica la cuenta durante la revalidación.
            Dim tabla As DataTable =
                New UsuarioRepositorio().ObtenerEstadoSesionConPermisos(usuarioSesion.ID)

            ' No sobrescribir ni limpiar una sesión nueva si el usuario cerró
            ' sesión o inició otra mientras se ejecutaba la consulta.
            If Not Object.ReferenceEquals(Sesion.UsuarioActual, usuarioSesion) Then Return False

            If tabla Is Nothing OrElse tabla.Rows.Count = 0 Then
                Sesion.Limpiar()
                Return False
            End If

            Dim fila As DataRow = tabla.Rows(0)
            Dim huellaActual As String = Convert.ToString(fila("Huella_Credencial"))
            If String.IsNullOrWhiteSpace(usuarioSesion.HuellaCredencial) OrElse
               Not String.Equals(usuarioSesion.HuellaCredencial, huellaActual,
                                 StringComparison.Ordinal) Then
                Sesion.Limpiar()
                Return False
            End If

            Dim permisosNuevos As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each registro As DataRow In tabla.Rows
                If registro.IsNull("Codigo") Then Continue For
                Dim codigo As String = Convert.ToString(registro("Codigo"))
                If Not String.IsNullOrWhiteSpace(codigo) Then permisosNuevos.Add(codigo.Trim())
            Next
            Dim accesoTotalNuevo As Boolean =
                Convert.ToInt32(fila("Rol_Protegido")) = 1

            ' Aplicar identidad y matriz como una sola actualización en memoria.
            usuarioSesion.Usuario = Convert.ToString(fila("Usuario"))
            usuarioSesion.NombreCompleto = Convert.ToString(fila("Nombre_Completo"))
            usuarioSesion.IDRol = Convert.ToInt32(fila("ID_Rol"))
            usuarioSesion.Rol = Convert.ToString(fila("Rol"))
            usuarioSesion.RolProtegido = accesoTotalNuevo

            SyncLock _sync
                _activos.Clear()
                For Each codigo As String In permisosNuevos
                    _activos.Add(codigo)
                Next
                _accesoTotal = accesoTotalNuevo
            End SyncLock
            Return True
        Catch ex As Exception
            ' Una excepción no debe revocar una sesión distinta que haya
            ' iniciado mientras esta revalidación estaba en curso.
            If Object.ReferenceEquals(Sesion.UsuarioActual, usuarioSesion) Then Sesion.Limpiar()
            RegistroErrores.Escribir("Permisos - validar sesión", ex)
            Return False
        End Try
    End Function

    ''' <summary>Autoriza operaciones de servicio solo con una sesión autenticada y permiso explícito.</summary>
    Public Shared Function TieneAcceso(codigo As String) As Boolean
        If Not RevalidarSesion() Then Return False
        Return Puede(codigo)
    End Function

    ''' <summary>
    ''' Revalida la sesión una sola vez y comprueba una lista de permisos alternativos.
    ''' Se utiliza cuando una operación admite más de un perfil funcional de acceso.
    ''' </summary>
    Public Shared Function TieneAccesoAlguno(ParamArray codigos As String()) As Boolean
        If Not RevalidarSesion() OrElse codigos Is Nothing Then Return False

        For Each codigo As String In codigos
            If Puede(codigo) Then Return True
        Next

        Return False
    End Function

    ''' <summary>
    ''' Revalida la sesión una sola vez y exige que todos los permisos indicados
    ''' sigan vigentes en la misma matriz consultada.
    ''' </summary>
    Public Shared Function TieneAccesoTodos(ParamArray codigos As String()) As Boolean
        If codigos Is Nothing OrElse codigos.Length = 0 OrElse Not RevalidarSesion() Then Return False

        For Each codigo As String In codigos
            If Not Puede(codigo) Then Return False
        Next
        Return True
    End Function

    Public Shared Function Puede(codigo As String) As Boolean
        ' Un permiso sin código nunca debe conceder acceso (fail-closed).
        If String.IsNullOrWhiteSpace(codigo) Then Return False
        SyncLock _sync
            If _accesoTotal Then Return True
            Return _activos.Contains(codigo.Trim())
        End SyncLock
    End Function

    ''' <summary>
    ''' Verifica un permiso al abrir un formulario. Devuelve False y muestra el
    ''' motivo: el formulario debe salir de su Load sin continuar.
    ''' </summary>
    Public Shared Function Exigir(codigo As String, formulario As Form) As Boolean
        If TieneAcceso(codigo) Then Return True

        If Sesion.UsuarioActual Is Nothing Then
            Avisar("La sesión ya no está vigente o no se pudo verificar. Inicie sesión nuevamente.")
        Else
            Avisar("Su rol (" & Sesion.RolActual & ") no tiene permiso para abrir esta opción." & Environment.NewLine &
                   "Solicite el acceso al administrador del sistema.")
        End If
        If formulario IsNot Nothing AndAlso Not Silencioso Then formulario.Close()
        Return False
    End Function

    ''' <summary>
    ''' Verifica un permiso justo antes de una acción crítica (confirmar plazo,
    ''' cerrar libro, reportar a la UIF, respaldar, etc.).
    ''' </summary>
    Public Shared Function ExigirAccion(codigo As String) As Boolean
        If TieneAcceso(codigo) Then Return True

        If Sesion.UsuarioActual Is Nothing Then
            Avisar("La sesión ya no está vigente o no se pudo verificar. Inicie sesión nuevamente.")
        Else
            Avisar("Su rol (" & Sesion.RolActual & ") no tiene permiso para realizar esta acción.")
        End If
        Return False
    End Function

    Private Shared Sub Avisar(mensaje As String)
        RegistroErrores.Escribir("Permisos - denegado", New UnauthorizedAccessException(mensaje))
        If Not Silencioso Then
            MessageBox.Show(mensaje, "Permiso denegado", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End If
    End Sub

End Class
