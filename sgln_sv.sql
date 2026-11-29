CREATE DATABASE  IF NOT EXISTS `sgln_sv` /*!40100 DEFAULT CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci */ /*!80016 DEFAULT ENCRYPTION='N' */;
USE `sgln_sv`;
-- MySQL dump 10.13  Distrib 8.0.38, for Win64 (x86_64)
--
-- Host: localhost    Database: sgln_sv
-- ------------------------------------------------------
-- Server version	8.0.39

/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!50503 SET NAMES utf8 */;
/*!40103 SET @OLD_TIME_ZONE=@@TIME_ZONE */;
/*!40103 SET TIME_ZONE='+00:00' */;
/*!40014 SET @OLD_UNIQUE_CHECKS=@@UNIQUE_CHECKS, UNIQUE_CHECKS=0 */;
/*!40014 SET @OLD_FOREIGN_KEY_CHECKS=@@FOREIGN_KEY_CHECKS, FOREIGN_KEY_CHECKS=0 */;
/*!40101 SET @OLD_SQL_MODE=@@SQL_MODE, SQL_MODE='NO_AUTO_VALUE_ON_ZERO' */;
/*!40111 SET @OLD_SQL_NOTES=@@SQL_NOTES, SQL_NOTES=0 */;

--
-- Table structure for table `actuaciones_procesales`
--

