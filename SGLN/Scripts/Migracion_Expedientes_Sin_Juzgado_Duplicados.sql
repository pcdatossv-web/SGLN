/* ============================================================
   SGLN - Integridad de números de expediente sin juzgado
   Requiere MySQL 8.0.18+.

   Ejecutar en bases existentes que tengan la tabla Casos y el índice
   UX_Casos_Expediente anterior. No ejecutar en una base nueva cuyo
   Esquema_MySQL.sql ya incorpore ID_Juzgado_Unico.

   La migración:
   - Se detiene con SIGNAL si detecta colisiones históricas.
   - Añade una columna generada que convierte NULL en 0 para la clave.
   - Crea la nueva restricción única antes de retirar la anterior.
   - Puede reanudarse si falla después de crear la columna o el índice.

   Los IDs reales de Juzgados son positivos; 0 representa exclusivamente
   "sin juzgado asignado". No se eliminan ni modifican expedientes.
   ============================================================ */

-- PREVALIDACIÓN informativa: debe devolver cero filas.
SELECT
    Numero_Expediente,
    IFNULL(ID_Juzgado, 0) AS Juzgado_Clave,
    COUNT(*) AS Cantidad,
    GROUP_CONCAT(ID ORDER BY ID) AS IDs_Casos
FROM Casos
GROUP BY Numero_Expediente, IFNULL(ID_Juzgado, 0)
HAVING COUNT(*) > 1;

DROP PROCEDURE IF EXISTS sp_MigrarExpedientesSinJuzgadoDuplicados;
DELIMITER $$
CREATE PROCEDURE sp_MigrarExpedientesSinJuzgadoDuplicados()
BEGIN
    IF EXISTS (
        SELECT 1
        FROM Casos
        GROUP BY Numero_Expediente, IFNULL(ID_Juzgado, 0)
        HAVING COUNT(*) > 1
    ) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Migracion detenida: existen numeros de expediente duplicados para el mismo juzgado o sin juzgado. Corrija las colisiones conservando historial y referencias.';
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM information_schema.COLUMNS
        WHERE TABLE_SCHEMA = DATABASE()
          AND TABLE_NAME = 'Casos'
          AND COLUMN_NAME = 'ID_Juzgado_Unico'
    ) THEN
        ALTER TABLE Casos
            ADD COLUMN ID_Juzgado_Unico INT
                GENERATED ALWAYS AS (IFNULL(ID_Juzgado, 0)) STORED;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM information_schema.STATISTICS
        WHERE TABLE_SCHEMA = DATABASE()
          AND TABLE_NAME = 'Casos'
          AND INDEX_NAME = 'UX_Casos_Expediente_Sin_Nulos'
    ) THEN
        ALTER TABLE Casos
            ADD UNIQUE KEY UX_Casos_Expediente_Sin_Nulos
                (Numero_Expediente, ID_Juzgado_Unico);
    END IF;

    IF EXISTS (
        SELECT 1 FROM information_schema.STATISTICS
        WHERE TABLE_SCHEMA = DATABASE()
          AND TABLE_NAME = 'Casos'
          AND INDEX_NAME = 'UX_Casos_Expediente'
    ) THEN
        ALTER TABLE Casos
            DROP INDEX UX_Casos_Expediente;
    END IF;
END$$
DELIMITER ;

CALL sp_MigrarExpedientesSinJuzgadoDuplicados();
DROP PROCEDURE IF EXISTS sp_MigrarExpedientesSinJuzgadoDuplicados;
