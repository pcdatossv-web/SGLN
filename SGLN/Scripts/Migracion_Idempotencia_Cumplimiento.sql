/* Idempotencia de altas LDA/FT y solicitudes ARCO.
   Ejecutar una sola vez en bases existentes:
   mysql -u root -p sgln_sv < Migracion_Idempotencia_Cumplimiento.sql
   No modifica filas históricas: las claves nuevas quedan NULL.
   Requiere privilegios ALTER y CREATE ROUTINE. */

DROP PROCEDURE IF EXISTS sp_MigrarIdempotenciaCumplimiento;
DELIMITER $$
CREATE PROCEDURE sp_MigrarIdempotenciaCumplimiento()
BEGIN
    DECLARE v_columna INT DEFAULT 0;
    DECLARE v_indice INT DEFAULT 0;
    DECLARE v_duplicados INT DEFAULT 0;

    SELECT COUNT(*) INTO v_columna FROM information_schema.COLUMNS
     WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Operaciones_LDAFT'
       AND COLUMN_NAME = 'Clave_Idempotencia';
    IF v_columna = 0 THEN
        ALTER TABLE Operaciones_LDAFT ADD COLUMN Clave_Idempotencia CHAR(36) NULL;
    END IF;
    SELECT COUNT(*) INTO v_duplicados FROM (
        SELECT Clave_Idempotencia FROM Operaciones_LDAFT
         WHERE Clave_Idempotencia IS NOT NULL
         GROUP BY Clave_Idempotencia HAVING COUNT(*) > 1
    ) d;
    IF v_duplicados > 0 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Claves duplicadas en Operaciones_LDAFT.';
    END IF;
    SELECT COUNT(*) INTO v_indice FROM information_schema.STATISTICS
     WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Operaciones_LDAFT'
       AND INDEX_NAME = 'UX_Operaciones_Clave_Idempotencia';
    IF v_indice = 0 THEN
        ALTER TABLE Operaciones_LDAFT ADD UNIQUE KEY UX_Operaciones_Clave_Idempotencia (Clave_Idempotencia);
    END IF;

    SELECT COUNT(*) INTO v_columna FROM information_schema.COLUMNS
     WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Solicitudes_ARCO'
       AND COLUMN_NAME = 'Clave_Idempotencia';
    IF v_columna = 0 THEN
        ALTER TABLE Solicitudes_ARCO ADD COLUMN Clave_Idempotencia CHAR(36) NULL;
    END IF;
    SELECT COUNT(*) INTO v_duplicados FROM (
        SELECT Clave_Idempotencia FROM Solicitudes_ARCO
         WHERE Clave_Idempotencia IS NOT NULL
         GROUP BY Clave_Idempotencia HAVING COUNT(*) > 1
    ) d;
    IF v_duplicados > 0 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Claves duplicadas en Solicitudes_ARCO.';
    END IF;
    SELECT COUNT(*) INTO v_indice FROM information_schema.STATISTICS
     WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Solicitudes_ARCO'
       AND INDEX_NAME = 'UX_ARCO_Clave_Idempotencia';
    IF v_indice = 0 THEN
        ALTER TABLE Solicitudes_ARCO ADD UNIQUE KEY UX_ARCO_Clave_Idempotencia (Clave_Idempotencia);
    END IF;
END$$
DELIMITER ;
CALL sp_MigrarIdempotenciaCumplimiento();
DROP PROCEDURE IF EXISTS sp_MigrarIdempotenciaCumplimiento;
