Imports System
Imports System.Collections.Generic
Imports System.Data
Imports System.Text.RegularExpressions

''' <summary>
''' Reglas de negocio de roles y permisos. Se pueden crear roles nuevos, pero
''' el rol protegido (Administrador) no se puede eliminar, desactivar ni
''' renombrar, y siempre conserva los permisos de Usuarios y Roles.
''' </summary>
Public Class ServicioRoles

    Private ReadOnly _repositorio As New RolRepositorio()

    ' Sin estos dos permisos el administrador no podría volver a entrar a
    ' mantener la seguridad del sistema.
    Private Shared ReadOnly PermisosObligatorios As String() = {"config.usuarios", "config.roles"}

    Public Function Listar() As DataTable
        If Not Permisos.TieneAcceso("config.roles") Then Return New DataTable()
        Return _repositorio.Listar()
    End Function

    Public Function Obtener(id As Integer) As DataTable
        If Not Permisos.TieneAcceso("config.roles") Then Return New DataTable()
        Return _repositorio.Obtener(id)
    End Function

    Public Function CatalogoPermisos() As DataTable
        If Not Permisos.TieneAcceso("config.roles") Then Return New DataTable()
        Return _repositorio.CatalogoPermisos()
    End Function

    Public Function PermisosDeRol(idRol As Integer) As List(Of String)
        If Not Permisos.TieneAcceso("config.roles") Then Return New List(Of String)()
        Dim lista As New List(Of String)()
        For Each fila As DataRow In _repositorio.PermisosDeRol(idRol).Rows
            lista.Add(Convert.ToString(fila("Codigo")))
        Next
        Return lista
    End Function

    Public Function Crear(nombre As String, descripcion As String, codigos As List(Of String)) As Respuesta
        If codigos Is Nothing Then
            Return Respuesta.Fallo("La lista de permisos no fue proporcionada. No se creó el rol.")
        End If
        If Not Permisos.TieneAcceso("config.roles") Then Return Respuesta.Fallo("No tiene permiso para administrar roles.")
        If Not EsAdministradorAutenticado() Then
            Return Respuesta.Fallo("Solo un administrador puede crear o modificar roles y sus permisos.")
        End If

        Dim errorNombre As String = ValidarNombre(nombre, 0)
        If errorNombre <> "" Then Return Respuesta.Fallo(errorNombre)

        If String.IsNullOrWhiteSpace(descripcion) Then
            Return Respuesta.Fallo("Indique una descripción breve del rol.")
        End If
        If descripcion.Trim().Length > 200 Then
            Return Respuesta.Fallo("La descripción no puede superar 200 caracteres.")
        End If

        Return _repositorio.Crear(nombre, descripcion.Trim(), NormalizarCodigos(codigos))
    End Function

    Public Function Actualizar(id As Integer, nombre As String, descripcion As String,
                               activo As Boolean, codigos As List(Of String),
                               Optional nombreEsperado As String = Nothing,
                               Optional descripcionEsperada As String = Nothing,
                               Optional activoEsperado As Boolean = True,
                               Optional permisosEsperados As List(Of String) = Nothing) As Respuesta
        If codigos Is Nothing Then
            Return Respuesta.Fallo("La lista de permisos no fue proporcionada. No se modificó el rol.")
        End If
        If Not Permisos.TieneAcceso("config.roles") Then Return Respuesta.Fallo("No tiene permiso para administrar roles.")
        If Not EsAdministradorAutenticado() Then
            Return Respuesta.Fallo("Solo un administrador puede crear o modificar roles y sus permisos.")
        End If
        If id <= 0 Then Return Respuesta.Fallo("Seleccione un rol.")
        If String.IsNullOrWhiteSpace(descripcion) Then
            Return Respuesta.Fallo("Indique una descripción breve del rol.")
        End If
        If descripcion.Trim().Length > 200 Then
            Return Respuesta.Fallo("La descripción no puede superar 200 caracteres.")
        End If

        Dim actual As DataTable = _repositorio.Obtener(id)
        If actual.Rows.Count = 0 Then Return Respuesta.Fallo("El rol ya no existe.")

        Dim fila As DataRow = actual.Rows(0)
        Dim protegido As Boolean = Convert.ToInt32(fila("Protegido")) = 1
        Dim nombreActual As String = Convert.ToString(fila("Nombre"))
        Dim codigosNormalizados As List(Of String) = NormalizarCodigos(codigos)

        If protegido Then
            ' El rol administrador solo puede cambiar su descripción y sus
            ' permisos; nunca el nombre, el estado ni los permisos mínimos.
            nombre = nombreActual
            activo = True

            For Each obligatorio As String In PermisosObligatorios
                If Not codigosNormalizados.Contains(obligatorio) Then
                    Return Respuesta.Fallo(
                        "El rol " & nombreActual & " no puede perder los permisos 'config.usuarios' ni 'config.roles'.")
                End If
            Next
        Else
            Dim errorNombre As String = ValidarNombre(nombre, id)
            If errorNombre <> "" Then Return Respuesta.Fallo(errorNombre)

            If Not activo AndAlso Convert.ToInt32(fila("Usuarios")) > 0 Then
                Return Respuesta.Fallo(
                    "No puede desactivar un rol con usuarios asignados. " &
                    "Cámbieles el rol primero.")
            End If
        End If

        Return _repositorio.Actualizar(
            id, nombre, descripcion.Trim(), activo, codigosNormalizados,
            nombreEsperado, descripcionEsperada, activoEsperado, permisosEsperados)
    End Function

    ''' <summary>
    ''' La eliminación de roles requiere reautenticación; la capa de servicio
    ''' no acepta como suficiente la confirmación visual del formulario.
    ''' </summary>
    Public Function Eliminar(id As Integer, claveAdministrador As String) As Respuesta
        If Not Permisos.RevalidarSesion() OrElse
           Not Permisos.Puede("config.roles") OrElse
           Not EsAdministradorAutenticado() Then
            Return Respuesta.Fallo("La sesión no tiene autorización vigente para eliminar roles.")
        End If
        If String.IsNullOrEmpty(claveAdministrador) OrElse claveAdministrador.Length > 128 Then
            Return Respuesta.Fallo("Ingrese la clave actual del administrador.")
        End If
        Dim servicioUsuarios As New ServicioUsuarios()
        If Not servicioUsuarios.VerificarClaveAdministrador(claveAdministrador) Then
            Return Respuesta.Fallo("No se pudo verificar la identidad del administrador. El rol no fue eliminado.")
        End If
        If Not Permisos.RevalidarSesion() OrElse
           Not Permisos.Puede("config.roles") OrElse
           Not EsAdministradorAutenticado() Then
            Return Respuesta.Fallo("Los permisos administrativos cambiaron durante la operación. El rol no fue eliminado.")
        End If
        Return EliminarInterno(id)
    End Function

    ''' <summary>
    ''' Compatibilidad segura: las llamadas antiguas sin reautenticación se
    ''' rechazan para impedir que otra ruta omita la comprobación de identidad.
    ''' </summary>
    Public Function Eliminar(id As Integer) As Respuesta
        Return Respuesta.Fallo("Para eliminar un rol debe confirmar la identidad del administrador.")
    End Function

    Private Function EliminarInterno(id As Integer) As Respuesta
        If Not EsAdministradorAutenticado() Then
            Return Respuesta.Fallo("Solo un administrador puede eliminar roles.")
        End If

        Dim actual As DataTable = _repositorio.Obtener(id)
        If actual.Rows.Count = 0 Then Return Respuesta.Fallo("El rol ya no existe.")

        If Convert.ToInt32(actual.Rows(0)("Protegido")) = 1 Then
            Return Respuesta.Fallo("El rol " & Convert.ToString(actual.Rows(0)("Nombre")) &
                                   " es el rol administrador del sistema y no se puede eliminar.")
        End If

        If Convert.ToInt32(actual.Rows(0)("Usuarios")) > 0 Then
            Return Respuesta.Fallo("El rol tiene usuarios asignados. Cámbieles el rol antes de eliminarlo.")
        End If

        Return _repositorio.Eliminar(id)
    End Function

    Private Function EsAdministradorAutenticado() As Boolean
        Return Sesion.UsuarioActual IsNot Nothing AndAlso
               Sesion.UsuarioActual.RolProtegido AndAlso Permisos.AccesoTotal
    End Function

    Private Function ValidarNombre(nombre As String, idExcluir As Integer) As String
        If String.IsNullOrWhiteSpace(nombre) Then Return "Indique el nombre del rol."
        If nombre.Trim().Length > 50 Then Return "El nombre del rol no puede superar 50 caracteres."

        Dim repetido As Integer = 0
        For Each fila As DataRow In _repositorio.Listar().Rows
            If Convert.ToInt32(fila("ID")) = idExcluir Then Continue For
            If String.Equals(Convert.ToString(fila("Nombre")).Trim(), nombre.Trim(), StringComparison.OrdinalIgnoreCase) Then
                repetido += 1
            End If
        Next

        If repetido > 0 Then Return "Ya existe un rol con ese nombre."
        Return ""
    End Function

    ''' <summary>
    ''' Descarta códigos que no existan en el catálogo para no dejar basura en
    ''' Rol_Permiso (la clave foránea lo impediría de todos modos).
    ''' </summary>
    Private Function NormalizarCodigos(codigos As List(Of String)) As List(Of String)
        ' Mantener los códigos canónicos del catálogo y eliminar duplicados
        ' aunque el llamador envíe diferencias de mayúsculas o espacios.
        Dim codigosValidos As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
        For Each fila As DataRow In _repositorio.CatalogoPermisos().Rows
            Dim codigoCatalogo As String = Convert.ToString(fila("Codigo")).Trim()
            If codigoCatalogo <> "" AndAlso Not codigosValidos.ContainsKey(codigoCatalogo) Then
                codigosValidos.Add(codigoCatalogo, codigoCatalogo)
            End If
        Next

        Dim resultado As New List(Of String)()
        Dim agregados As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        If codigos Is Nothing Then Return resultado

        For Each codigo As String In codigos
            If codigo Is Nothing Then Continue For
            Dim normalizado As String = codigo.Trim()
            If codigosValidos.ContainsKey(normalizado) AndAlso agregados.Add(normalizado) Then
                resultado.Add(codigosValidos(normalizado))
            End If
        Next
        Return resultado
    End Function

End Class
