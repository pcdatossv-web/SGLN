Imports System
Imports System.Data
Imports System.Text.RegularExpressions
Imports MySql.Data.MySqlClient

''' <summary>
''' Reglas de negocio del mantenimiento de usuarios. La validación de "nunca
''' quedarse sin administrador" se hace aquí y también con triggers en MySQL.
''' </summary>
Public Class ServicioUsuarios

    Private ReadOnly _repositorio As New UsuarioRepositorio()
    Private ReadOnly _roles As New RolRepositorio()

    Private Shared ReadOnly PatronUsuario As New Regex("^[a-zA-Z0-9._-]{3,50}$")

    ''' <summary>
    ''' Revalida la sesión y el permiso en cada entrada del servicio.
    ''' La visibilidad del menú o la activación del formulario no constituyen
    ''' una autorización suficiente para operaciones invocadas directamente.
    ''' </summary>
    Private Function TienePermisoUsuariosVigente() As Boolean
        Return Permisos.RevalidarSesion() AndAlso
               Permisos.Puede("config.usuarios")
    End Function

    Public Function Listar() As DataTable
        If Not TienePermisoUsuariosVigente() Then Return New DataTable()
        Return _repositorio.Listar()
    End Function

    Public Function RolesDisponibles() As DataTable
        If Not TienePermisoUsuariosVigente() Then Return New DataTable()
        Return _roles.RolesActivos()
    End Function

    Public Function Crear(usuario As String, nombreCompleto As String, clave As String,
                          idRol As Integer, activo As Boolean) As Respuesta
        If Not TienePermisoUsuariosVigente() Then Return Respuesta.Fallo("No tiene permiso vigente para administrar usuarios o la sesión dejó de ser válida.")


        Dim errorValidacion As String = ValidarDatos(usuario, nombreCompleto, clave, idRol)
        If errorValidacion <> "" Then Return Respuesta.Fallo(errorValidacion)

        Dim errorAsignacionAdmin As String = ValidarAsignacionAdministrador(idRol)
        If errorAsignacionAdmin <> "" Then Return Respuesta.Fallo(errorAsignacionAdmin)

        Return _repositorio.Crear(usuario.Trim(), nombreCompleto.Trim(), clave, idRol, activo)
    End Function

    Public Function Actualizar(id As Integer, nombreCompleto As String, idRol As Integer,
                               activo As Boolean, Optional nombreEsperado As String = Nothing,
                               Optional idRolEsperado As Integer = 0) As Respuesta
        If Not TienePermisoUsuariosVigente() Then Return Respuesta.Fallo("No tiene permiso vigente para administrar usuarios o la sesión dejó de ser válida.")


        If id <= 0 Then Return Respuesta.Fallo("Seleccione un usuario.")
        If Sesion.UsuarioActual IsNot Nothing AndAlso Sesion.UsuarioActual.ID = id AndAlso
           (idRol <> Sesion.UsuarioActual.IDRol OrElse Not activo) Then
            Return Respuesta.Fallo("No puede cambiar su propio rol ni desactivar su cuenta desde esta sesión. Solicite a otro administrador que realice el cambio.")
        End If
        If _repositorio.EsAdministrador(id) AndAlso Not EsAdministradorAutenticado() Then
            Return Respuesta.Fallo("Solo un administrador puede modificar otra cuenta Administrador.")
        End If
        If String.IsNullOrWhiteSpace(nombreCompleto) Then Return Respuesta.Fallo("Indique el nombre completo.")
        If nombreCompleto.Trim().Length > 150 Then Return Respuesta.Fallo("El nombre no puede superar 150 caracteres.")
        If idRol <= 0 Then Return Respuesta.Fallo("Seleccione un rol.")

        Dim errorRol As String = ValidarRolActivo(idRol)
        If errorRol <> "" Then Return Respuesta.Fallo(errorRol)

        Dim errorAsignacionAdmin As String = ValidarAsignacionAdministrador(idRol)
        If errorAsignacionAdmin <> "" Then Return Respuesta.Fallo(errorAsignacionAdmin)

        ' Si el usuario es administrador y se le quita el rol o se desactiva,
        ' debe quedar otro administrador activo.
        If _repositorio.EsAdministrador(id) AndAlso Not EsRolProtegido(idRol) Then
            If _repositorio.ContarAdministradoresActivos(id) = 0 Then
                Return Respuesta.Fallo("Debe quedar al menos un usuario administrador activo.")
            End If
        ElseIf _repositorio.EsAdministrador(id) AndAlso Not activo Then
            If _repositorio.ContarAdministradoresActivos(id) = 0 Then
                Return Respuesta.Fallo("Debe quedar al menos un usuario administrador activo.")
            End If
        End If

        Return _repositorio.Actualizar(id, nombreCompleto, idRol, activo, nombreEsperado, idRolEsperado)
    End Function

    ''' <summary>
    ''' Restablece la clave sin pedir la anterior. Solo lo usa el administrador
    ''' (permiso config.usuarios).
    ''' </summary>
    Public Function RestablecerClave(id As Integer, claveNueva As String) As Respuesta
        Return Respuesta.Fallo("El restablecimiento requiere confirmar la identidad del administrador.")
    End Function

    Public Function RestablecerClave(id As Integer, claveNueva As String, claveAdministrador As String) As Respuesta
        If Not Permisos.RevalidarSesion() OrElse Not Permisos.Puede("config.usuarios") OrElse
           Not EsAdministradorAutenticado() Then
            Return Respuesta.Fallo("No tiene autorización administrativa vigente para restablecer claves.")
        End If
        If id <= 0 Then Return Respuesta.Fallo("Seleccione un usuario.")
        If Sesion.UsuarioActual IsNot Nothing AndAlso Sesion.UsuarioActual.ID = id Then
            Return Respuesta.Fallo("Para cambiar su propia clave, utilice la opción de cambio de clave que solicita la clave actual.")
        End If
        If String.IsNullOrEmpty(claveAdministrador) OrElse claveAdministrador.Length > 128 Then
            Return Respuesta.Fallo("Ingrese la clave actual del administrador.")
        End If
        Dim errorClave As String = SeguridadClave.ValidarClaveNuevaInicial(claveNueva)
        If errorClave <> "" Then Return Respuesta.Fallo(errorClave)
        Return _repositorio.CambiarClave(id, claveNueva, claveAdministrador)
    End Function

    ''' <summary>Cambio de la propia clave: exige la clave actual.</summary>
    Public Function CambiarClavePropia(id As Integer, claveActual As String, claveNueva As String) As Respuesta
        If Not Permisos.RevalidarSesion() Then
            Return Respuesta.Fallo("La sesión ya no es válida. Inicie sesión nuevamente.")
        End If
        If Sesion.UsuarioActual Is Nothing OrElse Sesion.UsuarioActual.ID <> id Then Return Respuesta.Fallo("Solo puede cambiar la clave de la cuenta con la que inició sesión.")

        If id <= 0 Then Return Respuesta.Fallo("Seleccione un usuario.")
        Dim errorClave As String = SeguridadClave.ValidarClaveNuevaInicial(claveNueva)
        If errorClave <> "" Then Return Respuesta.Fallo(errorClave)
        Return _repositorio.CambiarClavePropia(id, claveActual, claveNueva)
    End Function

    Public Function Activar(id As Integer) As Respuesta
        If Not TienePermisoUsuariosVigente() Then Return Respuesta.Fallo("No tiene permiso vigente para administrar usuarios o la sesión dejó de ser válida.")
        If id <= 0 Then Return Respuesta.Fallo("Seleccione un usuario válido.")
        If Sesion.UsuarioActual IsNot Nothing AndAlso Sesion.UsuarioActual.ID = id Then
            Return Respuesta.Fallo("No puede reactivar la cuenta con la que inició sesión.")
        End If
        If _repositorio.EsAdministrador(id) AndAlso Not EsAdministradorAutenticado() Then
            Return Respuesta.Fallo("Solo un administrador puede reactivar otra cuenta Administrador.")
        End If
        Return _repositorio.Activar(id)
    End Function

    Public Function Desactivar(id As Integer) As Respuesta
        If Not TienePermisoUsuariosVigente() Then Return Respuesta.Fallo("No tiene permiso vigente para administrar usuarios o la sesión dejó de ser válida.")

        If id <= 0 Then Return Respuesta.Fallo("Seleccione un usuario.")
        If Sesion.UsuarioActual IsNot Nothing AndAlso id = Sesion.UsuarioActual.ID Then
            Return Respuesta.Fallo("No puede desactivar el usuario con el que inició sesión.")
        End If
        If _repositorio.EsAdministrador(id) AndAlso Not EsAdministradorAutenticado() Then
            Return Respuesta.Fallo("Solo un administrador puede desactivar otra cuenta Administrador.")
        End If
        If _repositorio.EsAdministrador(id) AndAlso _repositorio.ContarAdministradoresActivos(id) = 0 Then
            Return Respuesta.Fallo("Debe quedar al menos un usuario administrador activo.")
        End If

        Return _repositorio.Desactivar(id)
    End Function


    ''' <summary>
    ''' Reautentica al administrador y ejecuta la eliminación segura como una
    ''' única operación de servicio. Ningún llamador puede omitir la clave
    ''' actual invocando directamente este método.
    ''' </summary>
    Public Function EliminarDefinitivamente(id As Integer, claveAdministrador As String) As Respuesta
        ' Revalidar la identidad y la matriz antes de autorizar una operación
        ' física. Puede haber transcurrido tiempo desde que se abrió el formulario.
        If Not Permisos.RevalidarSesion() OrElse
           Not Permisos.Puede("config.usuarios") OrElse
           Not Permisos.AccesoTotal OrElse
           Sesion.UsuarioActual Is Nothing OrElse
           Not Sesion.UsuarioActual.RolProtegido Then
            Return Respuesta.Fallo("La sesión no tiene autorización vigente para eliminar usuarios.")
        End If
        If id <= 0 Then Return Respuesta.Fallo("Seleccione un usuario.")
        If id = Sesion.UsuarioActual.ID Then
            Return Respuesta.Fallo("No puede eliminar la cuenta con la que inició sesión.")
        End If
        If String.IsNullOrEmpty(claveAdministrador) OrElse claveAdministrador.Length > 128 Then
            Return Respuesta.Fallo("Ingrese la clave actual del administrador.")
        End If

        Dim idAdministrador As Integer = Sesion.UsuarioActual.ID
        Try
            If Not _repositorio.VerificarClave(idAdministrador, claveAdministrador) Then
                Return Respuesta.Fallo("La clave del administrador no es correcta.")
            End If
        Catch ex As MySqlException When ManejoErroresMySql.EsConflictoTransitorio(ex)
            RegistroErrores.Escribir("Usuarios - reautenticación para eliminación - conflicto transitorio de base de datos", ex)
            Return Respuesta.Fallo("No se pudo verificar la clave por un conflicto de concurrencia o tiempo de espera. La eliminación no se ejecutó. Actualice la información y vuelva a intentarlo.")
        Catch ex As Exception
            RegistroErrores.Escribir("Usuarios - reautenticación para eliminación", ex)
            Return Respuesta.Fallo("No se pudo verificar la clave. La eliminación no se ejecutó.")
        End Try

        ' La reautenticación puede tardar y no congela los permisos. Volver a
        ' consultar la cuenta, el rol protegido y la matriz inmediatamente
        ' antes de invocar el procedimiento transaccional de eliminación.
        If Not Permisos.RevalidarSesion() OrElse
           Not Permisos.Puede("config.usuarios") OrElse
           Not Permisos.AccesoTotal OrElse
           Sesion.UsuarioActual Is Nothing OrElse
           Sesion.UsuarioActual.ID <> idAdministrador OrElse
           Not Sesion.UsuarioActual.RolProtegido Then
            Return Respuesta.Fallo("Los permisos administrativos cambiaron durante la operación. No se eliminó el usuario.")
        End If

        Return _repositorio.EliminarSiNoTieneHistorial(id)
    End Function

    Private Function ValidarDatos(usuario As String, nombreCompleto As String, clave As String,
                                  idRol As Integer) As String
        If String.IsNullOrWhiteSpace(usuario) Then Return "Indique el nombre de acceso."
        If Not PatronUsuario.IsMatch(usuario.Trim()) Then
            Return "El usuario debe tener entre 3 y 50 caracteres y solo letras, números, punto, guion o guion bajo."
        End If
        If String.IsNullOrWhiteSpace(nombreCompleto) Then Return "Indique el nombre completo."
        If nombreCompleto.Trim().Length > 150 Then Return "El nombre no puede superar 150 caracteres."
        Dim errorClave As String = SeguridadClave.ValidarClaveNuevaInicial(clave)
        If errorClave <> "" Then Return errorClave
        If idRol <= 0 Then Return "Seleccione un rol."

        Return ValidarRolActivo(idRol)
    End Function

    Private Function ValidarRolActivo(idRol As Integer) As String
        For Each fila As DataRow In _roles.RolesActivos().Rows
            If Convert.ToInt32(fila("ID")) = idRol Then Return ""
        Next
        Return "El rol seleccionado no existe o está desactivado."
    End Function

    ''' <summary>
    ''' Un rol protegido concede acceso total. Solo una sesión Administrador
    ''' vigente puede asignarlo; tener únicamente config.usuarios no basta.
    ''' </summary>
    Private Function ValidarAsignacionAdministrador(idRol As Integer) As String
        If Not EsRolProtegido(idRol) Then Return ""
        If Sesion.UsuarioActual Is Nothing OrElse
           Not Sesion.UsuarioActual.RolProtegido OrElse
           Not Permisos.AccesoTotal Then
            Return "Solo un administrador puede asignar el rol protegido Administrador."
        End If
        Return ""
    End Function

    ''' <summary>
    ''' Reautentica al administrador antes de una acción administrativa sensible.
    ''' La verificación comparte el contador y bloqueo de intentos del inicio de sesión.
    ''' </summary>
    Public Function VerificarClaveAdministrador(clave As String) As Boolean
        If Not Permisos.RevalidarSesion() OrElse
           Not Permisos.Puede("config.roles") OrElse
           Not Permisos.AccesoTotal OrElse
           Sesion.UsuarioActual Is Nothing OrElse
           Not Sesion.UsuarioActual.RolProtegido Then
            Return False
        End If

        If String.IsNullOrEmpty(clave) OrElse clave.Length > 128 Then Return False
        Return _repositorio.VerificarClave(Sesion.UsuarioActual.ID, clave)
    End Function

    Private Function EsAdministradorAutenticado() As Boolean
        Return Sesion.UsuarioActual IsNot Nothing AndAlso
               Sesion.UsuarioActual.RolProtegido AndAlso Permisos.AccesoTotal
    End Function

    Private Function EsRolProtegido(idRol As Integer) As Boolean
        Dim rol As DataTable = _roles.Obtener(idRol)
        If rol.Rows.Count = 0 Then Return False
        Return Convert.ToInt32(rol.Rows(0)("Protegido")) = 1
    End Function

End Class
