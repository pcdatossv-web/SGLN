Imports System
Imports System.Collections.Generic
Imports System.Data
Imports System.Reflection
Imports System.Text
Imports System.Text.RegularExpressions
Imports Microsoft.VisualBasic
Imports MySql.Data.MySqlClient

''' <summary>
''' Prepara la base MySQL al iniciar: verifica la conexión, instala el esquema
''' si la base está vacía (solo posible si el usuario tiene permisos DDL) y
''' siembra catálogos y configuración. La primera cuenta administradora se registra mediante el asistente inicial.
'''
''' En producción sgln_app tiene DML por tabla, sin alterar el catálogo de permisos;
''' por eso la instalación normal la hace un administrador con
''' Scripts\Instalacion_Servidor_MySQL.sql. Si el esquema no existe y el usuario
''' no puede crearlo, se detiene con un mensaje que indica qué ejecutar.
''' </summary>
Public Module InicializadorBD

    Private Const RecursoEsquema As String = "SGLN.Esquema_MySQL.sql"
    Public Sub AsegurarBaseDeDatos()
        VerificarConexion()
        If Not TablaExiste("Roles") Then InstalarEsquema()
        VerificarSeguridadInicial()
        SembrarDatosIniciales()
    End Sub

    Private Sub VerificarConexion()
        Try
            Using conexion As New MySqlConnection(ConexionBD.CadenaConexion)
                conexion.Open()
            End Using
        Catch ex As Exception
            RegistroErrores.Escribir("InicializadorBD.VerificarConexion", ex)
            Throw New InvalidOperationException(
                "No se pudo conectar a la base de datos. Verifique que el servicio MySQL esté iniciado, " &
                "que la base exista y que la configuración de conexión y TLS sea correcta.", ex)
        End Try
    End Sub

    Private Function TablaExiste(nombre As String) As Boolean
        ' En Windows MySQL guarda los nombres en minúsculas
        ' (lower_case_table_names = 1), por eso se compara sin distinguir mayúsculas.
        Dim total As Integer = EscalarEntero(
            "SELECT COUNT(*) FROM information_schema.tables " &
            "WHERE table_schema = DATABASE() AND LOWER(table_name) = LOWER(@tabla)",
            Sub(comando As MySqlCommand)
                Parametro(comando, "@tabla", nombre)
            End Sub)
        Return total > 0
    End Function

    ''' <summary>
    ''' Ejecuta el esquema embebido. Funciona cuando el usuario tiene permisos
    ''' DDL (equipo de desarrollo o base de pruebas). En producción se espera
    ''' que el esquema ya esté instalado por el administrador.
    ''' </summary>
    Private Sub InstalarEsquema()
        Try
            Dim guion As String = LeerRecurso(RecursoEsquema)
            For Each sentencia As String In DividirSentencias(guion)
                Ejecutar(sentencia, 180)
            Next
        Catch ex As MySqlException
            RegistroErrores.Escribir("InicializadorBD.InstalarEsquema", ex)
            Throw New InvalidOperationException(
                "La base de datos no tiene el esquema instalado o la cuenta de aplicación carece de permisos. " &
                "Un administrador debe ejecutar, una sola vez, los scripts " &
                "Instalacion_Servidor_MySQL.sql, Esquema_MySQL.sql y Triggers_MySQL.sql.", ex)
        End Try
    End Sub

    Private Function LeerRecurso(nombreRecurso As String) As String
        Dim ensamblado As Assembly = Assembly.GetExecutingAssembly()

        Dim recursos As String() = ensamblado.GetManifestResourceNames()
        If Array.IndexOf(recursos, nombreRecurso) < 0 Then
            nombreRecurso = Array.Find(
                recursos,
                Function(nombre As String) nombre.EndsWith("Esquema_MySQL.sql", StringComparison.OrdinalIgnoreCase))
        End If

        If String.IsNullOrWhiteSpace(nombreRecurso) Then
            Throw New InvalidOperationException("No se encontró el recurso embebido del esquema MySQL.")
        End If

        Using flujo As IO.Stream = ensamblado.GetManifestResourceStream(nombreRecurso)
            If flujo Is Nothing Then
                Throw New InvalidOperationException("No se encontró el recurso embebido: " & RecursoEsquema)
            End If
            Using lector As New IO.StreamReader(flujo, Encoding.UTF8)
                Return lector.ReadToEnd()
            End Using
        End Using
    End Function

    ''' <summary>
    ''' El conector ADO no entiende DELIMITER ni lotes grandes: se quitan los
    ''' comentarios y se ejecuta sentencia por sentencia. El esquema no contiene
    ''' procedimientos ni triggers (esos van en Triggers_MySQL.sql).
    ''' </summary>
    Private Function DividirSentencias(guion As String) As List(Of String)
        ' No se puede dividir con String.Split: el punto y coma también puede
        ' formar parte de literales SQL. Se reconocen cadenas, identificadores
        ' entre backticks y comentarios antes de aceptar un delimitador.
        Dim lista As New List(Of String)()
        If String.IsNullOrEmpty(guion) Then Return lista

        Dim sentencia As New StringBuilder()
        Dim enComillaSimple As Boolean = False
        Dim enComillaDoble As Boolean = False
        Dim enIdentificador As Boolean = False
        Dim enComentarioLinea As Boolean = False
        Dim enComentarioBloque As Boolean = False
        Dim indice As Integer = 0

        While indice < guion.Length
            Dim actual As Char = guion(indice)
            Dim siguiente As Char = If(indice + 1 < guion.Length, guion(indice + 1), ChrW(0))

            If enComentarioLinea Then
                If actual = ControlChars.Cr OrElse actual = ControlChars.Lf Then
                    enComentarioLinea = False
                    sentencia.Append(actual)
                End If
                indice += 1
                Continue While
            End If

            If enComentarioBloque Then
                If actual = "*"c AndAlso siguiente = "/"c Then
                    enComentarioBloque = False
                    indice += 2
                Else
                    If actual = ControlChars.Cr OrElse actual = ControlChars.Lf Then sentencia.Append(actual)
                    indice += 1
                End If
                Continue While
            End If

            If enComillaSimple OrElse enComillaDoble OrElse enIdentificador Then
                sentencia.Append(actual)

                If actual = Convert.ToChar(92) AndAlso indice + 1 < guion.Length Then
                    indice += 1
                    sentencia.Append(guion(indice))
                ElseIf enComillaSimple AndAlso actual = "'"c Then
                    If siguiente = "'"c Then
                        indice += 1
                        sentencia.Append(guion(indice))
                    Else
                        enComillaSimple = False
                    End If
                ElseIf enComillaDoble AndAlso actual = """"c Then
                    If siguiente = """"c Then
                        indice += 1
                        sentencia.Append(guion(indice))
                    Else
                        enComillaDoble = False
                    End If
                ElseIf enIdentificador AndAlso actual = "`"c Then
                    If siguiente = "`"c Then
                        indice += 1
                        sentencia.Append(guion(indice))
                    Else
                        enIdentificador = False
                    End If
                End If

                indice += 1
                Continue While
            End If

            If actual = "'"c Then
                enComillaSimple = True
                sentencia.Append(actual)
                indice += 1
                Continue While
            ElseIf actual = """"c Then
                enComillaDoble = True
                sentencia.Append(actual)
                indice += 1
                Continue While
            ElseIf actual = "`"c Then
                enIdentificador = True
                sentencia.Append(actual)
                indice += 1
                Continue While
            ElseIf actual = "/"c AndAlso siguiente = "*"c Then
                ' En SQL, un comentario de bloque separa tokens igual que un espacio.
                ' Evita convertir, por ejemplo, SELECT/*...*/1 en SELECT1.
                sentencia.Append(" "c)
                enComentarioBloque = True
                indice += 2
                Continue While
            ElseIf actual = "#"c OrElse
                   (actual = "-"c AndAlso siguiente = "-"c AndAlso
                    indice + 2 < guion.Length AndAlso
                    (Char.IsWhiteSpace(guion(indice + 2)) OrElse Char.IsControl(guion(indice + 2)))) Then
                enComentarioLinea = True
                indice += If(actual = "#"c, 1, 2)
                Continue While
            ElseIf actual = ";"c Then
                If Not String.IsNullOrWhiteSpace(sentencia.ToString()) Then
                    lista.Add(sentencia.ToString().Trim())
                End If
                sentencia.Clear()
                indice += 1
                Continue While
            End If

            sentencia.Append(actual)
            indice += 1
        End While

        If enComillaSimple OrElse enComillaDoble OrElse enIdentificador OrElse enComentarioBloque Then
            Throw New InvalidOperationException("El esquema SQL contiene una cadena, identificador o comentario sin cerrar.")
        End If

        If Not String.IsNullOrWhiteSpace(sentencia.ToString()) Then
            lista.Add(sentencia.ToString().Trim())
        End If

        Return lista
    End Function

    ''' <summary>
    ''' Sin un rol administrador protegido el sistema podría quedar sin acceso
    ''' total. Se detiene con un mensaje claro en lugar de arrancar a medias.
    ''' </summary>
    Private Sub VerificarSeguridadInicial()
        If EscalarEntero("SELECT COUNT(*) FROM Roles WHERE Protegido = 1") = 0 Then
            Throw New InvalidOperationException(
                "No existe un rol administrador protegido. Ejecute Scripts\Esquema_MySQL.sql " &
                "con un usuario administrador para restaurar los roles y permisos base.")
        End If

        If EscalarEntero("SELECT COUNT(*) FROM Permisos") = 0 Then
            Throw New InvalidOperationException(
                "El catálogo de permisos está vacío. Ejecute Scripts\Esquema_MySQL.sql " &
                "con un usuario administrador.")
        End If

        If EscalarEntero("SELECT COUNT(*) FROM Permisos WHERE Codigo = 'config.editar'") = 0 OrElse
           EscalarEntero(
               "SELECT COUNT(*) FROM Rol_Permiso rp " &
               "INNER JOIN Roles r ON r.ID = rp.ID_Rol " &
               "WHERE r.Protegido = 1 AND rp.Codigo = 'config.editar'") = 0 Then
            Throw New InvalidOperationException(
                "Falta el permiso config.editar o no está asignado al Administrador. " &
                "Un administrador debe ejecutar Scripts\Migracion_Permiso_Config_Editar.sql.")
        End If

        If Not TablaExiste("Intentos_Acceso") Then
            Throw New InvalidOperationException(
                "Falta la tabla de protección contra intentos de acceso. " &
                "Un administrador debe ejecutar Scripts\Migracion_Seguridad_Acceso.sql con permisos DDL.")
        End If

        If EscalarEntero(
            "SELECT COUNT(*) FROM information_schema.routines " &
            "WHERE routine_schema = DATABASE() AND routine_name = 'sp_EliminarUsuarioSeguro' " &
            "AND routine_type = 'PROCEDURE' AND security_type = 'DEFINER'") = 0 Then
            Throw New InvalidOperationException(
                "Falta el procedimiento de eliminación segura de usuarios o la cuenta de aplicación no tiene EXECUTE. " &
                "Un administrador debe volver a ejecutar Scripts\Triggers_MySQL.sql y Scripts\Privilegios_Minimos.sql.")
        End If

        ' La existencia del procedimiento no basta: el script de seguridad
        ' instala también los triggers que protegen roles, administradores y
        ' la bitácora ante operaciones SQL directas. Si una instalación se
        ' interrumpió a mitad del script, no permitir iniciar con candados parciales.
        If EscalarEntero(
            "SELECT COUNT(*) FROM information_schema.triggers " &
            "WHERE trigger_schema = DATABASE() AND trigger_name IN (" &
            "'trg_roles_protegido_bi','trg_roles_protegido_bu','trg_roles_protegido_bd'," &
            "'trg_usuarios_admin_bu','trg_usuarios_admin_bd','trg_usuarios_rol_activo_bi'," &
            "'trg_rol_permiso_admin_bi','trg_rol_permiso_admin_bu','trg_rol_permiso_admin_bd'," &
            "'trg_audit_log_no_update','trg_audit_log_no_delete')") <> 11 Then
            Throw New InvalidOperationException(
                "La protección de integridad de MySQL está incompleta: faltan triggers de seguridad. " &
                "Un administrador debe volver a ejecutar Scripts\Triggers_MySQL.sql y después Scripts\Privilegios_Minimos.sql.")
        End If
    End Sub

    Private Sub SembrarDatosIniciales()
        ' Serializa el sembrado entre instancias. Las operaciones de catálogo
        ' usan conexiones propias, por lo que el bloqueo se mantiene en esta
        ' conexión durante toda la secuencia.
        Using conexion As New MySqlConnection(ConexionBD.CadenaConexion)
            conexion.Open()
            Dim bloqueoAdquirido As Boolean = False
            Try
                Using comando As New MySqlCommand(
                    "SELECT GET_LOCK(CONCAT('SGLN_SEMILLA_', LEFT(SHA2(DATABASE(), 256), 48)), 30)", conexion)
                    bloqueoAdquirido = Convert.ToInt32(comando.ExecuteScalar()) = 1
                End Using
                If Not bloqueoAdquirido Then
                    Throw New InvalidOperationException("No se pudo asegurar el sembrado de catálogos. Intente iniciar nuevamente.")
                End If

                SembrarConfiguracion()
                SembrarFeriados()
                SembrarJuzgados()
                SembrarTiposActuacion()
                SembrarPlantillas()
            Finally
                If bloqueoAdquirido Then
                    Try
                        Using comando As New MySqlCommand(
                            "SELECT RELEASE_LOCK(CONCAT('SGLN_SEMILLA_', LEFT(SHA2(DATABASE(), 256), 48)))", conexion)
                            comando.ExecuteScalar()
                        End Using
                    Catch
                        ' Al cerrar la conexión MySQL libera automáticamente el bloqueo.
                    End Try
                End If
            End Try
        End Using
    End Sub

    Public Function HayUsuarios() As Boolean
        Return EscalarEntero("SELECT COUNT(*) FROM Usuarios") > 0
    End Function

    ''' <summary>Alta protegida del primer administrador; evita carreras entre estaciones.</summary>
    Public Sub CrearAdministradorInicial(usuario As String, nombreCompleto As String, clave As String)
        usuario = If(usuario, "").Trim()
        nombreCompleto = If(nombreCompleto, "").Trim()
        If usuario.Length < 3 OrElse usuario.Length > 50 OrElse Not Regex.IsMatch(usuario, "^[A-Za-z0-9._-]+$") Then
            Throw New InvalidOperationException("El usuario debe tener entre 3 y 50 caracteres y usar solo letras, números, punto, guion o guion bajo.")
        End If
        If nombreCompleto.Length = 0 OrElse nombreCompleto.Length > 150 Then
            Throw New InvalidOperationException("Ingrese el nombre completo (máximo 150 caracteres).")
        End If
        Dim errorClave As String = SeguridadClave.ValidarClaveNuevaInicial(clave)
        If errorClave <> "" Then Throw New InvalidOperationException(errorClave)

        Using conexion As New MySqlConnection(ConexionBD.CadenaConexion)
            conexion.Open()
            Dim bloqueo As Boolean = False
            Try
                Using cmd As New MySqlCommand("SELECT GET_LOCK('SGLN_BOOTSTRAP_ADMIN', 15)", conexion)
                    bloqueo = Convert.ToInt32(cmd.ExecuteScalar()) = 1
                End Using
                If Not bloqueo Then Throw New InvalidOperationException("No se pudo bloquear la creación inicial. Intente nuevamente.")

                Using transaccion As MySqlTransaction = conexion.BeginTransaction(IsolationLevel.Serializable)
                    Try
                        Using cmd As New MySqlCommand("SELECT COUNT(*) FROM Usuarios", conexion, transaccion)
                            If Convert.ToInt32(cmd.ExecuteScalar()) > 0 Then
                                Throw New InvalidOperationException("Ya existe al menos un usuario. La creación inicial quedó deshabilitada.")
                            End If
                        End Using

                        Dim idRol As Integer
                        Using cmd As New MySqlCommand(
                            "SELECT r.ID FROM Roles r WHERE r.Protegido = 1 AND r.Activo = 1 " &
                            "AND EXISTS (SELECT 1 FROM Rol_Permiso rp WHERE rp.ID_Rol = r.ID) LIMIT 1", conexion, transaccion)
                            Dim valor As Object = cmd.ExecuteScalar()
                            If valor Is Nothing OrElse valor Is DBNull.Value Then
                                Throw New InvalidOperationException("No existe un rol administrador protegido con permisos. Revise Esquema_MySQL.sql.")
                            End If
                            idRol = Convert.ToInt32(valor)
                        End Using

                        Dim credencial As SalHash = SeguridadClave.CrearHash(clave)
                        Dim nuevoId As Integer
                        Using cmd As New MySqlCommand(
                            "INSERT INTO Usuarios (Usuario, Nombre_Completo, Clave_Hash, Clave_Salt, ID_Rol, Activo) " &
                            "VALUES (@usuario, @nombre, @hash, @salt, @rol, 1)", conexion, transaccion)
                            cmd.Parameters.AddWithValue("@usuario", usuario)
                            cmd.Parameters.AddWithValue("@nombre", nombreCompleto)
                            cmd.Parameters.AddWithValue("@hash", credencial.Hash)
                            cmd.Parameters.AddWithValue("@salt", credencial.Salt)
                            cmd.Parameters.AddWithValue("@rol", idRol)
                            cmd.ExecuteNonQuery()
                            nuevoId = CInt(cmd.LastInsertedId)
                        End Using

                        Using cmd As New MySqlCommand(
                            "INSERT INTO Audit_Log (Usuario, Accion, Tabla_Afectada, ID_Registro, Detalle) " &
                            "VALUES (@usuario, 'CREAR', 'Usuarios', @id, 'Creación del primer administrador')", conexion, transaccion)
                            cmd.Parameters.AddWithValue("@usuario", usuario)
                            cmd.Parameters.AddWithValue("@id", nuevoId)
                            cmd.ExecuteNonQuery()
                        End Using
                        transaccion.Commit()
                    Catch
                        Try
                            transaccion.Rollback()
                        Catch
                        End Try
                        Throw
                    End Try
                End Using
            Finally
                If bloqueo Then
                    Using cmd As New MySqlCommand("SELECT RELEASE_LOCK('SGLN_BOOTSTRAP_ADMIN')", conexion)
                        cmd.ExecuteScalar()
                    End Using
                End If
            End Try
        End Using
    End Sub

    Private Sub SembrarConfiguracion()
        SembrarConfig("Nombre_Bufete", "Bufete Legal y Notarial")
        SembrarConfig("Umbral_Efectivo", "10000")
        SembrarConfig("Carpeta_Documentos", "Documentos")
        SembrarConfig("Carpeta_Respaldos", "Respaldos")
        SembrarConfig("Protocolo_Dias_Entrega", "15")
        SembrarConfig("LDA_Analisis_Dias", "5")
        SembrarConfig("LDA_Reporte_Dias", "15")
        SembrarConfig("ARCO_Dias_Respuesta", "10")
        SembrarConfig("ARCO_Dias_Prorroga", "5")
        SembrarConfig("Version_Esquema", "2.0")
    End Sub

    Private Sub SembrarConfig(clave As String, valor As String)
        Ejecutar(
            "INSERT IGNORE INTO Configuracion (Clave, Valor) VALUES (@clave, @valor)",
            Sub(comando As MySqlCommand)
                Parametro(comando, "@clave", clave)
                Parametro(comando, "@valor", valor)
            End Sub)
    End Sub

    Private Sub SembrarFeriados()
        ' El calendario legal fijo se mantiene y Semana Santa se calcula
        ' mediante el algoritmo gregoriano. Todos los años se insertan en
        ' una sola sentencia para evitar cientos de conexiones al iniciar.
        Dim feriados As New List(Of KeyValuePair(Of Date, String))()

        For anio As Integer = 2025 To 2100
            feriados.Add(New KeyValuePair(Of Date, String)(New Date(anio, 1, 1), "Año Nuevo"))
            feriados.Add(New KeyValuePair(Of Date, String)(New Date(anio, 5, 1), "Día del Trabajo"))
            feriados.Add(New KeyValuePair(Of Date, String)(New Date(anio, 8, 6), "Día del Divino Salvador del Mundo"))
            feriados.Add(New KeyValuePair(Of Date, String)(New Date(anio, 9, 15), "Día de la Independencia"))
            feriados.Add(New KeyValuePair(Of Date, String)(New Date(anio, 11, 2), "Día de los Difuntos"))
            feriados.Add(New KeyValuePair(Of Date, String)(New Date(anio, 12, 25), "Navidad"))

            Dim domingoPascua As Date = CalcularDomingoPascua(anio)
            feriados.Add(New KeyValuePair(Of Date, String)(domingoPascua.AddDays(-3), "Jueves Santo"))
            feriados.Add(New KeyValuePair(Of Date, String)(domingoPascua.AddDays(-2), "Viernes Santo"))
            feriados.Add(New KeyValuePair(Of Date, String)(domingoPascua.AddDays(-1), "Sábado Santo"))
        Next

        Dim consulta As New StringBuilder(
            "INSERT IGNORE INTO Feriados (Fecha, Descripcion) VALUES ")
        For indice As Integer = 0 To feriados.Count - 1
            If indice > 0 Then consulta.Append(",")
            consulta.Append("(@fecha").Append(indice).Append(",@descripcion").Append(indice).Append(")")
        Next

        Ejecutar(consulta.ToString(),
            Sub(comando As MySqlCommand)
                For indice As Integer = 0 To feriados.Count - 1
                    Parametro(comando, "@fecha" & indice.ToString(), feriados(indice).Key)
                    Parametro(comando, "@descripcion" & indice.ToString(), feriados(indice).Value)
                Next
            End Sub)
    End Sub

    ''' <summary>
    ''' Calcula el Domingo de Pascua en el calendario gregoriano
    ''' (algoritmo de Meeus/Jones/Butcher).
    ''' </summary>
    Private Function CalcularDomingoPascua(anio As Integer) As Date
        Dim a As Integer = anio Mod 19
        Dim b As Integer = anio \ 100
        Dim c As Integer = anio Mod 100
        Dim d As Integer = b \ 4
        Dim e As Integer = b Mod 4
        Dim f As Integer = (b + 8) \ 25
        Dim g As Integer = (b - f + 1) \ 3
        Dim h As Integer = (19 * a + b - d - g + 15) Mod 30
        Dim i As Integer = c \ 4
        Dim k As Integer = c Mod 4
        Dim l As Integer = (32 + 2 * e + 2 * i - h - k) Mod 7
        Dim m As Integer = (a + 11 * h + 22 * l) \ 451
        Dim mes As Integer = (h + l - 7 * m + 114) \ 31
        Dim dia As Integer = ((h + l - 7 * m + 114) Mod 31) + 1
        Return New Date(anio, mes, dia)
    End Function

    Private Sub SembrarJuzgados()
        Dim datos As String()() = {
            New String() {"Juzgado Primero de lo Civil de San Salvador", "Civil", "San Salvador"},
            New String() {"Juzgado Segundo de lo Civil de San Salvador", "Civil", "San Salvador"},
            New String() {"Juzgado Primero de lo Penal de San Salvador", "Penal", "San Salvador"},
            New String() {"Juzgado de lo Laboral de San Salvador", "Laboral", "San Salvador"},
            New String() {"Juzgado de Familia de San Salvador", "Familia", "San Salvador"},
            New String() {"Cámara Primera de lo Civil de la Primera Sección de Occidente", "Civil", "Santa Ana"}
        }

        For Each fila As String() In datos
            Ejecutar(
                "INSERT INTO Juzgados (Nombre, Materia, Distrito, Activo) " &
                "SELECT @nombre, @materia, @distrito, 1 WHERE NOT EXISTS (" &
                "SELECT 1 FROM Juzgados WHERE Nombre = @nombre AND Materia = @materia AND Distrito <=> @distrito)",
                Sub(comando As MySqlCommand)
                    Parametro(comando, "@nombre", fila(0))
                    Parametro(comando, "@materia", fila(1))
                    Parametro(comando, "@distrito", fila(2))
                End Sub)
        Next
    End Sub

    Private Sub SembrarTiposActuacion()
        Dim datos As Object()() = {
            New Object() {"Contestación de demanda", 15, "Civil"},
            New Object() {"Apelación de sentencia", 10, "Civil"},
            New Object() {"Recurso de revocatoria", 3, "Civil"},
            New Object() {"Recurso de nulidad", 5, "Civil"},
            New Object() {"Incidente", 5, "Civil"},
            New Object() {"Otro (verificar plazo legal)", 5, "General"}
        }

        For Each fila As Object() In datos
            Ejecutar(
                "INSERT INTO Tipos_Actuacion (Nombre, Plazo_Dias_Default, Materia, Activo) " &
                "SELECT @nombre, @plazo, @materia, 1 WHERE NOT EXISTS (" &
                "SELECT 1 FROM Tipos_Actuacion WHERE Nombre = @nombre AND Materia <=> @materia)",
                Sub(comando As MySqlCommand)
                    Parametro(comando, "@nombre", fila(0))
                    Parametro(comando, "@plazo", fila(1))
                    Parametro(comando, "@materia", fila(2))
                End Sub)
        Next
    End Sub

    Private Sub SembrarPlantillas()
        Dim nombres As String() = {"Compraventa de Vehículo", "Poder General", "Constitución de Sociedad"}
        For Each nombre As String In nombres
            Ejecutar(
                "INSERT INTO Plantillas_Documentos (Nombre, Tipo, Ruta_Plantilla, Activa) " &
                "SELECT @nombre, 'Escritura', NULL, 1 WHERE NOT EXISTS (" &
                "SELECT 1 FROM Plantillas_Documentos WHERE Nombre = @nombre AND Tipo = 'Escritura')",
                Sub(comando As MySqlCommand)
                    Parametro(comando, "@nombre", nombre)
                End Sub)
        Next
    End Sub

    Private Function EscalarEntero(consulta As String,
                                   Optional parametros As Action(Of MySqlCommand) = Nothing) As Integer
        Using conexion As New MySqlConnection(ConexionBD.CadenaConexion)
            conexion.Open()
            Using comando As New MySqlCommand(consulta, conexion)
                If parametros IsNot Nothing Then parametros(comando)
                Return Convert.ToInt32(comando.ExecuteScalar())
            End Using
        End Using
    End Function

    Private Sub Ejecutar(consulta As String, Optional tiempoEspera As Integer = 60,
                         Optional parametros As Action(Of MySqlCommand) = Nothing)
        Using conexion As New MySqlConnection(ConexionBD.CadenaConexion)
            conexion.Open()
            Using comando As New MySqlCommand(consulta, conexion)
                comando.CommandTimeout = tiempoEspera
                If parametros IsNot Nothing Then parametros(comando)
                comando.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    ''' <summary>
    ''' Sobrecarga para las llamadas que solo pasan parámetros. Sin ella, VB
    ''' intenta convertir la lambda en el tiempo de espera (Integer).
    ''' </summary>
    Private Sub Ejecutar(consulta As String, parametros As Action(Of MySqlCommand))
        Ejecutar(consulta, 60, parametros)
    End Sub

    ''' <summary>
    ''' Los helpers de parámetros viven en RepositorioBase (clase). El
    ''' inicializador es un módulo, así que repite el alta de parámetros con
    ''' el mismo criterio de tipos.
    ''' </summary>
    Private Sub Parametro(comando As MySqlCommand, nombre As String, valor As Object)
        Dim tipo As MySqlDbType = MySqlDbType.VarString
        Dim contenido As Object = valor

        If valor Is Nothing Then
            contenido = DBNull.Value
        ElseIf TypeOf valor Is Boolean Then
            tipo = MySqlDbType.Byte
            contenido = If(DirectCast(valor, Boolean), 1, 0)
        ElseIf TypeOf valor Is Integer Then
            tipo = MySqlDbType.Int32
        ElseIf TypeOf valor Is Decimal Then
            tipo = MySqlDbType.Decimal
        ElseIf TypeOf valor Is Date Then
            tipo = MySqlDbType.DateTime
        End If

        comando.Parameters.Add(New MySqlParameter(nombre, tipo) With {.Value = contenido})
    End Sub

End Module
