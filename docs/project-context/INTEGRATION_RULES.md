# NERQIA - Reglas de integraciones y entorno

## API interna

- ASP.NET Core Web API expone los contratos consumidos por Next.js.
- OpenAPI/Swagger documenta y permite validar endpoints.
- Frontend debe respetar contratos aprobados; los cambios incompatibles requieren coordinación entre Technical Lead, Backend y Frontend.

## n8n y WhatsApp

- n8n orquesta recordatorios de citas.
- WhatsApp Business API es el canal oficial de mensajería.
- No crear todavía workflows ni configurar credenciales.
- Al abordar el módulo, definir datos mínimos, autenticación, privacidad, manejo de fallos, reintentos y evidencia real.
- No incluir información médica sensible innecesaria en mensajes o logs.

## ARS simulada

- No integrar servicios oficiales de ARS.
- Usar exclusivamente datos ficticios controlados para afiliación, cobertura, copago y autorización.
- Mantener visible la diferencia documental de RF-17 hasta aclaración del propietario.

## Entornos y Docker

- Docker es tecnología oficial, pero su arquitectura y configuración todavía no están aprobadas.
- Variables de entorno y secretos no se versionan con valores reales.
- DevOps/Integration Engineer coordina cambios con Technical Lead, Backend, DBA y Security según el impacto.

## GitHub y Jira

Son herramientas oficiales de trazabilidad, pero no realizar escrituras, commits, pushes ni actualizaciones externas sin autorización de la etapa correspondiente.

