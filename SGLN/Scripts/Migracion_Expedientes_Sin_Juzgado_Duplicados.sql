/* ============================================================
   SGLN - Integridad de números de expediente sin juzgado
   Requiere MySQL 8.0.18+.

   Ejecutar UNA SOLA VEZ en bases existentes que ya tengan la tabla
   Casos y el índice UX_Casos_Expediente anterior.

   IMPORTANTE:
   1. Revisar primero el resultado de la consulta de duplicados.
   2. Si devuelve filas, detenerse y resolver manualmente cada colisión
      conservando el historial y las referencias de cada caso.
   3. No eliminar expedientes para hacer pasar la migración.
   4. Ejecutar después los ALTER TABLE en el orden indicado.

   La columna generada convierte ID_Juzgado NULL en 0 únicamente para
   la clave única. Los IDs reales de Juzgados son positivos; el valor 0
   representa exclusivamente "sin juzgado asignado".
   ============================================================ */

-- PREVALIDACIÓN: debe devolver cero filas antes de continuar.
SELECT
    Numero_Expediente,
    IFNULL(ID_Juzgado, 0) AS Juzgado_Clave,
    COUNT(*) AS Cantidad,
    GROUP_CONCAT(ID ORDER BY ID) AS IDs_Casos
FROM Casos
GROUP BY Numero_Expediente, IFNULL(ID_Juzgado, 0)
HAVING COUNT(*) > 1;

-- Agrega una clave no nula equivalente para el juzgado.
ALTER TABLE Casos
    ADD COLUMN ID_Juzgado_Unico INT
        GENERATED ALWAYS AS (IFNULL(ID_Juzgado, 0)) STORED;

-- Crea la restricción nueva antes de retirar la anterior.
ALTER TABLE Casos
    ADD UNIQUE KEY UX_Casos_Expediente_Sin_Nulos
        (Numero_Expediente, ID_Juzgado_Unico);

-- La nueva clave ya protege tanto IDs de juzgado como valores NULL.
ALTER TABLE Casos
    DROP INDEX UX_Casos_Expediente;
