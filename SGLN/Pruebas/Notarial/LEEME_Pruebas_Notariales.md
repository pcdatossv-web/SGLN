# Paquete de pruebas notariales SGLN

**Uso exclusivo de desarrollo y validación.** Todos los nombres, operaciones, inmuebles, cantidades y circunstancias de los documentos son ficticios. Los archivos no son modelos jurídicos, no tienen validez legal y no deben firmarse, protocolizarse ni utilizarse en trámites.

## Objetivo

Crear desde la interfaz de SGLN un libro de pruebas, comparecientes e instrumentos. Después cargar los archivos RTF de esta carpeta en la pestaña **Redacción de escritura**. Así se ejercitan los permisos, validaciones, auditoría, guardado versionado y vista previa de la aplicación, en lugar de insertar directamente registros por SQL y saltarse esas reglas.

## Preparación segura

1. Trabajar únicamente en la base de desarrollo actual `sgln_sv`, como se acordó.
2. No ejecutar scripts de inserción masiva ni borrar registros existentes.
3. En **Clientes**, crear los clientes de prueba que falten. Usar los nombres distintivos siguientes; no introducir DUI, NIT, teléfonos, direcciones ni correos reales.

| Nombre | Apellido | Uso |
|---|---|---|
| PRUEBA SGLN ANA | COMPRAVENTA DEMOSTRACION | Otorgante de compraventa |
| PRUEBA SGLN CARLOS | COMPRAVENTA SIMULACION | Favorecido de compraventa |
| PRUEBA SGLN ELENA | ARRENDAMIENTO DEMO | Otorgante de arrendamiento |
| PRUEBA SGLN MARIO | ARRENDAMIENTO SIMULADO | Favorecido de arrendamiento |
| PRUEBA SGLN LUCIA | MUTUO DEMOSTRACION | Otorgante de mutuo |
| PRUEBA SGLN PEDRO | MUTUO SIMULACION | Favorecido de mutuo |
| PRUEBA SGLN SOFIA | PODER DEMOSTRACION | Otorgante del poder |
| PRUEBA SGLN RAUL | PODER SIMULACION | Favorecido/apoderado de prueba |

Si un cliente con el mismo nombre ya existe, reutilizarlo solo si es claramente un registro de esta tanda. No modificar clientes reales para convertirlos en pruebas.

## Crear el libro de prueba

En **Protocolo**, crear un libro con número **9901** y año **2026**, autorización **01/01/2026**, vencimiento **31/12/2026**. Si ese número ya existe, usar otro número libre claramente identificable como prueba (por ejemplo, 9902). Mantenerlo en estado **Vigente**. No cerrar ni entregar este libro durante las pruebas de redacción.

## Crear los cuatro instrumentos

Crear cuatro instrumentos desde la interfaz, utilizando el siguiente objeto de acto. La aplicación debe proponer los siguientes números de escritura y folios disponibles; aceptar la sugerencia si está libre. No forzar folios que se solapen con escrituras ya existentes.

| Escritura | Objeto del acto | Compareciente 1 | Calidad | Compareciente 2 | Calidad | Archivo RTF |
|---|---|---|---|---|---|---|
| 1 | PRUEBA SGLN - Compraventa ficticia | PRUEBA SGLN ANA COMPRAVENTA DEMOSTRACION | Otorgante | PRUEBA SGLN CARLOS COMPRAVENTA SIMULACION | Favorecido | `01_Compraventa_Prueba.rtf` |
| 2 | PRUEBA SGLN - Arrendamiento ficticio | PRUEBA SGLN ELENA ARRENDAMIENTO DEMO | Otorgante | PRUEBA SGLN MARIO ARRENDAMIENTO SIMULADO | Favorecido | `02_Arrendamiento_Prueba.rtf` |
| 3 | PRUEBA SGLN - Mutuo ficticio | PRUEBA SGLN LUCIA MUTUO DEMOSTRACION | Otorgante | PRUEBA SGLN PEDRO MUTUO SIMULACION | Favorecido | `03_Mutuo_Prueba.rtf` |
| 4 | PRUEBA SGLN - Poder administrativo ficticio | PRUEBA SGLN SOFIA PODER DEMOSTRACION | Otorgante | PRUEBA SGLN RAUL PODER SIMULACION | Favorecido | `04_Poder_Prueba.rtf` |

Usar como fecha/hora de otorgamiento la fecha actual permitida por el formulario. Registrar cada compareciente con su calidad correspondiente.

## Cargar el contenido RTF

Para cada instrumento:

1. Seleccionarlo en la lista del protocolo.
2. Abrir el archivo RTF correspondiente con WordPad, Word u otro editor compatible.
3. Seleccionar todo el contenido y copiarlo.
4. En SGLN, abrir **Redacción de escritura** y pegar el contenido en el editor enriquecido.
5. Guardar la primera versión.
6. Pulsar **Vista previa protocolo** y revisar el texto.
7. Hacer un cambio pequeño en una copia de prueba (por ejemplo, agregar una frase al final), guardar una segunda versión y comprobar que la versión anterior aparece en el historial como solo lectura.
8. Volver a seleccionar la versión actual y confirmar que el contenido íntegro se conserva.

## Matriz de validación

- **Integridad RTF:** títulos en negrita, párrafos y espaciado deben mantenerse al guardar y volver a cargar.
- **Versionado:** la segunda edición crea una versión nueva; no sobrescribe la primera.
- **Hash:** el hash de cada versión cambia cuando cambia el contenido y permanece igual al recargar una versión sin modificarla.
- **Cambios sin guardar:** al cambiar de instrumento o versión, la aplicación debe pedir guardar, descartar o cancelar.
- **Extensión:** comprobar que el texto largo no se pierde ni se superpone.
- **Folios:** revisar que los intervalos asignados no se crucen y que el libro permanezca vigente.
- **Comparecientes:** verificar que cada instrumento muestra las dos calidades asignadas.
- **Permisos:** repetir consulta con un usuario sin `protocolo.gestionar`; debe poder consultar según su rol, pero no redactar ni guardar.
- **Testimonio:** solo después de terminar las pruebas de edición, si se desea validar expedición, registrar un primer testimonio de una escritura de prueba. La expedición bloquea modificaciones posteriores del contenido y de comparecientes, por diseño.

## Alcance conocido de la vista previa actual

La vista previa de esta fase es **esquemática y referencial**. Aunque el editor conserva RTF, la vista previa actual toma texto plano y todavía no reproduce de forma fiel todos los estilos ni implementa una paginación tipográfica definitiva. Por tanto, esta tanda permite comprobar carga, guardado, versiones, integridad del texto y una primera aproximación de distribución; no certifica alineación física ni está lista para impresión sobre papel protocolo.

La impresión definitiva seguirá deshabilitada hasta completar renderizado RTF, paginación, calibración con papel físico y una prueba controlada de impresora. La salida de impresión no deberá dibujar el fondo ni las líneas del papel protocolo.

## Datos de prueba y producción

Estos registros se mantienen identificados como pruebas en la base de desarrollo. No ejecutar una limpieza SQL general ni eliminar datos manualmente: el historial de auditoría y las relaciones deben preservarse. La instalación de producción se realizará sobre una base nueva y vacía de datos operativos, con los catálogos y el usuario administrador inicial que requiere el sistema.
