/* ============================================================
   SGLN - Integridad exclusiva de perfiles LDA/FT.
   Aplicar en bases existentes. Es aditiva: no actualiza ni elimina datos.
   Si existen perfiles sin titular o con ambos titulares, se detiene
   antes de alterar la tabla. Requiere MySQL 8.0.18+.
   ============================================================ */

DROP PROCEDURE IF EXISTS sp_MigrarIntegridadPerfilLDAFT;
DELIMITER $$

CREATE PROCEDURE sp_MigrarIntegridadPerfilLDAFT()
BEGIN
    IF EXISTS (
        SELECT 1
        FROM Perfil_LDAFT
        WHERE (ID_Cliente IS NULL AND ID_Entidad IS NULL)
           OR (ID_Cliente IS NOT NULL AND ID_Entidad IS NOT NULL)
    ) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Migracion detenida: hay perfiles LDA/FT sin titular o con cliente y entidad simultaneos. Corrija esos registros conservando su historial.';
    END IF;

    IF NOT EXISTS (
        SELECT 1
        FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS
        WHERE CONSTRAINT_SCHEMA = DATABASE()
          AND TABLE_NAME = 'Perfil_LDAFT'
          AND CONSTRAINT_NAME = 'CK_Perfil_Dueno_Exclusivo'
          AND CONSTRAINT_TYPE = 'CHECK'
    ) THEN
        ALTER TABLE Perfil_LDAFT
            ADD CONSTRAINT CK_Perfil_Dueno_Exclusivo
            CHECK (
                (ID_Cliente IS NOT NULL AND ID_Entidad IS NULL)
                OR
                (ID_Cliente IS NULL AND ID_Entidad IS NOT NULL)
            );
    END IF;
END$$

DELIMITER ;

CALL sp_MigrarIntegridadPerfilLDAFT();
DROP PROCEDURE IF EXISTS sp_MigrarIntegridadPerfilLDAFT;
