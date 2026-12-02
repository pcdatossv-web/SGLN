/* SGLN - Migración puntual del permiso config.editar
   Ejecutar una sola vez (o reejecutar sin riesgo) en sgln_sv
   con una cuenta administradora de MySQL.

   No recrea tablas, no modifica usuarios ni expedientes y no altera
   otros permisos. Solo registra config.editar y lo asigna al rol
   Administrador protegido, si existe exactamente uno activo.
*/

USE sgln_sv;

START TRANSACTION;

INSERT INTO Permisos (Codigo, Modulo, Descripcion)
SELECT
    'config.editar',
    'Configuración',
    'Modificar parámetros de configuración'
FROM (
    SELECT COUNT(*) AS TotalAdministradores
    FROM Roles
    WHERE Protegido = 1 AND Activo = 1
) AS estado
WHERE estado.TotalAdministradores = 1
ON DUPLICATE KEY UPDATE
    Modulo = VALUES(Modulo),
    Descripcion = VALUES(Descripcion);

INSERT IGNORE INTO Rol_Permiso (ID_Rol, Codigo)
SELECT r.ID, 'config.editar'
FROM Roles AS r
WHERE r.Protegido = 1
  AND r.Activo = 1
  AND (
      SELECT COUNT(*)
      FROM Roles
      WHERE Protegido = 1 AND Activo = 1
  ) = 1;

COMMIT;

/* Verificación: debe devolver una fila con Administrador, Protegido=1
   y PermisoAsignado=config.editar. Si no devuelve esa combinación,
   no iniciar SGLN y revisar el resultado. */
SELECT
    p.Codigo,
    r.Nombre AS Rol,
    r.Protegido,
    rp.Codigo AS PermisoAsignado
FROM Permisos AS p
INNER JOIN Rol_Permiso AS rp
    ON rp.Codigo = p.Codigo
INNER JOIN Roles AS r
    ON r.ID = rp.ID_Rol
WHERE p.Codigo = 'config.editar'
  AND r.Protegido = 1
  AND r.Activo = 1;