DROP TABLE IF EXISTS `actuaciones_procesales`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `actuaciones_procesales` (
  `ID` int NOT NULL AUTO_INCREMENT,
  `ID_Caso` int NOT NULL,
  `ID_Tipo_Actuacion` int NOT NULL,
  `Fecha_Notificacion` date NOT NULL,
  `Plazo_Legal_Dias` int NOT NULL,
  `Fecha_Vencimiento_Calculada` date DEFAULT NULL,
  `Estado` varchar(20) NOT NULL DEFAULT 'Pendiente',
  `Fecha_Confirmacion` datetime DEFAULT NULL,
  `Usuario_Confirma` varchar(50) DEFAULT NULL,
  `Observaciones` varchar(500) DEFAULT NULL,
  PRIMARY KEY (`ID`),
  KEY `IX_Actuaciones_Caso` (`ID_Caso`),
  KEY `IX_Actuaciones_Vencimiento` (`Estado`,`Fecha_Vencimiento_Calculada`),
  KEY `FK_Actuaciones_Tipo` (`ID_Tipo_Actuacion`),
  CONSTRAINT `FK_Actuaciones_Caso` FOREIGN KEY (`ID_Caso`) REFERENCES `casos` (`ID`),
  CONSTRAINT `FK_Actuaciones_Tipo` FOREIGN KEY (`ID_Tipo_Actuacion`) REFERENCES `tipos_actuacion` (`ID`),
  CONSTRAINT `CK_Actuaciones_Estado` CHECK ((`Estado` in (_utf8mb4'Pendiente',_utf8mb4'Cumplido',_utf8mb4'Vencido')))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `audit_log`
--

DROP TABLE IF EXISTS `audit_log`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `audit_log` (
  `ID` bigint NOT NULL AUTO_INCREMENT,
  `Usuario` varchar(50) NOT NULL,
  `Fecha_Hora` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `Accion` varchar(40) NOT NULL,
  `Tabla_Afectada` varchar(80) NOT NULL,
  `ID_Registro` int DEFAULT NULL,
  `Detalle` varchar(1000) DEFAULT NULL,
  PRIMARY KEY (`ID`),
  KEY `IX_Audit_Fecha_ID` (`Fecha_Hora`,`ID`)
) ENGINE=InnoDB AUTO_INCREMENT=24 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;
/*!50003 SET @saved_cs_client      = @@character_set_client */ ;
/*!50003 SET @saved_cs_results     = @@character_set_results */ ;
/*!50003 SET @saved_col_connection = @@collation_connection */ ;
/*!50003 SET character_set_client  = utf8mb4 */ ;
/*!50003 SET character_set_results = utf8mb4 */ ;
/*!50003 SET collation_connection  = utf8mb4_0900_ai_ci */ ;
/*!50003 SET @saved_sql_mode       = @@sql_mode */ ;
/*!50003 SET sql_mode              = 'ONLY_FULL_GROUP_BY,STRICT_TRANS_TABLES,NO_ZERO_IN_DATE,NO_ZERO_DATE,ERROR_FOR_DIVISION_BY_ZERO,NO_ENGINE_SUBSTITUTION' */ ;
DELIMITER ;;
/*!50003 CREATE*/ /*!50017 DEFINER=`root`@`localhost`*/ /*!50003 TRIGGER `trg_audit_log_no_update` BEFORE UPDATE ON `audit_log` FOR EACH ROW BEGIN
    SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT = 'Audit_Log es inmutable: no se permite modificar registros.';
END */;;
DELIMITER ;
/*!50003 SET sql_mode              = @saved_sql_mode */ ;
/*!50003 SET character_set_client  = @saved_cs_client */ ;
/*!50003 SET character_set_results = @saved_cs_results */ ;
/*!50003 SET collation_connection  = @saved_col_connection */ ;
/*!50003 SET @saved_cs_client      = @@character_set_client */ ;
/*!50003 SET @saved_cs_results     = @@character_set_results */ ;
/*!50003 SET @saved_col_connection = @@collation_connection */ ;
/*!50003 SET character_set_client  = utf8mb4 */ ;
/*!50003 SET character_set_results = utf8mb4 */ ;
/*!50003 SET collation_connection  = utf8mb4_0900_ai_ci */ ;
/*!50003 SET @saved_sql_mode       = @@sql_mode */ ;
/*!50003 SET sql_mode              = 'ONLY_FULL_GROUP_BY,STRICT_TRANS_TABLES,NO_ZERO_IN_DATE,NO_ZERO_DATE,ERROR_FOR_DIVISION_BY_ZERO,NO_ENGINE_SUBSTITUTION' */ ;
DELIMITER ;;
/*!50003 CREATE*/ /*!50017 DEFINER=`root`@`localhost`*/ /*!50003 TRIGGER `trg_audit_log_no_delete` BEFORE DELETE ON `audit_log` FOR EACH ROW BEGIN
    SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT = 'Audit_Log es inmutable: no se permite eliminar registros.';
END */;;
DELIMITER ;
/*!50003 SET sql_mode              = @saved_sql_mode */ ;
/*!50003 SET character_set_client  = @saved_cs_client */ ;
/*!50003 SET character_set_results = @saved_cs_results */ ;
/*!50003 SET collation_connection  = @saved_col_connection */ ;

--
-- Table structure for table `casos`
--

DROP TABLE IF EXISTS `casos`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `casos` (
  `ID` int NOT NULL AUTO_INCREMENT,
  `ID_Cliente` int NOT NULL,
  `Numero_Expediente` varchar(80) NOT NULL,
  `Materia` varchar(40) NOT NULL,
  `ID_Juzgado` int DEFAULT NULL,
  `Descripcion` varchar(1000) DEFAULT NULL,
  `Estado` varchar(20) NOT NULL DEFAULT 'Activo',
  `Fecha_Apertura` date NOT NULL,
  `Responsable` varchar(120) DEFAULT NULL,
  `ID_Juzgado_Unico` int GENERATED ALWAYS AS (ifnull(`ID_Juzgado`,0)) STORED,
  PRIMARY KEY (`ID`),
  UNIQUE KEY `UX_Casos_Expediente_Sin_Nulos` (`Numero_Expediente`,`ID_Juzgado_Unico`),
  KEY `FK_Casos_Cliente` (`ID_Cliente`),
  KEY `FK_Casos_Juzgado` (`ID_Juzgado`),
  CONSTRAINT `FK_Casos_Cliente` FOREIGN KEY (`ID_Cliente`) REFERENCES `clientes` (`ID`),
  CONSTRAINT `FK_Casos_Juzgado` FOREIGN KEY (`ID_Juzgado`) REFERENCES `juzgados` (`ID`),
  CONSTRAINT `CK_Casos_Estado` CHECK ((`Estado` in (_utf8mb4'Activo',_utf8mb4'Suspendido',_utf8mb4'Cerrado',_utf8mb4'Archivado')))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `clientes`
--

DROP TABLE IF EXISTS `clientes`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `clientes` (
  `ID` int NOT NULL AUTO_INCREMENT,
  `Nombres` varchar(120) NOT NULL,
  `Apellidos` varchar(120) NOT NULL,
  `DUI` varchar(12) DEFAULT NULL,
  `NIT` varchar(20) DEFAULT NULL,
  `Nacionalidad` varchar(60) DEFAULT NULL,
  `Profesion` varchar(120) DEFAULT NULL,
  `Fecha_Nacimiento` date DEFAULT NULL,
  `Direccion` varchar(300) DEFAULT NULL,
  `Telefono` varchar(40) DEFAULT NULL,
  `Email` varchar(120) DEFAULT NULL,
  `Activo` tinyint(1) NOT NULL DEFAULT '1',
  `Fecha_Registro` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`ID`),
  UNIQUE KEY `UX_Clientes_DUI` (`DUI`)
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `comparecientes_instrumento`
--

DROP TABLE IF EXISTS `comparecientes_instrumento`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `comparecientes_instrumento` (
  `ID` int NOT NULL AUTO_INCREMENT,
  `ID_Instrumento` int NOT NULL,
  `ID_Cliente` int NOT NULL,
  `Calidad` varchar(30) NOT NULL,
  PRIMARY KEY (`ID`),
  UNIQUE KEY `UQ_Comparecientes` (`ID_Instrumento`,`ID_Cliente`,`Calidad`),
  KEY `FK_Comparecientes_Cliente` (`ID_Cliente`),
  CONSTRAINT `FK_Comparecientes_Cliente` FOREIGN KEY (`ID_Cliente`) REFERENCES `clientes` (`ID`),
  CONSTRAINT `FK_Comparecientes_Instrumento` FOREIGN KEY (`ID_Instrumento`) REFERENCES `instrumentos` (`ID`),
  CONSTRAINT `CK_Comparecientes_Calidad` CHECK ((`Calidad` in (_utf8mb4'Otorgante',_utf8mb4'Favorecido',_utf8mb4'Testigo',_utf8mb4'Intérprete')))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `configuracion`
--

DROP TABLE IF EXISTS `configuracion`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `configuracion` (
  `Clave` varchar(60) NOT NULL,
  `Valor` varchar(500) DEFAULT NULL,
  PRIMARY KEY (`Clave`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `documentos`
--

DROP TABLE IF EXISTS `documentos`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `documentos` (
  `ID` int NOT NULL AUTO_INCREMENT,
  `Tipo_Documento` varchar(60) NOT NULL,
  `Ruta_Archivo` varchar(500) NOT NULL,
  `Hash` varchar(64) NOT NULL,
  `Estado_Procesamiento_IA` varchar(30) NOT NULL DEFAULT 'No procesado',
  `ID_Caso` int DEFAULT NULL,
  `ID_Instrumento` int DEFAULT NULL,
  `Fecha_Carga` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `Usuario` varchar(50) DEFAULT NULL,
  PRIMARY KEY (`ID`),
  KEY `FK_Documentos_Caso` (`ID_Caso`),
  KEY `FK_Documentos_Instrumento` (`ID_Instrumento`),
  KEY `IX_Documentos_Hash` (`Hash`),
  KEY `IX_Documentos_Fecha_ID` (`Fecha_Carga`,`ID`),
  CONSTRAINT `FK_Documentos_Caso` FOREIGN KEY (`ID_Caso`) REFERENCES `casos` (`ID`),
  CONSTRAINT `FK_Documentos_Instrumento` FOREIGN KEY (`ID_Instrumento`) REFERENCES `instrumentos` (`ID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `entidades_legales`
--

DROP TABLE IF EXISTS `entidades_legales`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `entidades_legales` (
  `ID` int NOT NULL AUTO_INCREMENT,
  `Razon_Social` varchar(200) NOT NULL,
  `NIT` varchar(20) DEFAULT NULL,
  `NRC` varchar(30) DEFAULT NULL,
  `Domicilio` varchar(300) DEFAULT NULL,
  `Activo` tinyint(1) NOT NULL DEFAULT '1',
  `Fecha_Registro` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`ID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `feriados`
--

DROP TABLE IF EXISTS `feriados`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `feriados` (
  `ID` int NOT NULL AUTO_INCREMENT,
  `Fecha` date NOT NULL,
  `Descripcion` varchar(120) NOT NULL,
  PRIMARY KEY (`ID`),
  UNIQUE KEY `UQ_Feriados_Fecha` (`Fecha`)
) ENGINE=InnoDB AUTO_INCREMENT=505 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `instrumentos`
--

DROP TABLE IF EXISTS `instrumentos`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `instrumentos` (
  `ID` int NOT NULL AUTO_INCREMENT,
  `ID_Libro` int NOT NULL,
  `Numero_Escritura` int NOT NULL,
  `Fecha_Hora_Otorgamiento` datetime NOT NULL,
  `Folio_Inicio` int NOT NULL,
  `Folio_Fin` int NOT NULL,
  `Objeto_Acto` varchar(500) NOT NULL,
  `Estado` varchar(20) NOT NULL DEFAULT 'Vigente',
  `Fecha_Creacion` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`ID`),
  UNIQUE KEY `UQ_Instrumentos_Numero` (`ID_Libro`,`Numero_Escritura`),
  CONSTRAINT `FK_Instrumentos_Libro` FOREIGN KEY (`ID_Libro`) REFERENCES `libros_protocolo` (`ID`),
  CONSTRAINT `CK_Instrumentos_Estado` CHECK ((`Estado` in (_utf8mb4'Vigente',_utf8mb4'Anulado'))),
  CONSTRAINT `CK_Instrumentos_Folios` CHECK (((`Folio_Inicio` >= 1) and (`Folio_Fin` >= `Folio_Inicio`)))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `juzgados`
--

DROP TABLE IF EXISTS `juzgados`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `juzgados` (
  `ID` int NOT NULL AUTO_INCREMENT,
  `Nombre` varchar(180) NOT NULL,
  `Materia` varchar(40) NOT NULL,
  `Distrito` varchar(80) DEFAULT NULL,
  `Activo` tinyint(1) NOT NULL DEFAULT '1',
  PRIMARY KEY (`ID`)
) ENGINE=InnoDB AUTO_INCREMENT=7 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `libros_protocolo`
--

DROP TABLE IF EXISTS `libros_protocolo`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `libros_protocolo` (
  `ID` int NOT NULL AUTO_INCREMENT,
  `Numero_Libro` int NOT NULL,
  `Anio_Vigencia` int NOT NULL,
  `Fecha_Autorizacion` date NOT NULL,
  `Fecha_Vencimiento` date NOT NULL,
  `Estado` varchar(20) NOT NULL DEFAULT 'Vigente',
  `Razon_Cierre` varchar(1000) DEFAULT NULL,
  `Fecha_Cierre` date DEFAULT NULL,
  `Fecha_Entrega_Notariado` date DEFAULT NULL,
  `Indice_Generado` tinyint(1) NOT NULL DEFAULT '0',
  PRIMARY KEY (`ID`),
  UNIQUE KEY `UQ_Libros_Numero` (`Numero_Libro`,`Anio_Vigencia`),
  CONSTRAINT `CK_Libros_Estado` CHECK ((`Estado` in (_utf8mb4'Vigente',_utf8mb4'Cerrado',_utf8mb4'Entregado')))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `operaciones_ldaft`
--

DROP TABLE IF EXISTS `operaciones_ldaft`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `operaciones_ldaft` (
  `ID` int NOT NULL AUTO_INCREMENT,
  `ID_Caso` int DEFAULT NULL,
  `ID_Instrumento` int DEFAULT NULL,
  `Tipo_Operacion` varchar(20) NOT NULL,
  `Monto` decimal(18,2) NOT NULL,
  `Moneda` varchar(5) NOT NULL DEFAULT 'USD',
  `Fecha_Operacion` date NOT NULL,
  `Descripcion` varchar(1000) DEFAULT NULL,
  `Estado` varchar(20) NOT NULL DEFAULT 'Registrada',
  `Fecha_Vencimiento_Analisis` date DEFAULT NULL,
  `Fecha_Vencimiento_Reporte` date DEFAULT NULL,
  `Fecha_Reporte` date DEFAULT NULL,
  `Reportado_UIF` tinyint(1) NOT NULL DEFAULT '0',
  `Observaciones` varchar(500) DEFAULT NULL,
  PRIMARY KEY (`ID`),
  KEY `FK_Operaciones_Caso` (`ID_Caso`),
  KEY `FK_Operaciones_Instrumento` (`ID_Instrumento`),
  CONSTRAINT `FK_Operaciones_Caso` FOREIGN KEY (`ID_Caso`) REFERENCES `casos` (`ID`),
  CONSTRAINT `FK_Operaciones_Instrumento` FOREIGN KEY (`ID_Instrumento`) REFERENCES `instrumentos` (`ID`),
  CONSTRAINT `CK_Operaciones_Estado` CHECK ((`Estado` in (_utf8mb4'Registrada',_utf8mb4'En análisis',_utf8mb4'Reportada',_utf8mb4'Descartada'))),
  CONSTRAINT `CK_Operaciones_Tipo` CHECK ((`Tipo_Operacion` in (_utf8mb4'Regulada',_utf8mb4'Inusual',_utf8mb4'Sospechosa')))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `perfil_ldaft`
--

DROP TABLE IF EXISTS `perfil_ldaft`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `perfil_ldaft` (
  `ID` int NOT NULL AUTO_INCREMENT,
  `ID_Cliente` int DEFAULT NULL,
  `ID_Entidad` int DEFAULT NULL,
  `Nivel_Riesgo` varchar(10) NOT NULL,
  `Origen_Fondos_Verificado` tinyint(1) NOT NULL DEFAULT '0',
  `Detalle_Origen_Fondos` varchar(500) DEFAULT NULL,
  `Fecha_Verificacion_Listas` date DEFAULT NULL,
  `Fecha_Actualizacion` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `Observaciones` varchar(500) DEFAULT NULL,
  PRIMARY KEY (`ID`),
  UNIQUE KEY `UX_Perfil_Cliente` (`ID_Cliente`),
  UNIQUE KEY `UX_Perfil_Entidad` (`ID_Entidad`),
  CONSTRAINT `FK_Perfil_Cliente` FOREIGN KEY (`ID_Cliente`) REFERENCES `clientes` (`ID`),
  CONSTRAINT `FK_Perfil_Entidad` FOREIGN KEY (`ID_Entidad`) REFERENCES `entidades_legales` (`ID`),
  CONSTRAINT `CK_Perfil_Dueno` CHECK (((`ID_Cliente` is not null) or (`ID_Entidad` is not null))),
  CONSTRAINT `CK_Perfil_Riesgo` CHECK ((`Nivel_Riesgo` in (_utf8mb4'Bajo',_utf8mb4'Medio',_utf8mb4'Alto')))
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `permisos`
--

DROP TABLE IF EXISTS `permisos`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `permisos` (
  `Codigo` varchar(60) NOT NULL,
  `Modulo` varchar(40) NOT NULL,
  `Descripcion` varchar(150) NOT NULL,
  PRIMARY KEY (`Codigo`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `plantillas_documentos`
--

DROP TABLE IF EXISTS `plantillas_documentos`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `plantillas_documentos` (
  `ID` int NOT NULL AUTO_INCREMENT,
  `Nombre` varchar(150) NOT NULL,
  `Tipo` varchar(60) NOT NULL,
  `Ruta_Plantilla` varchar(500) DEFAULT NULL,
  `Activa` tinyint(1) NOT NULL DEFAULT '1',
  PRIMARY KEY (`ID`)
) ENGINE=InnoDB AUTO_INCREMENT=4 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `representantes_legales`
--

DROP TABLE IF EXISTS `representantes_legales`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `representantes_legales` (
  `ID` int NOT NULL AUTO_INCREMENT,
  `ID_Entidad` int NOT NULL,
  `ID_Cliente` int NOT NULL,
  `Cargo` varchar(120) DEFAULT NULL,
  `Tipo_Representacion` varchar(80) DEFAULT NULL,
  PRIMARY KEY (`ID`),
  UNIQUE KEY `UQ_Representantes` (`ID_Entidad`,`ID_Cliente`),
  KEY `FK_Representantes_Cliente` (`ID_Cliente`),
  CONSTRAINT `FK_Representantes_Cliente` FOREIGN KEY (`ID_Cliente`) REFERENCES `clientes` (`ID`),
  CONSTRAINT `FK_Representantes_Entidad` FOREIGN KEY (`ID_Entidad`) REFERENCES `entidades_legales` (`ID`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `rol_permiso`
--

DROP TABLE IF EXISTS `rol_permiso`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `rol_permiso` (
  `ID_Rol` int NOT NULL,
  `Codigo` varchar(60) NOT NULL,
  PRIMARY KEY (`ID_Rol`,`Codigo`),
  KEY `IX_Rol_Permiso_Codigo` (`Codigo`),
  CONSTRAINT `FK_RolPermiso_Permiso` FOREIGN KEY (`Codigo`) REFERENCES `permisos` (`Codigo`) ON DELETE CASCADE,
  CONSTRAINT `FK_RolPermiso_Rol` FOREIGN KEY (`ID_Rol`) REFERENCES `roles` (`ID`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;
/*!50003 SET @saved_cs_client      = @@character_set_client */ ;
/*!50003 SET @saved_cs_results     = @@character_set_results */ ;
/*!50003 SET @saved_col_connection = @@collation_connection */ ;
/*!50003 SET character_set_client  = utf8mb4 */ ;
/*!50003 SET character_set_results = utf8mb4 */ ;
/*!50003 SET collation_connection  = utf8mb4_0900_ai_ci */ ;
/*!50003 SET @saved_sql_mode       = @@sql_mode */ ;
/*!50003 SET sql_mode              = 'ONLY_FULL_GROUP_BY,STRICT_TRANS_TABLES,NO_ZERO_IN_DATE,NO_ZERO_DATE,ERROR_FOR_DIVISION_BY_ZERO,NO_ENGINE_SUBSTITUTION' */ ;
DELIMITER ;;
/*!50003 CREATE*/ /*!50017 DEFINER=`root`@`localhost`*/ /*!50003 TRIGGER `trg_rol_permiso_admin_bi` BEFORE INSERT ON `rol_permiso` FOR EACH ROW BEGIN
    DECLARE v_protegido TINYINT DEFAULT 0;

    SELECT Protegido INTO v_protegido
    FROM Roles WHERE ID = NEW.ID_Rol LIMIT 1;

    /* Todo el catálogo config.* queda reservado al rol protegido.
       Ningún rol ordinario puede obtener privilegios de configuración por SQL directo. */
    IF NEW.Codigo LIKE 'config.%'
       AND COALESCE(v_protegido, 0) <> 1 THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Los permisos de configuración solo pueden pertenecer al rol Administrador protegido.';
    END IF;
END */;;
DELIMITER ;
/*!50003 SET sql_mode              = @saved_sql_mode */ ;
/*!50003 SET character_set_client  = @saved_cs_client */ ;
/*!50003 SET character_set_results = @saved_cs_results */ ;
/*!50003 SET collation_connection  = @saved_col_connection */ ;
/*!50003 SET @saved_cs_client      = @@character_set_client */ ;
/*!50003 SET @saved_cs_results     = @@character_set_results */ ;
/*!50003 SET @saved_col_connection = @@collation_connection */ ;
/*!50003 SET character_set_client  = utf8mb4 */ ;
/*!50003 SET character_set_results = utf8mb4 */ ;
/*!50003 SET collation_connection  = utf8mb4_0900_ai_ci */ ;
/*!50003 SET @saved_sql_mode       = @@sql_mode */ ;
/*!50003 SET sql_mode              = 'ONLY_FULL_GROUP_BY,STRICT_TRANS_TABLES,NO_ZERO_IN_DATE,NO_ZERO_DATE,ERROR_FOR_DIVISION_BY_ZERO,NO_ENGINE_SUBSTITUTION' */ ;
DELIMITER ;;
/*!50003 CREATE*/ /*!50017 DEFINER=`root`@`localhost`*/ /*!50003 TRIGGER `trg_rol_permiso_admin_bu` BEFORE UPDATE ON `rol_permiso` FOR EACH ROW BEGIN
    DECLARE v_protegido TINYINT DEFAULT 0;
    DECLARE v_nuevo_protegido TINYINT DEFAULT 0;

    SELECT Protegido INTO v_protegido FROM Roles WHERE ID = OLD.ID_Rol LIMIT 1;
    SELECT Protegido INTO v_nuevo_protegido FROM Roles WHERE ID = NEW.ID_Rol LIMIT 1;

    IF v_protegido = 1
       AND OLD.Codigo IN ('config.usuarios', 'config.roles')
       AND (NEW.ID_Rol <> OLD.ID_Rol OR NEW.Codigo <> OLD.Codigo) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'No se pueden reasignar ni cambiar los permisos esenciales del Administrador.';
    END IF;

    IF NEW.Codigo LIKE 'config.%'
       AND COALESCE(v_nuevo_protegido, 0) <> 1 THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Los permisos de administración solo pueden pertenecer al rol Administrador protegido.';
    END IF;
END */;;
DELIMITER ;
/*!50003 SET sql_mode              = @saved_sql_mode */ ;
/*!50003 SET character_set_client  = @saved_cs_client */ ;
/*!50003 SET character_set_results = @saved_cs_results */ ;
/*!50003 SET collation_connection  = @saved_col_connection */ ;
/*!50003 SET @saved_cs_client      = @@character_set_client */ ;
/*!50003 SET @saved_cs_results     = @@character_set_results */ ;
/*!50003 SET @saved_col_connection = @@collation_connection */ ;
/*!50003 SET character_set_client  = utf8mb4 */ ;
/*!50003 SET character_set_results = utf8mb4 */ ;
/*!50003 SET collation_connection  = utf8mb4_0900_ai_ci */ ;
/*!50003 SET @saved_sql_mode       = @@sql_mode */ ;
/*!50003 SET sql_mode              = 'ONLY_FULL_GROUP_BY,STRICT_TRANS_TABLES,NO_ZERO_IN_DATE,NO_ZERO_DATE,ERROR_FOR_DIVISION_BY_ZERO,NO_ENGINE_SUBSTITUTION' */ ;
DELIMITER ;;
/*!50003 CREATE*/ /*!50017 DEFINER=`root`@`localhost`*/ /*!50003 TRIGGER `trg_rol_permiso_admin_bd` BEFORE DELETE ON `rol_permiso` FOR EACH ROW BEGIN
    DECLARE v_protegido TINYINT;

    SELECT Protegido INTO v_protegido FROM Roles WHERE ID = OLD.ID_Rol LIMIT 1;

    IF v_protegido = 1 AND OLD.Codigo IN ('config.usuarios', 'config.roles') THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'El Administrador no puede perder los permisos de Usuarios ni de Roles.';
    END IF;
END */;;
DELIMITER ;
/*!50003 SET sql_mode              = @saved_sql_mode */ ;
/*!50003 SET character_set_client  = @saved_cs_client */ ;
/*!50003 SET character_set_results = @saved_cs_results */ ;
/*!50003 SET collation_connection  = @saved_col_connection */ ;

--
-- Table structure for table `roles`
--

DROP TABLE IF EXISTS `roles`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `roles` (
  `ID` int NOT NULL AUTO_INCREMENT,
  `Nombre` varchar(50) NOT NULL,
  `Descripcion` varchar(200) DEFAULT NULL,
  `Activo` tinyint(1) NOT NULL DEFAULT '1',
  `Protegido` tinyint(1) NOT NULL DEFAULT '0',
  PRIMARY KEY (`ID`),
  UNIQUE KEY `UQ_Roles_Nombre` (`Nombre`)
) ENGINE=InnoDB AUTO_INCREMENT=6 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;
/*!50003 SET @saved_cs_client      = @@character_set_client */ ;
/*!50003 SET @saved_cs_results     = @@character_set_results */ ;
/*!50003 SET @saved_col_connection = @@collation_connection */ ;
/*!50003 SET character_set_client  = utf8mb4 */ ;
/*!50003 SET character_set_results = utf8mb4 */ ;
/*!50003 SET collation_connection  = utf8mb4_0900_ai_ci */ ;
/*!50003 SET @saved_sql_mode       = @@sql_mode */ ;
/*!50003 SET sql_mode              = 'ONLY_FULL_GROUP_BY,STRICT_TRANS_TABLES,NO_ZERO_IN_DATE,NO_ZERO_DATE,ERROR_FOR_DIVISION_BY_ZERO,NO_ENGINE_SUBSTITUTION' */ ;
DELIMITER ;;
/*!50003 CREATE*/ /*!50017 DEFINER=`root`@`localhost`*/ /*!50003 TRIGGER `trg_roles_protegido_bi` BEFORE INSERT ON `roles` FOR EACH ROW BEGIN
    /* Los roles protegidos solo se crean durante la instalación inicial,
       antes de aplicar estos triggers. La cuenta de aplicación no puede
       insertar un segundo rol con privilegios de administrador. */
    IF NEW.Protegido = 1 THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'No se permite crear roles protegidos desde la cuenta de aplicación.';
    END IF;
END */;;
DELIMITER ;
/*!50003 SET sql_mode              = @saved_sql_mode */ ;
/*!50003 SET character_set_client  = @saved_cs_client */ ;
/*!50003 SET character_set_results = @saved_cs_results */ ;
/*!50003 SET collation_connection  = @saved_col_connection */ ;
/*!50003 SET @saved_cs_client      = @@character_set_client */ ;
/*!50003 SET @saved_cs_results     = @@character_set_results */ ;
/*!50003 SET @saved_col_connection = @@collation_connection */ ;
/*!50003 SET character_set_client  = utf8mb4 */ ;
/*!50003 SET character_set_results = utf8mb4 */ ;
/*!50003 SET collation_connection  = utf8mb4_0900_ai_ci */ ;
/*!50003 SET @saved_sql_mode       = @@sql_mode */ ;
/*!50003 SET sql_mode              = 'ONLY_FULL_GROUP_BY,STRICT_TRANS_TABLES,NO_ZERO_IN_DATE,NO_ZERO_DATE,ERROR_FOR_DIVISION_BY_ZERO,NO_ENGINE_SUBSTITUTION' */ ;
DELIMITER ;;
/*!50003 CREATE*/ /*!50017 DEFINER=`root`@`localhost`*/ /*!50003 TRIGGER `trg_roles_protegido_bu` BEFORE UPDATE ON `roles` FOR EACH ROW BEGIN
    DECLARE v_usuarios INT DEFAULT 0;

    /* El indicador Protegido define acceso total y nunca debe poder elevarse
       mediante un UPDATE ejecutado con las credenciales DML de la aplicación. */
    IF NOT (NEW.Protegido <=> OLD.Protegido) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'El indicador de rol protegido no se puede modificar después de crear el rol.';
    END IF;

    IF OLD.Protegido = 1 AND (NEW.Activo = 0 OR NEW.Nombre <> OLD.Nombre) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'El rol Administrador es protegido: no se puede desactivar ni renombrar.';
    END IF;

    /* La base también impide desactivar un rol que todavía tenga usuarios.
       La comprobación se ejecuta bajo el bloqueo de la fila de Roles. */
    IF OLD.Activo = 1 AND NEW.Activo = 0 THEN
        SELECT COUNT(*) INTO v_usuarios
        FROM Usuarios WHERE ID_Rol = OLD.ID;
        IF v_usuarios > 0 THEN
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'No se puede desactivar un rol que tiene usuarios asignados.';
        END IF;
    END IF;
END */;;
DELIMITER ;
/*!50003 SET sql_mode              = @saved_sql_mode */ ;
/*!50003 SET character_set_client  = @saved_cs_client */ ;
/*!50003 SET character_set_results = @saved_cs_results */ ;
/*!50003 SET collation_connection  = @saved_col_connection */ ;
/*!50003 SET @saved_cs_client      = @@character_set_client */ ;
/*!50003 SET @saved_cs_results     = @@character_set_results */ ;
/*!50003 SET @saved_col_connection = @@collation_connection */ ;
/*!50003 SET character_set_client  = utf8mb4 */ ;
/*!50003 SET character_set_results = utf8mb4 */ ;
/*!50003 SET collation_connection  = utf8mb4_0900_ai_ci */ ;
/*!50003 SET @saved_sql_mode       = @@sql_mode */ ;
/*!50003 SET sql_mode              = 'ONLY_FULL_GROUP_BY,STRICT_TRANS_TABLES,NO_ZERO_IN_DATE,NO_ZERO_DATE,ERROR_FOR_DIVISION_BY_ZERO,NO_ENGINE_SUBSTITUTION' */ ;
DELIMITER ;;
/*!50003 CREATE*/ /*!50017 DEFINER=`root`@`localhost`*/ /*!50003 TRIGGER `trg_roles_protegido_bd` BEFORE DELETE ON `roles` FOR EACH ROW BEGIN
    IF OLD.Protegido = 1 THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'El rol Administrador es protegido y no se puede eliminar.';
    END IF;
END */;;
DELIMITER ;
/*!50003 SET sql_mode              = @saved_sql_mode */ ;
/*!50003 SET character_set_client  = @saved_cs_client */ ;
/*!50003 SET character_set_results = @saved_cs_results */ ;
/*!50003 SET collation_connection  = @saved_col_connection */ ;

--
-- Table structure for table `solicitudes_arco`
--

DROP TABLE IF EXISTS `solicitudes_arco`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `solicitudes_arco` (
  `ID` int NOT NULL AUTO_INCREMENT,
  `ID_Cliente` int NOT NULL,
  `Tipo_Derecho` varchar(30) NOT NULL,
  `Fecha_Solicitud` date NOT NULL,
  `Fecha_Vencimiento` date NOT NULL,
  `Fecha_Vencimiento_Prorroga` date DEFAULT NULL,
  `Prorroga_Aplicada` tinyint(1) NOT NULL DEFAULT '0',
  `Estado` varchar(20) NOT NULL DEFAULT 'Pendiente',
  `Fecha_Respuesta` date DEFAULT NULL,
  `Detalle` varchar(1000) DEFAULT NULL,
  PRIMARY KEY (`ID`),
  KEY `FK_ARCO_Cliente` (`ID_Cliente`),
  CONSTRAINT `FK_ARCO_Cliente` FOREIGN KEY (`ID_Cliente`) REFERENCES `clientes` (`ID`),
  CONSTRAINT `CK_ARCO_Derecho` CHECK ((`Tipo_Derecho` in (_utf8mb4'Acceso',_utf8mb4'Rectificación',_utf8mb4'Cancelación',_utf8mb4'Oposición',_utf8mb4'Portabilidad',_utf8mb4'Olvido'))),
  CONSTRAINT `CK_ARCO_Estado` CHECK ((`Estado` in (_utf8mb4'Pendiente',_utf8mb4'Respondida',_utf8mb4'Vencida')))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `testimonios_expedidos`
--

DROP TABLE IF EXISTS `testimonios_expedidos`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `testimonios_expedidos` (
  `ID` int NOT NULL AUTO_INCREMENT,
  `ID_Instrumento` int NOT NULL,
  `Tipo_Testimonio` varchar(20) NOT NULL,
  `Fecha_Expedicion` date NOT NULL,
  `Destinatario` varchar(200) NOT NULL,
  `Usuario` varchar(50) DEFAULT NULL,
  PRIMARY KEY (`ID`),
  KEY `FK_Testimonios_Instrumento` (`ID_Instrumento`),
  CONSTRAINT `FK_Testimonios_Instrumento` FOREIGN KEY (`ID_Instrumento`) REFERENCES `instrumentos` (`ID`),
  CONSTRAINT `CK_Testimonios_Tipo` CHECK ((`Tipo_Testimonio` in (_utf8mb4'Primer',_utf8mb4'Ulterior')))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `tipos_actuacion`
--

DROP TABLE IF EXISTS `tipos_actuacion`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `tipos_actuacion` (
  `ID` int NOT NULL AUTO_INCREMENT,
  `Nombre` varchar(120) NOT NULL,
  `Plazo_Dias_Default` int NOT NULL,
  `Materia` varchar(40) DEFAULT NULL,
  `Activo` tinyint(1) NOT NULL DEFAULT '1',
  PRIMARY KEY (`ID`)
) ENGINE=InnoDB AUTO_INCREMENT=7 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `usuarios`
--

DROP TABLE IF EXISTS `usuarios`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `usuarios` (
  `ID` int NOT NULL AUTO_INCREMENT,
  `Usuario` varchar(50) NOT NULL,
  `Nombre_Completo` varchar(150) NOT NULL,
  `Clave_Hash` varchar(200) NOT NULL,
  `Clave_Salt` varchar(100) NOT NULL,
  `ID_Rol` int DEFAULT NULL,
  `Activo` tinyint(1) NOT NULL DEFAULT '1',
  `Fecha_Creacion` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`ID`),
  UNIQUE KEY `UQ_Usuarios_Usuario` (`Usuario`),
  KEY `IX_Usuarios_Rol` (`ID_Rol`),
  CONSTRAINT `FK_Usuarios_Rol` FOREIGN KEY (`ID_Rol`) REFERENCES `roles` (`ID`)
) ENGINE=InnoDB AUTO_INCREMENT=4 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;
/*!50003 SET @saved_cs_client      = @@character_set_client */ ;
/*!50003 SET @saved_cs_results     = @@character_set_results */ ;
/*!50003 SET @saved_col_connection = @@collation_connection */ ;
/*!50003 SET character_set_client  = utf8mb4 */ ;
/*!50003 SET character_set_results = utf8mb4 */ ;
/*!50003 SET collation_connection  = utf8mb4_0900_ai_ci */ ;
/*!50003 SET @saved_sql_mode       = @@sql_mode */ ;
/*!50003 SET sql_mode              = 'ONLY_FULL_GROUP_BY,STRICT_TRANS_TABLES,NO_ZERO_IN_DATE,NO_ZERO_DATE,ERROR_FOR_DIVISION_BY_ZERO,NO_ENGINE_SUBSTITUTION' */ ;
DELIMITER ;;
/*!50003 CREATE*/ /*!50017 DEFINER=`root`@`localhost`*/ /*!50003 TRIGGER `trg_usuarios_rol_activo_bi` BEFORE INSERT ON `usuarios` FOR EACH ROW BEGIN
    DECLARE v_activo TINYINT DEFAULT 0;
    SELECT Activo INTO v_activo FROM Roles WHERE ID = NEW.ID_Rol FOR UPDATE;
    IF COALESCE(v_activo, 0) <> 1 THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'No se puede asignar un usuario a un rol inexistente o desactivado.';
    END IF;
END */;;
DELIMITER ;
/*!50003 SET sql_mode              = @saved_sql_mode */ ;
/*!50003 SET character_set_client  = @saved_cs_client */ ;
/*!50003 SET character_set_results = @saved_cs_results */ ;
/*!50003 SET collation_connection  = @saved_col_connection */ ;
/*!50003 SET @saved_cs_client      = @@character_set_client */ ;
/*!50003 SET @saved_cs_results     = @@character_set_results */ ;
/*!50003 SET @saved_col_connection = @@collation_connection */ ;
/*!50003 SET character_set_client  = utf8mb4 */ ;
/*!50003 SET character_set_results = utf8mb4 */ ;
/*!50003 SET collation_connection  = utf8mb4_0900_ai_ci */ ;
/*!50003 SET @saved_sql_mode       = @@sql_mode */ ;
/*!50003 SET sql_mode              = 'ONLY_FULL_GROUP_BY,STRICT_TRANS_TABLES,NO_ZERO_IN_DATE,NO_ZERO_DATE,ERROR_FOR_DIVISION_BY_ZERO,NO_ENGINE_SUBSTITUTION' */ ;
DELIMITER ;;
/*!50003 CREATE*/ /*!50017 DEFINER=`root`@`localhost`*/ /*!50003 TRIGGER `trg_usuarios_admin_bu` BEFORE UPDATE ON `usuarios` FOR EACH ROW BEGIN
    DECLARE v_rol_protegido INT;
    DECLARE v_rol_activo TINYINT DEFAULT 0;
    DECLARE v_otros INT;

    /* Impide asignar por SQL directo un rol desactivado y serializa
       asignaciones concurrentes con la desactivación del rol. */
    SELECT Activo INTO v_rol_activo FROM Roles WHERE ID = NEW.ID_Rol FOR UPDATE;
    IF COALESCE(v_rol_activo, 0) <> 1 THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'No se puede asignar un usuario a un rol inexistente o desactivado.';
    END IF;

    /* Bloqueo común para serializar cambios sobre cuentas administradoras. */
    SELECT ID INTO v_rol_protegido FROM Roles WHERE Protegido = 1 LIMIT 1 FOR UPDATE;

    IF OLD.ID_Rol = v_rol_protegido
       AND (NOT (NEW.ID_Rol <=> OLD.ID_Rol) OR NEW.Activo = 0) THEN
        SELECT COUNT(*) INTO v_otros
        FROM Usuarios
        WHERE ID_Rol = v_rol_protegido AND Activo = 1 AND ID <> OLD.ID;

        IF v_otros = 0 THEN
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'Debe existir al menos un usuario administrador activo.';
        END IF;
    END IF;
END */;;
DELIMITER ;
/*!50003 SET sql_mode              = @saved_sql_mode */ ;
/*!50003 SET character_set_client  = @saved_cs_client */ ;
/*!50003 SET character_set_results = @saved_cs_results */ ;
/*!50003 SET collation_connection  = @saved_col_connection */ ;
/*!50003 SET @saved_cs_client      = @@character_set_client */ ;
/*!50003 SET @saved_cs_results     = @@character_set_results */ ;
/*!50003 SET @saved_col_connection = @@collation_connection */ ;
/*!50003 SET character_set_client  = utf8mb4 */ ;
/*!50003 SET character_set_results = utf8mb4 */ ;
/*!50003 SET collation_connection  = utf8mb4_0900_ai_ci */ ;
/*!50003 SET @saved_sql_mode       = @@sql_mode */ ;
/*!50003 SET sql_mode              = 'ONLY_FULL_GROUP_BY,STRICT_TRANS_TABLES,NO_ZERO_IN_DATE,NO_ZERO_DATE,ERROR_FOR_DIVISION_BY_ZERO,NO_ENGINE_SUBSTITUTION' */ ;
DELIMITER ;;
/*!50003 CREATE*/ /*!50017 DEFINER=`root`@`localhost`*/ /*!50003 TRIGGER `trg_usuarios_admin_bd` BEFORE DELETE ON `usuarios` FOR EACH ROW BEGIN
    DECLARE v_rol_protegido INT;
    DECLARE v_otros INT;

    /* Mismo bloqueo en eliminación: serializa la comprobación del último administrador. */
    SELECT ID INTO v_rol_protegido FROM Roles WHERE Protegido = 1 LIMIT 1 FOR UPDATE;

    IF OLD.ID_Rol = v_rol_protegido THEN
        SELECT COUNT(*) INTO v_otros
        FROM Usuarios
        WHERE ID_Rol = v_rol_protegido AND Activo = 1 AND ID <> OLD.ID;

        IF v_otros = 0 THEN
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'No se puede eliminar el último usuario administrador activo.';
        END IF;
    END IF;
END */;;
DELIMITER ;
/*!50003 SET sql_mode              = @saved_sql_mode */ ;
/*!50003 SET character_set_client  = @saved_cs_client */ ;
/*!50003 SET character_set_results = @saved_cs_results */ ;
/*!50003 SET collation_connection  = @saved_col_connection */ ;

--
-- Dumping events for database 'sgln_sv'
--

--
-- Dumping routines for database 'sgln_sv'
--
/*!50003 DROP PROCEDURE IF EXISTS `sp_EliminarUsuarioSeguro` */;
/*!50003 SET @saved_cs_client      = @@character_set_client */ ;
/*!50003 SET @saved_cs_results     = @@character_set_results */ ;
/*!50003 SET @saved_col_connection = @@collation_connection */ ;
/*!50003 SET character_set_client  = utf8mb4 */ ;
/*!50003 SET character_set_results = utf8mb4 */ ;
/*!50003 SET collation_connection  = utf8mb4_0900_ai_ci */ ;
/*!50003 SET @saved_sql_mode       = @@sql_mode */ ;
/*!50003 SET sql_mode              = 'ONLY_FULL_GROUP_BY,STRICT_TRANS_TABLES,NO_ZERO_IN_DATE,NO_ZERO_DATE,ERROR_FOR_DIVISION_BY_ZERO,NO_ENGINE_SUBSTITUTION' */ ;
DELIMITER ;;
CREATE DEFINER=`root`@`localhost` PROCEDURE `sp_EliminarUsuarioSeguro`(IN p_id INT, IN p_actor_id INT)
    MODIFIES SQL DATA
BEGIN
    DECLARE v_usuario VARCHAR(50);
    DECLARE v_nombre VARCHAR(150);
    DECLARE v_actor VARCHAR(50);
    DECLARE v_protegido TINYINT DEFAULT 0;
    DECLARE v_activo TINYINT DEFAULT 0;
    DECLARE v_total INT DEFAULT 0;
    DECLARE v_fin INT DEFAULT 0;
    DECLARE v_tabla VARCHAR(64);
    DECLARE v_columna VARCHAR(64);
    DECLARE v_preparado BOOLEAN DEFAULT FALSE;

    DECLARE cur_fk CURSOR FOR
        SELECT TABLE_NAME, COLUMN_NAME
        FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE
        WHERE TABLE_SCHEMA = DATABASE()
          AND REFERENCED_TABLE_NAME = 'Usuarios'
          AND REFERENCED_COLUMN_NAME = 'ID';

    DECLARE cur_referencias CURSOR FOR
        SELECT TABLE_NAME, COLUMN_NAME
        FROM INFORMATION_SCHEMA.COLUMNS
        WHERE TABLE_SCHEMA = DATABASE()
          AND TABLE_NAME NOT IN ('Usuarios', 'Audit_Log', 'Intentos_Acceso')
          AND DATA_TYPE IN ('char','varchar','tinytext','text','mediumtext','longtext')
          AND COLUMN_NAME REGEXP 'Usuario|Responsable|Creado|Modificado|Autor|Asignado|Propietario|Firmante|Confirma';

    DECLARE CONTINUE HANDLER FOR NOT FOUND SET v_fin = 1;
    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        IF v_preparado THEN
            BEGIN
                DECLARE CONTINUE HANDLER FOR SQLEXCEPTION BEGIN END;
                DEALLOCATE PREPARE sgln_delete_stmt;
            END;
        END IF;
        SET @sgln_delete_sql = NULL;
        SET @sgln_delete_count = NULL;
        SET @sgln_delete_id = NULL;
        SET @sgln_delete_usuario = NULL;
        SET @sgln_delete_nombre = NULL;
        ROLLBACK;
        RESIGNAL;
    END;

    /* Igual que la antigua implementación de repositorio: bloquea rangos
       mientras se comprueba que no aparezcan referencias históricas concurrentes. */
    SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;
    START TRANSACTION;

    IF p_id IS NULL OR p_id <= 0 OR p_actor_id IS NULL OR p_actor_id <= 0 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Identificadores de usuario no válidos.';
    END IF;

    SELECT COUNT(*) INTO v_total FROM Usuarios WHERE ID = p_id;
    IF v_total = 0 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'El usuario ya no existe.';
    END IF;

    SELECT u.Usuario, u.Nombre_Completo, COALESCE(r.Protegido, 0), u.Activo
      INTO v_usuario, v_nombre, v_protegido, v_activo
    FROM Usuarios u
    LEFT JOIN Roles r ON r.ID = u.ID_Rol
    WHERE u.ID = p_id
    FOR UPDATE;

    IF v_activo <> 0 THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Primero debe desactivar la cuenta antes de eliminarla definitivamente.';
    END IF;

    SELECT COUNT(*) INTO v_total
    FROM Usuarios u
    INNER JOIN Roles r ON r.ID = u.ID_Rol
    WHERE u.ID = p_actor_id AND u.Activo = 1 AND r.Protegido = 1;

    IF v_total = 0 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'La operación requiere un administrador activo.';
    END IF;

    IF p_actor_id = p_id THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'No se puede eliminar la cuenta administradora en uso.';
    END IF;

    SELECT u.Usuario INTO v_actor
    FROM Usuarios u
    INNER JOIN Roles r ON r.ID = u.ID_Rol
    WHERE u.ID = p_actor_id AND u.Activo = 1 AND r.Protegido = 1
    FOR UPDATE;

    SELECT COUNT(*) INTO v_total
    FROM Intentos_Acceso WHERE Usuario_ID = p_id;
    IF v_total > 0 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'La cuenta tiene historial de intentos de acceso.';
    END IF;

    IF v_protegido = 1 THEN
        SELECT COUNT(*) INTO v_total
        FROM Usuarios u
        INNER JOIN Roles r ON r.ID = u.ID_Rol
        WHERE r.Protegido = 1 AND u.Activo = 1 AND u.ID <> p_id;
        IF v_total = 0 THEN
            SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Debe quedar al menos un administrador activo.';
        END IF;
    END IF;

    SELECT COUNT(*) INTO v_total
    FROM Audit_Log
    WHERE (Usuario = v_usuario OR Usuario = v_nombre)
      AND NOT (Tabla_Afectada = 'Usuarios' AND Accion = 'CREAR' AND ID_Registro = p_id);
    IF v_total > 0 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'La cuenta tiene actividad registrada en la bitácora.';
    END IF;

    SELECT COUNT(*) INTO v_total
    FROM Audit_Log
    WHERE Tabla_Afectada = 'Usuarios' AND ID_Registro = p_id AND Accion <> 'CREAR';
    IF v_total > 0 THEN
        SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'La cuenta tiene historial de mantenimiento en la bitácora.';
    END IF;

    OPEN cur_fk;
    fk_loop: LOOP
        FETCH cur_fk INTO v_tabla, v_columna;
        IF v_fin = 1 THEN
            LEAVE fk_loop;
        END IF;

        SET @sgln_delete_sql = CONCAT(
            'SELECT COUNT(*) INTO @sgln_delete_count FROM `',
            REPLACE(v_tabla, '`', '``'), '` WHERE `',
            REPLACE(v_columna, '`', '``'), '` = ?');
        SET @sgln_delete_id = p_id;
        PREPARE sgln_delete_stmt FROM @sgln_delete_sql;
        SET v_preparado = TRUE;
        EXECUTE sgln_delete_stmt USING @sgln_delete_id;
        DEALLOCATE PREPARE sgln_delete_stmt;
        SET v_preparado = FALSE;

        IF COALESCE(@sgln_delete_count, 0) > 0 THEN
            CLOSE cur_fk;
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'La cuenta tiene registros relacionados en otras tablas.';
        END IF;
    END LOOP;
    CLOSE cur_fk;

    SET v_fin = 0;
    OPEN cur_referencias;
    referencias_loop: LOOP
        FETCH cur_referencias INTO v_tabla, v_columna;
        IF v_fin = 1 THEN
            LEAVE referencias_loop;
        END IF;

        SET @sgln_delete_sql = CONCAT(
            'SELECT COUNT(*) INTO @sgln_delete_count FROM `',
            REPLACE(v_tabla, '`', '``'), '` WHERE CAST(`',
            REPLACE(v_columna, '`', '``'), '` AS CHAR) = ? OR CAST(`',
            REPLACE(v_columna, '`', '``'), '` AS CHAR) = ?');
        SET @sgln_delete_usuario = v_usuario;
        SET @sgln_delete_nombre = v_nombre;
        PREPARE sgln_delete_stmt FROM @sgln_delete_sql;
        SET v_preparado = TRUE;
        EXECUTE sgln_delete_stmt USING @sgln_delete_usuario, @sgln_delete_nombre;
        DEALLOCATE PREPARE sgln_delete_stmt;
        SET v_preparado = FALSE;

        IF COALESCE(@sgln_delete_count, 0) > 0 THEN
            CLOSE cur_referencias;
            SIGNAL SQLSTATE '45000'
                SET MESSAGE_TEXT = 'La cuenta tiene referencias textuales históricas en otras tablas.';
        END IF;
    END LOOP;
    CLOSE cur_referencias;

    DELETE FROM Usuarios WHERE ID = p_id;
    INSERT INTO Audit_Log (Usuario, Accion, Tabla_Afectada, ID_Registro, Detalle)
    VALUES (v_actor, 'ELIMINAR', 'Usuarios', p_id,
            'Cuenta eliminada tras validar historial y referencias.');

    /* No dejar variables de sesión ni SQL dinámico en conexiones reutilizables del pool. */
    SET @sgln_delete_sql = NULL;
    SET @sgln_delete_count = NULL;
    SET @sgln_delete_id = NULL;
    SET @sgln_delete_usuario = NULL;
    SET @sgln_delete_nombre = NULL;

    COMMIT;
END ;;
DELIMITER ;
/*!50003 SET sql_mode              = @saved_sql_mode */ ;
/*!50003 SET character_set_client  = @saved_cs_client */ ;
/*!50003 SET character_set_results = @saved_cs_results */ ;
/*!50003 SET collation_connection  = @saved_col_connection */ ;
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;

-- Dump completed on 2026-11-29 16:42:56
