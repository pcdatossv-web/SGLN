# Manual de usuario — SGLN

**Sistema de Gestión Legal y Notarial**  
**Edición:** 1.0 — guía operativa del estado funcional documentado en el repositorio  
**Ámbito:** aplicación de escritorio Windows, VB.NET WinForms y MySQL.

> **Importante:** SGLN es una herramienta de gestión. No sustituye el criterio profesional, la revisión jurídica, la verificación de plazos ni los procedimientos oficiales. Antes de utilizar información en un expediente real, revise los datos y documentos originales.

## 1. Objetivo y alcance

SGLN centraliza la gestión de clientes, entidades legales, casos y plazos, documentos, protocolo notarial, cumplimiento LDA/FT y solicitudes ARCO, auditoría y administración del sistema.

Las opciones visibles dependen del rol y de los permisos asignados. Que una opción no aparezca no significa necesariamente que el módulo no exista: puede estar restringida para la cuenta actual.

## 2. Iniciar y cerrar sesión

1. Ejecute SGLN desde el equipo autorizado.
2. En la pantalla de acceso, escriba su usuario y contraseña.
3. Si es la primera instalación, complete el asistente de creación del primer administrador que presenta el sistema. Proteja sus credenciales y no comparta esa cuenta para el trabajo diario.
4. Si el acceso es rechazado, compruebe usuario, contraseña y disponibilidad de la conexión con MySQL. No intente modificar directamente las tablas para saltarse el control de acceso.
5. Para cambiar su contraseña, use **Archivo → Cambiar mi clave**.
6. Para terminar temporalmente, use **Archivo → Cerrar sesión**. Para cerrar la aplicación, use **Archivo → Salir**.

La aplicación vuelve a validar la sesión y los permisos al entrar en los formularios y al recuperar el foco. Si una cuenta pierde autorización, el formulario puede cerrarse o dejar de permitir operaciones.

## 3. Panel de control

Al iniciar sesión aparece el panel principal, con:
- Usuario, rol y nivel de acceso.
- Resumen de alertas y pendientes.
- Listado de alertas, búsqueda y actualización manual.
- Fecha de actualización y notas de estado.

El panel actualiza las alertas periódicamente mientras la ventana está activa. Si aparece un error de actualización, los datos anteriores no deben utilizarse como información vigente: revise la conexión y vuelva a actualizar.

Los vencimientos calculados son referencias de trabajo. **El profesional responsable debe confirmar el cómputo legal y la fecha aplicable.** La IA/OCR no determina plazos ni sustituye la revisión jurídica.

## 4. Menú principal

| Menú | Opción | Uso |
|---|---|---|
| Archivo | Cambiar mi clave | Actualizar la contraseña de la cuenta actual |
| Archivo | Cerrar sesión / Salir | Finalizar sesión o cerrar SGLN |
| Módulos | Clientes y debida diligencia | Registrar y consultar clientes; revisar alertas de debida diligencia |
| Módulos | Entidades legales | Registrar entidades y sus representantes |
| Módulos | Casos y plazos procesales | Gestionar casos, actuaciones y fechas de vencimiento |
| Módulos | Protocolo notarial | Gestionar libros, instrumentos, comparecientes, testimonios e índice |
| Módulos | Documentos | Importar, consultar, abrir y verificar documentos |
| Módulos | Cumplimiento LDA/FT y ARCO | Gestionar operaciones de cumplimiento y solicitudes ARCO |
| Módulos | Auditoría | Consultar eventos registrados |
| Herramientas | Configuración y respaldos | Parámetros, feriados y operaciones de respaldo disponibles para el rol |
| Herramientas | Usuarios | Administrar cuentas |
| Herramientas | Roles y permisos | Administrar perfiles y autorizaciones |
| Ayuda | Acerca de | Información de la aplicación |

## 5. Clientes y debida diligencia

1. Abra **Módulos → Clientes y debida diligencia**.
2. Use los campos de búsqueda para localizar un registro existente.
3. Para registrar una persona, seleccione **Nuevo**, complete los datos solicitados y revise cuidadosamente identificación y datos de contacto.
4. Seleccione **Guardar** y compruebe que el registro aparezca en el listado.
5. Para modificar, seleccione primero el cliente y actualice los campos permitidos.
6. Use **Desactivar** cuando corresponda; no cree duplicados para reemplazar un registro existente.
7. Revise las alertas de debida diligencia que muestre el formulario y atienda los pendientes según el procedimiento interno.

La desactivación no equivale a borrar el historial. Mantenga la documentación que respalde la relación y las verificaciones efectuadas.

## 6. Entidades legales

1. Abra **Módulos → Entidades legales**.
2. Busque antes de crear para evitar duplicados.
3. Seleccione **Nuevo**, complete la identificación y los datos de la entidad y guarde.
4. Seleccione la entidad y utilice las acciones de representantes para agregar o quitar las relaciones correspondientes.
5. Verifique que cada representante esté vinculado a la entidad correcta.
6. Use **Desactivar** cuando proceda, conservando la trazabilidad histórica.

## 7. Casos y plazos procesales

