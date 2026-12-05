Imports System
Imports System.Collections.Generic
Imports System.Data
Imports System.Drawing
Imports System.Windows.Forms

''' <summary>
''' Mantenimiento de roles y de su matriz de permisos. Se pueden crear roles
''' nuevos; el rol Administrador no se puede eliminar ni desactivar y debe
''' conservar los permisos de Usuarios y Roles.
''' </summary>
Public Class FrmRoles

    Private ReadOnly _servicio As New ServicioRoles()
    Private _idSeleccionado As Integer
    Private _nombreOriginal As String = Nothing
    Private _descripcionOriginal As String = Nothing
    Private _activoOriginal As Boolean
    Private _permisosOriginales As New List(Of String)()
    Private _esProtegido As Boolean
    Private _cargando As Boolean
    Private _catalogoDisponible As Boolean
    Private _permisosInicializados As Boolean
    Private _tablaRoles As DataTable

    Private Sub FrmRoles_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        If Not Permisos.Exigir("config.roles", Me) Then Return

        UtileriasUI.ConfigurarGrid(dgvRoles)
        txtBuscar.Clear()
        CargarCatalogoPermisos()
        ' La pantalla inicia en modo alta; no consultar los permisos del primer rol
        ' para limpiarlos inmediatamente después.
        CargarRoles(False)
        Nuevo()

        ' Nuevo() limpia el estado visual; restaurar cualquier error de carga
        ' para que el usuario no confunda un catálogo vacío con uno disponible.
        If Not _catalogoDisponible Then
            Mostrar("No se pudo cargar el catálogo de permisos. Verifique la conexión con la base de datos.", False)
        ElseIf dgvRoles.DataSource Is Nothing Then
            Mostrar("No se pudieron cargar los roles. Verifique la conexión con la base de datos.", False)
        End If

        _permisosInicializados = True
    End Sub

    Private Sub FrmRoles_Activated(sender As Object, e As EventArgs) Handles MyBase.Activated
        If Not _permisosInicializados OrElse IsDisposed Then Return

        If Not Permisos.RevalidarSesion() Then
            Sesion.CerrarSesionSolicitado = True
            Close()
            Return
        End If

        If Not Permisos.Puede("config.roles") Then
            MessageBox.Show(
                "Su rol ya no tiene permiso para administrar roles. El formulario se cerrará.",
                "Acceso actualizado", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Close()
            Return
        End If

        ' El permiso de consulta no implica autorización para modificar la matriz.
        ' Sincronizar la interfaz si la sesión perdió el rol Administrador.
        ActualizarEstadoAccionesRol()
    End Sub

    ''' <summary>
    ''' El CheckedListBox muestra "Módulo — Descripción (código)" y guarda el
    ''' código real en la columna Codigo.
    ''' </summary>
    Private Sub CargarCatalogoPermisos()
        Try
            Dim catalogo As DataTable = _servicio.CatalogoPermisos()
            Dim vista As New DataTable()
            vista.Columns.Add("Codigo", GetType(String))
            vista.Columns.Add("Texto", GetType(String))

            For Each fila As DataRow In catalogo.Rows
                Dim codigo As String = Convert.ToString(fila("Codigo"))
                Dim texto As String =
                    Convert.ToString(fila("Modulo")) & " — " &
                    Convert.ToString(fila("Descripcion")) & " (" & codigo & ")"
                vista.Rows.Add(codigo, texto)
            Next

            clbPermisos.DataSource = Nothing
            clbPermisos.DisplayMember = String.Empty
            clbPermisos.ValueMember = String.Empty

            ' Asignar primero el origen y después los miembros evita que
            ' CheckedListBox muestre System.Data.DataRowView como texto.
            clbPermisos.DataSource = vista
            clbPermisos.DisplayMember = "Texto"
            clbPermisos.ValueMember = "Codigo"
            clbPermisos.CheckOnClick = True
            _catalogoDisponible = True
        Catch ex As Exception
            clbPermisos.DataSource = Nothing
            _catalogoDisponible = False
            btnNuevo.Enabled = False
            btnGuardar.Enabled = False
            RegistroErrores.Escribir("Roles - catálogo de permisos", ex)
            Mostrar("No se pudo cargar el catálogo de permisos. Verifique la conexión con la base de datos.", False)
        End Try
    End Sub

    Private Sub CargarRoles(Optional cargarDetalleSeleccionado As Boolean = True)
        Dim errorCarga As Boolean = False
        Try
            _cargando = True
            _tablaRoles = _servicio.Listar()
            dgvRoles.DataSource = New DataView(_tablaRoles)
            If txtBuscar.TextLength > 0 Then txtBuscar_TextChanged(txtBuscar, EventArgs.Empty)

            If dgvRoles.Columns.Contains("ID") Then dgvRoles.Columns("ID").Visible = False

            Dim encabezados As New Dictionary(Of String, String) From {
                {"Nombre", "Rol"},
                {"Descripcion", "Descripción"},
                {"Activo", "Estado"},
                {"Protegido", "Protegido"},
                {"Usuarios", "Usuarios"},
                {"Permisos", "Permisos"}
            }

            For Each par As KeyValuePair(Of String, String) In encabezados
                If dgvRoles.Columns.Contains(par.Key) Then
                    dgvRoles.Columns(par.Key).HeaderText = par.Value
                    dgvRoles.Columns(par.Key).SortMode = DataGridViewColumnSortMode.Automatic
                End If
            Next

            If dgvRoles.Columns.Contains("Nombre") Then dgvRoles.Columns("Nombre").FillWeight = 75
            If dgvRoles.Columns.Contains("Descripcion") Then dgvRoles.Columns("Descripcion").FillWeight = 125
            If dgvRoles.Columns.Contains("Protegido") Then
                dgvRoles.Columns("Protegido").FillWeight = 55
                dgvRoles.Columns("Protegido").DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter
            End If
            If dgvRoles.Columns.Contains("Activo") Then
                dgvRoles.Columns("Activo").FillWeight = 55
                dgvRoles.Columns("Activo").DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter
            End If
            If dgvRoles.Columns.Contains("Usuarios") Then
                dgvRoles.Columns("Usuarios").FillWeight = 55
                dgvRoles.Columns("Usuarios").DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter
            End If
            If dgvRoles.Columns.Contains("Permisos") Then
                dgvRoles.Columns("Permisos").FillWeight = 55
                dgvRoles.Columns("Permisos").DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter
            End If
        Catch ex As Exception
            RegistroErrores.Escribir("Roles - listar", ex)
            Mostrar("No se pudieron cargar los roles. Verifique la conexión con la base de datos.", False)
            errorCarga = True
            _tablaRoles = Nothing
            dgvRoles.DataSource = Nothing
        Finally
            _cargando = False
            If cargarDetalleSeleccionado Then
                Dim actual As DataRow = UtileriasUI.FilaActual(dgvRoles)
                If actual Is Nothing Then
                    Nuevo()
                    If errorCarga Then
                        Mostrar("No se pudieron cargar los roles. Verifique la conexión con la base de datos.", False)
                    End If
                Else
                    dgvRoles_SelectionChanged(dgvRoles, EventArgs.Empty)
                End If
            End If
        End Try
    End Sub

    ''' <summary>
    ''' Diferencia visualmente los roles inactivos sin ocultarlos del catálogo.
    ''' Respeta los colores de selección para conservar la legibilidad del grid.
    ''' </summary>
    Private Sub dgvRoles_CellFormatting(sender As Object, e As DataGridViewCellFormattingEventArgs) Handles dgvRoles.CellFormatting
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Return

        Dim fila As DataGridViewRow = dgvRoles.Rows(e.RowIndex)
        Dim nombreColumna As String = dgvRoles.Columns(e.ColumnIndex).Name
        Dim seleccionada As Boolean = fila.Selected

        If nombreColumna = "Activo" OrElse nombreColumna = "Protegido" Then
            Dim valor As Object = fila.Cells(e.ColumnIndex).Value
            If valor Is Nothing OrElse valor Is DBNull.Value Then Return

            Dim estado As Boolean
            Try
                estado = Convert.ToBoolean(valor)
            Catch
                Return
            End Try

            ' Las columnas Boolean enlazadas pueden ser CheckBoxColumn.
            ' Conservar e.Value con su tipo original evita el error de conversión
            ' "el valor con formato de la celda tiene un tipo erróneo".
            If nombreColumna = "Activo" Then
                If Not seleccionada Then
                    e.CellStyle.ForeColor = If(estado, Color.DarkGreen, Color.Firebrick)
                    e.CellStyle.BackColor = If(estado, Color.Honeydew, Color.MistyRose)
                End If
            ElseIf Not seleccionada AndAlso estado Then
                e.CellStyle.ForeColor = Color.DarkSlateBlue
            End If

            e.CellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter
            Return
        End If

        If seleccionada OrElse Not dgvRoles.Columns.Contains("Activo") Then Return

        Dim valorActivo As Object = fila.Cells("Activo").Value
        If valorActivo Is Nothing OrElse valorActivo Is DBNull.Value Then Return

        Dim activoFila As Boolean
        Try
            activoFila = Convert.ToBoolean(valorActivo)
        Catch
            Return
        End Try

        If Not activoFila Then
            e.CellStyle.ForeColor = Color.DimGray
            e.CellStyle.BackColor = Color.FromArgb(245, 245, 245)
        End If
    End Sub
    ''' <summary>Filtra roles por nombre o descripción sin consultar MySQL por cada tecla.</summary>
    Private Sub txtBuscar_TextChanged(sender As Object, e As EventArgs) Handles txtBuscar.TextChanged
        If _tablaRoles Is Nothing Then Return

        Try
            Dim termino As String = EscaparFiltro(txtBuscar.Text.Trim())
            Dim vista As DataView = TryCast(dgvRoles.DataSource, DataView)
            If vista Is Nothing Then Return

            If termino.Length = 0 Then
                vista.RowFilter = String.Empty
            Else
                vista.RowFilter =
                    "Nombre LIKE '%" & termino & "%' OR " &
                    "Descripcion LIKE '%" & termino & "%'"
            End If
        Catch ex As Exception
            RegistroErrores.Escribir("Roles - filtro de búsqueda", ex)
            Mostrar("No se pudo aplicar el filtro. Revise el texto ingresado.", False)
        End Try
    End Sub

    Private Function EscaparFiltro(valor As String) As String
        Dim resultado As New System.Text.StringBuilder()
        For Each caracter As Char In If(valor, String.Empty)
            Select Case caracter
                Case "["c
                    resultado.Append("[[]")
                Case "]"c
                    resultado.Append("[]]")
                Case "%"c
                    resultado.Append("[%]")
                Case "*"c
                    resultado.Append("[*]")
                Case "'"c
                    resultado.Append("''")
                Case Else
                    resultado.Append(caracter)
            End Select
        Next
        Return resultado.ToString()
    End Function

    Private Sub dgvRoles_SelectionChanged(sender As Object, e As EventArgs) Handles dgvRoles.SelectionChanged
        If _cargando Then Return
        Try

            Dim fila As DataRow = UtileriasUI.FilaActual(dgvRoles)
            If fila Is Nothing Then
                Nuevo()
                Return
            End If

            _idSeleccionado = UtileriasUI.Entero(fila, "ID")
            _esProtegido = UtileriasUI.Booleano(fila, "Protegido")

            _nombreOriginal = UtileriasUI.Texto(fila, "Nombre")
            _descripcionOriginal = UtileriasUI.Texto(fila, "Descripcion")
            _activoOriginal = UtileriasUI.Booleano(fila, "Activo")
            txtNombre.Text = _nombreOriginal
            txtDescripcion.Text = _descripcionOriginal
            chkActivo.Checked = _activoOriginal

            ' El rol protegido solo admite cambios de descripción y permisos.
            txtNombre.ReadOnly = _esProtegido
            chkActivo.Enabled = Not _esProtegido
            btnEliminar.Enabled = Not _esProtegido

            _permisosOriginales = New List(Of String)(_servicio.PermisosDeRol(_idSeleccionado))
            MarcarPermisos(_permisosOriginales)
            ActualizarEstadoAccionesRol()
            Mostrar("", True)
        Catch ex As Exception
            Nuevo()
            RegistroErrores.Escribir("Roles - seleccionar", ex)
            Mostrar("No se pudieron cargar los permisos del rol. Verifique la conexión.", False)
        End Try
    End Sub

    Private Sub MarcarPermisos(codigos As List(Of String))
        Dim activos As New HashSet(Of String)(codigos, StringComparer.OrdinalIgnoreCase)

        For indice As Integer = 0 To clbPermisos.Items.Count - 1
            Dim vista As DataRowView = TryCast(clbPermisos.Items(indice), DataRowView)
            If vista Is Nothing Then Continue For

            Dim codigo As String = Convert.ToString(vista("Codigo"))
            clbPermisos.SetItemChecked(indice, activos.Contains(codigo))
        Next
    End Sub

    Private Function PermisosMarcados() As List(Of String)
        Dim codigos As New List(Of String)()

        For Each elemento As Object In clbPermisos.CheckedItems
            Dim vista As DataRowView = TryCast(elemento, DataRowView)
            If vista IsNot Nothing Then codigos.Add(Convert.ToString(vista("Codigo")))
        Next

        Return codigos
    End Function

    Private Sub btnNuevo_Click(sender As Object, e As EventArgs) Handles btnNuevo.Click
        Nuevo()
    End Sub

    Private Sub Nuevo()
        _idSeleccionado = 0
        _nombreOriginal = Nothing
        _descripcionOriginal = Nothing
        _activoOriginal = False
        _permisosOriginales = New List(Of String)()
        _esProtegido = False
        _cargando = True
        dgvRoles.ClearSelection()
        dgvRoles.CurrentCell = Nothing
        _cargando = False
        txtNombre.ReadOnly = False
        txtNombre.Clear()
        txtDescripcion.Clear()
        chkActivo.Checked = True
        chkActivo.Enabled = True
        btnEliminar.Enabled = False

        For indice As Integer = 0 To clbPermisos.Items.Count - 1
            clbPermisos.SetItemChecked(indice, False)
        Next

        ActualizarEstadoAccionesRol()
        Mostrar("", True)
        If txtNombre.Enabled Then txtNombre.Focus()
    End Sub

    Private Sub btnGuardar_Click(sender As Object, e As EventArgs) Handles btnGuardar.Click
        UtileriasUI.EjecutarUnaVez(btnGuardar, AddressOf GuardarRol)
    End Sub

    Private Sub GuardarRol()
        If Not _catalogoDisponible Then
            Mostrar("No se puede guardar: el catálogo de permisos no está disponible. Actualice el formulario e inténtelo de nuevo.", False)
            Return
        End If
        If Not Permisos.ExigirAccion("config.roles") Then Return
        Try

            Dim respuesta As Respuesta
            Dim codigosRol As List(Of String) = PermisosMarcados()

            If _idSeleccionado = 0 Then
                respuesta = _servicio.Crear(txtNombre.Text, txtDescripcion.Text, codigosRol)
            Else
                respuesta = _servicio.Actualizar(
                    _idSeleccionado, txtNombre.Text, txtDescripcion.Text, chkActivo.Checked, codigosRol,
                    _nombreOriginal, _descripcionOriginal, _activoOriginal,
                    New List(Of String)(_permisosOriginales))
            End If

            Mostrar(respuesta.Mensaje, respuesta.Exito)

            If respuesta.Exito Then
                CargarRoles()
                Nuevo()
            End If
        Catch ex As Exception
            RegistroErrores.Escribir("Roles - btnguardar", ex)
            Mostrar("No se pudo completar la operación. Verifique la conexión y vuelva a intentarlo.", False)
        End Try
    End Sub

    Private Sub btnEliminar_Click(sender As Object, e As EventArgs) Handles btnEliminar.Click
        UtileriasUI.EjecutarUnaVez(btnEliminar, AddressOf EliminarRol, Function() _idSeleccionado > 0 AndAlso Not _esProtegido)
    End Sub

    Private Sub EliminarRol()
        If Not Permisos.ExigirAccion("config.roles") Then Return
        Try

            If _idSeleccionado = 0 Then
                Mostrar("Seleccione el rol que desea eliminar.", False)
                Return
            End If

            If _esProtegido Then
                Mostrar("El rol Administrador es protegido y no se puede eliminar.", False)
                Return
            End If

            If Not UtileriasUI.Confirmar("¿Eliminar el rol '" & txtNombre.Text & "'? Esta acción no se puede deshacer.") Then Return

            ' La eliminación de un rol modifica la matriz de acceso del sistema.
            ' Exigir la clave actual evita que una sesión administrativa desatendida
            ' autorice por sí sola una operación irreversible.
            Dim claveAdministrador As String = Nothing
            Using dialogo As New FrmCapturaClave(
                False,
                "Confirmar identidad del administrador",
                "Ingrese su clave actual para autorizar la eliminación del rol:")
                If dialogo.ShowDialog(Me) <> DialogResult.OK Then Return
                claveAdministrador = dialogo.ClaveCapturada
            End Using

            Dim respuesta As Respuesta
            Try
                respuesta = _servicio.Eliminar(_idSeleccionado, claveAdministrador)
            Finally
                claveAdministrador = Nothing
            End Try
            Mostrar(respuesta.Mensaje, respuesta.Exito)

            If respuesta.Exito Then
                CargarRoles()
                Nuevo()
            End If
        Catch ex As Exception
            RegistroErrores.Escribir("Roles - btneliminar", ex)
            Mostrar("No se pudo completar la operación. Verifique la conexión y vuelva a intentarlo.", False)
        End Try
    End Sub

    ''' <summary>
    ''' La consulta de roles puede estar autorizada para un operador de solo lectura,
    ''' pero las modificaciones de la matriz son exclusivas del administrador.
    ''' La capa de servicio vuelve a validar cada operación.
    ''' </summary>
    Private Sub ActualizarEstadoAccionesRol()
        Dim puedeAdministrar As Boolean =
            Sesion.UsuarioActual IsNot Nothing AndAlso
            Sesion.UsuarioActual.RolProtegido AndAlso
            Permisos.AccesoTotal AndAlso
            Permisos.Puede("config.roles")

        Dim catalogoListo As Boolean = _catalogoDisponible
        btnNuevo.Enabled = puedeAdministrar AndAlso catalogoListo
        btnGuardar.Enabled = puedeAdministrar AndAlso catalogoListo
        btnEliminar.Enabled =
            puedeAdministrar AndAlso catalogoListo AndAlso
            _idSeleccionado > 0 AndAlso Not _esProtegido

        txtNombre.Enabled = puedeAdministrar AndAlso Not _esProtegido
        txtDescripcion.Enabled = puedeAdministrar
        chkActivo.Enabled = puedeAdministrar AndAlso
                            (_idSeleccionado = 0 OrElse Not _esProtegido)
        clbPermisos.Enabled = puedeAdministrar AndAlso catalogoListo
    End Sub

    Private Function EsAdministradorActual() As Boolean
        Return Sesion.UsuarioActual IsNot Nothing AndAlso
               Sesion.UsuarioActual.RolProtegido AndAlso
               Permisos.AccesoTotal
    End Function

    Private Sub Mostrar(mensaje As String, correcto As Boolean)
        lblMensaje.Text = mensaje
        lblMensaje.ForeColor = If(correcto, Color.FromArgb(0, 100, 0), Color.Firebrick)
    End Sub

End Class
