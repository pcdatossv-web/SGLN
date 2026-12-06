/* SGLN - contenido versionado de instrumentos notariales.
   Ejecutar como administrador MySQL con sgln_sv seleccionado.
   Aditiva, no modifica instrumentos ni documentos existentes. Puede repetirse. */

CREATE TABLE IF NOT EXISTS Contenido_Instrumento_Versiones (
    ID                  BIGINT NOT NULL AUTO_INCREMENT,
    ID_Instrumento      INT NOT NULL,
    Numero_Version      INT NOT NULL,
    Contenido           LONGTEXT NOT NULL,
    Hash_SHA256         CHAR(64) NOT NULL,
    Fecha_Creacion      DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    Usuario             VARCHAR(50) NULL,
    PRIMARY KEY (ID),
    UNIQUE KEY UQ_Contenido_Instrumento_Version (ID_Instrumento, Numero_Version),
    KEY IX_Contenido_Instrumento_Fecha (ID_Instrumento, Fecha_Creacion, ID),
    CONSTRAINT FK_Contenido_Version_Instrumento
        FOREIGN KEY (ID_Instrumento) REFERENCES Instrumentos(ID)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
