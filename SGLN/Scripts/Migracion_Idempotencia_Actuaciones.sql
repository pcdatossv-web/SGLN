/* ============================================================
   Idempotencia de altas de actuaciones procesales.
   Ejecutar una sola vez en bases existentes:
     mysql -u root -p sgln_sv < Migracion_Idempotencia_Actuaciones.sql

   No modifica actuaciones históricas: la clave nueva es NULL para ellas.
   Las altas nuevas reciben un UUID y quedan protegidas por índice único.
   Requiere privilegios ALTER y CREATE ROUTINE.
   ============================================================ */

DROP PROCEDURE IF EXISTS sp_MigrarIdempotenciaActuaciones;
DELIMITER $$

CREATE PROCEDURE sp_MigrarIdempotenciaActuaciones()
BEGIN
    DECLARE v_columna INT DEFAULT 0;
    DECLARE v_indice INT DEFAULT 0;
    DECLARE v_duplicados INT DEFAULT 0;

    SELECT COUNT(*) INTO v_columna
      FROM information_schema.COLUMNS
     WHERE TABLE_SCHEMA = DATABASE()
       AND TABLE_NAME = 'Actuaciones_Procesales'
       AND COLUMN_NAME = 'Clave_Idempotencia';

    IF v_columna = 0 THEN
        ALTER TABLE Actuaciones_Procesales
            ADD COLUMN Clave_Idempotencia CHAR(36) NULL;
    END IF;

    SELECT COUNT(*) INTO v_duplicados
      FROM (
            SELECT Clave_Idempotencia
              FROM Actuaciones_Procesales
             WHERE Clave_Idempotencia IS NOT NULL
             GROUP BY Clave_Idempotencia
            HAVING COUNT(*) > 1
      ) AS duplicados;

    IF v_duplicados > 0 THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Hay claves de idempotencia duplicadas; revise los registros antes de crear el índice.';
    END IF;

    SELECT COUNT(*) INTO v_indice
      FROM information_schema.STATISTICS
     WHERE TABLE_SCHEMA = DATABASE()
       AND TABLE_NAME = 'Actuaciones_Procesales'
       AND INDEX_NAME = 'UX_Actuaciones_Clave_Idempotencia';

    IF v_indice = 0 THEN
        ALTER TABLE Actuaciones_Procesales
            ADD UNIQUE KEY UX_Actuaciones_Clave_Idempotencia (Clave_Idempotencia);
    END IF;
END$$

DELIMITER ;

CALL sp_MigrarIdempotenciaActuaciones();
DROP PROCEDURE IF EXISTS sp_MigrarIdempotenciaActuaciones;