1. Abra **Módulos → Casos y plazos procesales**.
2. Busque un caso o seleccione **Nuevo** para crear uno.
3. Complete la información del expediente y guarde.
4. Para registrar una actuación, seleccione el caso y capture el tipo de actuación y la fecha que corresponda.
5. Presione **Calcular** para obtener una fecha de vencimiento referencial.
6. Revise el resultado contra la normativa, calendario aplicable, feriados y constancias del expediente.
7. Solo después de esa revisión use **Confirmar plazo**.
8. Cuando exista evidencia de cumplimiento, use **Marcar cumplida** y conserve el soporte documental.

No confirme automáticamente una fecha propuesta por el sistema. Si el tipo de actuación o la regla aplicable no aparece en el catálogo, solicite su revisión administrativa antes de registrar un plazo definitivo.

## 8. Documentos

1. Abra **Módulos → Documentos**.
2. Use **Buscar** para localizar documentos existentes o **Limpiar filtro** para restablecer la búsqueda.
3. Seleccione **Importar** y elija el archivo que corresponda al expediente.
4. Complete los metadatos solicitados y confirme la operación.
5. Seleccione un documento del listado para usar **Abrir**, **Actualizar** o las acciones disponibles.
6. Use **Verificar** para comprobar la integridad del archivo mediante su huella digital (hash).
7. **Copiar hash** permite copiar el valor para cotejo o registro.
8. La acción de procesamiento IA, cuando esté habilitada para el rol y el entorno, debe tratarse como apoyo: revise manualmente todo resultado y no lo considere una conclusión jurídica.

Mantenga los archivos originales en ubicaciones autorizadas. No cambie manualmente los nombres o rutas internas administradas por SGLN ni intente abrir rutas ajenas al repositorio documental.

## 9. Protocolo notarial

### 9.1 Libros

1. Abra **Módulos → Protocolo notarial**.
2. Seleccione un libro existente en el selector o en la pestaña/listado de libros.
3. Para crear uno, seleccione **Nuevo libro**, capture número, año de vigencia y fechas de autorización/vencimiento y guarde.
4. Revise que el libro seleccionado y sus datos correspondan al protocolo físico autorizado.

### 9.2 Instrumentos y comparecientes

1. Seleccione el libro correcto.
2. En la sección de instrumentos, cree un instrumento e indique número de escritura, fecha y hora de otorgamiento, folios y objeto del acto.
3. Guarde el instrumento.
4. Selecciónelo y agregue los comparecientes desde el catálogo de clientes, indicando su calidad (por ejemplo, otorgante, favorecido, testigo o intérprete).
5. Compruebe identidad, calidad y orden de comparecencia antes de continuar.

### 9.3 Redacción versionada

1. Seleccione el instrumento correcto y abra la pestaña **Redacción de escritura**.
2. Escriba o pegue el texto completo en el editor. Los documentos de prueba RTF de `SGLN/Pruebas/Notarial` sirven como material de ensayo; no son documentos jurídicos válidos.
3. Seleccione **Guardar contenido** para crear una versión.
4. Las versiones guardadas son históricas e inmutables. Para corregir el texto, genere una nueva versión; no sobrescriba una versión anterior.
5. Compruebe el número de versión y la huella SHA-256 que muestra el sistema.
6. La redacción puede quedar bloqueada por las reglas de estado del instrumento o por la expedición de testimonios.

### 9.4 Vista previa

1. Con el instrumento y versión correctos, seleccione **Vista previa**.
2. La vista intenta cargar el perfil de la impresora predeterminada de Windows. Si ese perfil contiene medidas válidas, adapta la proporción de la hoja, el área de texto, márgenes, desplazamientos e interlineado a esos valores.
3. Revise texto, acentos, párrafos, negritas, saltos y continuidad entre folios.
4. Use **Anterior** y **Siguiente** para recorrer las páginas.
5. Si no existe un perfil válido, se muestra una hoja esquemática de referencia. Las líneas son guías de pantalla y nunca se imprimen.
6. La vista previa no certifica la alineación física ni habilita por sí misma la impresión.

### 9.5 Calibración e impresión en papel protocolo

1. Abra **Calibrar papel** desde el formulario de protocolo.
2. Seleccione la impresora Windows que realmente utilizará.
3. Capture únicamente dimensiones, márgenes, desplazamientos e interlineado medidos en el papel físico y en esa impresora.
4. Guarde el perfil como borrador mientras no se haya realizado y validado la calibración física.

**Estado actual documentado:** el formulario guarda perfiles locales por impresora, pero los guarda como borrador y no habilita impresión física definitiva. No suponga tamaño de papel, DPI, márgenes ni desplazamientos. No imprima sobre papel protocolo oficial para hacer pruebas no calibradas. La impresión final deberá enviar únicamente el texto de la escritura; las líneas, sellos y fondos preimpresos no deben ser generados por SGLN.

### 9.6 Testimonios, cierre, entrega e índice

Las operaciones de testimonios, cierre y entrega están sujetas a permisos y reglas de estado. Seleccione siempre el libro e instrumento correctos, verifique folios y datos antes de confirmar y conserve la constancia correspondiente. La generación/exportación del índice debe revisarse antes de utilizarlo como registro oficial. SGLN no sustituye la presentación física o electrónica ante la autoridad competente.

