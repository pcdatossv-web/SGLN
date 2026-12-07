# Diagrama general de flujo — SGLN

Este diagrama representa el recorrido funcional principal. Las opciones y operaciones se filtran por rol y permiso. Las decisiones jurídicas y de cumplimiento permanecen bajo revisión humana.

```mermaid
flowchart TD
    A([Inicio]) --> B[Ejecutar SGLN]
    B --> C[Autenticación]
    C --> D{¿Credenciales válidas?}
    D -- No --> E[Mostrar rechazo / revisar conexión]
    E --> C
    D -- Sí --> F[Validar sesión y permisos]
    F --> G[Panel de control]
    G --> H{Seleccionar módulo}

    H --> I[Clientes y debida diligencia]
    I --> I1[Buscar / crear / actualizar cliente]
    I1 --> I2[Revisar alertas y datos]
    I2 --> G

    H --> J[Entidades legales]
    J --> J1[Registrar entidad]
    J1 --> J2[Asociar representantes]
    J2 --> G

    H --> K[Casos y plazos]
    K --> K1[Crear o localizar caso]
    K1 --> K2[Registrar actuación]
    K2 --> K3[Calcular fecha referencial]
    K3 --> K4[Revisión profesional]
    K4 --> K5{¿Fecha confirmada?}
    K5 -- No --> K2
    K5 -- Sí --> K6[Confirmar plazo / seguimiento]
    K6 --> G

    H --> L[Documentos]
    L --> L1[Importar / consultar documento]
    L1 --> L2[Verificar hash / abrir]
    L2 --> L3[Revisión humana del contenido]
    L3 --> G

    H --> M[Protocolo notarial]
    M --> M1[Seleccionar o crear libro]
    M1 --> M2[Crear instrumento]
    M2 --> M3[Asociar comparecientes]
    M3 --> M4[Redactar contenido]
    M4 --> M5[Guardar nueva versión inmutable]
    M5 --> M6[Vista previa y revisión]
    M6 --> M7[Calibración física pendiente]
    M7 --> M8[Impresión final solo tras validación de perfil]
    M8 --> M9[Testimonios / cierre / entrega / índice]
    M9 --> G

    H --> N[Cumplimiento LDA/FT y ARCO]
    N --> N1[Registrar operación o solicitud]
    N1 --> N2[Evaluación y alertas]
    N2 --> N3[Revisión responsable]
    N3 --> N4[Responder / reportar / dar seguimiento]
    N4 --> G

    H --> O[Auditoría]
    O --> O1[Consultar eventos]
    O1 --> G

    H --> P[Herramientas administrativas]
    P --> P1[Usuarios / roles / permisos]
    P1 --> P2[Configuración / feriados / respaldos]
    P2 --> G

    G --> Q{¿Cerrar sesión?}
    Q -- No --> H
    Q -- Sí --> R[Invalidar sesión]
    R --> S([Fin])
```

## Reglas transversales

- Cada módulo valida permisos; ocultar una opción del menú no es la única barrera.
- Las fechas de vencimiento son propuestas que requieren confirmación profesional.
- Los resultados de IA/OCR requieren revisión humana.
- Las versiones de redacción se conservan como historial inmutable.
- La vista previa del papel protocolo es referencial; el perfil físico debe calibrarse por impresora y papel antes de autorizar impresión.
- Las operaciones relevantes quedan sujetas a trazabilidad y auditoría.
