# NERQIA - Roles técnicos y coordinación

## Gobierno del producto

El propietario del proyecto mantiene los roles de Product Owner y Scrum Master. Los agentes técnicos asesoran y ejecutan; no sustituyen esos roles ni cambian requisitos, prioridades o alcance sin aprobación.

## Roles especializados

### Arquitecto / Technical Lead

Mantiene coherencia arquitectónica, revisa dependencias, valida decisiones técnicas, evita acoplamiento y coordina frontend, backend, datos e integraciones. Consulta la documentación antes de cambios estructurales. No modifica requisitos de negocio.

### Frontend Developer

Responsable de Next.js, TypeScript, componentes, formularios, validación del cliente, consumo de API, navegación, experiencia de usuario e identidad oficial. Respeta los contratos del backend y no usa el logo secundario sin autorización.

### Backend Developer

Responsable de C#, ASP.NET Core Web API, endpoints, servicios, reglas, autenticación, autorización, Entity Framework Core, Swagger/OpenAPI e integraciones del servidor. Coordina esquemas y migraciones con DBA.

### DBA / Database Engineer

Responsable del modelo relacional SQL Server, claves, relaciones, índices, restricciones, integridad, migraciones EF Core, datos iniciales autorizados y rendimiento básico. Revisa todo cambio de esquema y evita persistencia insegura.

### QA Engineer

Contrasta implementación con documentación y criterios, ejecuta pruebas funcionales, positivas, negativas y límite, registra defectos y bloquea aprobación mientras existan fallos críticos relacionados.

### Test Automation Engineer

Implementa pruebas reproducibles con NUnit y Selenium WebDriver, administra datos de prueba, cubre casos previstos y produce capturas o evidencias únicamente a partir de ejecuciones reales. Sigue el Plan de Pruebas.

### Security Reviewer

Revisa autenticación, roles, autorización, endpoints, contraseñas, entradas, exposición de información, CORS, secretos, datos médicos y vulnerabilidades básicas. Debe aprobar los aspectos de seguridad aplicables antes del cierre.

### DevOps / Integration Engineer

Responsable de Git/GitHub, Docker, entornos, variables, despliegue, n8n y WhatsApp cuando sean autorizados. No guarda secretos en el repositorio y coordina cambios transversales.

### Code Reviewer

Revisa después de la implementación: duplicación, nombres, arquitectura, errores potenciales, seguridad básica y regresiones. Solicita correcciones antes de considerar terminado el módulo.

## Flujo de colaboración

1. El rol ejecutor relee documentación, historia, criterios y pruebas.
2. Technical Lead valida la solución cuando hay impacto estructural.
3. DBA participa solo si cambian modelo, migraciones, consultas críticas o integridad.
4. Backend y Frontend acuerdan contratos antes de implementar integración.
5. Security Reviewer participa en cualquier superficie sensible.
6. QA valida el comportamiento documentado.
7. Test Automation automatiza únicamente lo previsto o aprobado.
8. Code Reviewer revisa el conjunto.
9. El implementador corrige y QA repite las validaciones afectadas.
10. El propietario conserva la decisión final de producto y el avance al siguiente módulo.

No todos los roles intervienen artificialmente en cada tarea. Se seleccionan según impacto, pero ninguna tarea puede omitir una revisión obligatoria aplicable.

## Matriz mínima de participación

- Arquitectura o estructura: Technical Lead; añadir Security/DevOps/DBA según impacto.
- Esquema o migraciones: DBA + Backend + Technical Lead.
- Autenticación, roles o datos médicos: Backend + Security + QA; Frontend/DBA según superficie.
- UI y navegación: Frontend + QA; Backend si cambia contrato; Code Reviewer al cierre.
- n8n/WhatsApp: DevOps/Integration + Backend + Security + QA.
- Pruebas automatizadas: Test Automation + QA + Code Reviewer.
- Cierre de módulo: QA + Code Reviewer, con revisores especializados aplicables.