## 10. Cumplimiento LDA/FT y ARCO

1. Abra **Módulos → Cumplimiento LDA/FT y ARCO**.
2. Utilice los listados y filtros para localizar operaciones o solicitudes.
3. Para una operación, seleccione **Nueva operación**, complete los datos requeridos y guarde.
4. Revise las alertas de umbral y los datos de la operación. Use la acción de reporte únicamente cuando corresponda y después de la revisión responsable.
5. Para una solicitud ARCO, seleccione la sección correspondiente, registre la solicitud y sus datos, y actualice su estado mediante las acciones disponibles.
6. Documente la respuesta y el soporte de atención.

Los indicadores automáticos son controles de apoyo y deben ser revisados por el responsable de cumplimiento.

## 11. Auditoría

Abra **Módulos → Auditoría** si su rol tiene permiso. Utilice filtros y rangos disponibles para revisar quién ejecutó una operación y cuándo. La auditoría es de consulta y trazabilidad; no debe alterarse directamente en la base de datos.

## 12. Usuarios, roles y permisos

### Usuarios
1. Abra **Herramientas → Usuarios**.
2. Seleccione **Nuevo** para crear una cuenta y asigne el rol apropiado.
3. Guarde y comunique las credenciales por un canal seguro.
4. Use **Restablecer** según el procedimiento interno cuando corresponda.
5. Use **Desactivar/Reactivar** para controlar el acceso.
6. La eliminación definitiva, si está disponible, está sujeta a validaciones estrictas y no debe utilizarse para borrar historial operativo.

### Roles y permisos
1. Abra **Herramientas → Roles y permisos**.
2. Seleccione un rol o cree uno nuevo.
3. Asigne solo los permisos necesarios para las funciones del puesto.
4. Guarde y compruebe el acceso con una cuenta de prueba de ese rol.

No retire los permisos esenciales de la cuenta administrativa protegida ni comparta cuentas entre personas.

## 13. Configuración y respaldos

El acceso depende de permisos específicos. En este módulo se administran los parámetros disponibles, los feriados utilizados por cálculos de días hábiles y las funciones de respaldo habilitadas.

Antes de un respaldo:
- Verifique que la ruta de destino sea accesible y esté protegida.
- Compruebe espacio suficiente.
- No interrumpa la operación mientras se genera el archivo.
- Revise el mensaje de resultado y la existencia del archivo.
- Mantenga copias protegidas y separadas del equipo principal.

La restauración debe ejecutarse únicamente mediante el procedimiento autorizado y después de verificar el respaldo. No restaure sobre una base de producción sin autorización y plan de contingencia.

## 14. Recomendaciones de operación segura

- Utilice una cuenta individual y cierre sesión al dejar el equipo.
- Revise identidad, fechas, folios, nombres y calidades antes de guardar.
- Busque antes de crear para evitar duplicados.
- No modifique registros directamente en MySQL.
- No comparta contraseñas ni archivos con datos personales por canales no autorizados.
- Conserve soportes y documentos fuente.
- Confirme manualmente cálculos legales y resultados asistidos por IA/OCR.
- Pruebe cambios y nuevas versiones primero en el entorno de pruebas.
- Mantenga la base de producción separada y limpia durante la instalación inicial.

## 15. Solución de problemas frecuentes

| Situación | Acción recomendada |
|---|---|
| No aparece un módulo | Solicite al administrador que revise el rol y los permisos del usuario |
| No puede guardar | Compruebe campos obligatorios, estado del registro y permisos; copie el mensaje exacto |
| No carga un listado | Verifique conexión MySQL, actualice el formulario y registre el error |
| Un plazo no coincide | No lo confirme; revise fecha inicial, actuación, calendario, feriados y regla legal |
| No se puede verificar/abrir un documento | Compruebe que el archivo fue importado correctamente y que la ruta administrada está disponible |
| No puede redactar una versión | Revise que seleccionó el instrumento correcto, que está vigente y que tiene permiso |
| La vista previa no coincide con el papel | Es una vista referencial; la impresión física requiere calibración específica |
| Calibración guardada no habilita impresión | Es el comportamiento esperado mientras el perfil permanezca como borrador |
| Error inesperado | Anote módulo, operación, mensaje completo y pasos para reproducirlo; envíelo al administrador |

## 16. Documentación complementaria

- [Diagrama general de flujo del sistema](DIAGRAMA_FLUJO_SGLN.md)
- [Guía de pruebas notariales](../SGLN/Pruebas/Notarial/LEEME_Pruebas_Notariales.md)
- [Guía de respaldo y restauración](../SGLN/Scripts/GUIA_RESPALDO_RESTAURACION.md)

---

**Nota de versión:** este manual describe las funciones identificadas en el código del repositorio. Los nombres exactos de botones pueden variar ligeramente según la versión compilada y los permisos del usuario. Se actualizará conforme se habiliten nuevas funciones, especialmente el motor de impresión física notarial.
