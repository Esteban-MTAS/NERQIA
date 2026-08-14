# Preparación de WhatsApp Business API

La integración utiliza la plataforma oficial WhatsApp Cloud API de Meta, orquestada desde n8n y el backend de NERQIA mediante una outbox transaccional.

Antes de habilitarla en cada entorno se deben configurar:

- cuenta empresarial y número habilitado por Meta;
- aplicación oficial y permisos mínimos necesarios;
- plantillas de mensajes aprobadas cuando corresponda;
- webhook HTTPS con verificación;
- almacenamiento seguro de tokens fuera del repositorio;
- `NERQIA_N8N_ENABLED=true` para activar el procesador periódico;
- `WHATSAPP_PHONE_NUMBER_ID` y `WHATSAPP_ACCESS_TOKEN` como secretos del entorno;
- el workflow `workflows/appointment-notifications.json` importado y activo;
- datos mínimos administrativos de cita; nunca diagnóstico, observaciones ni indicaciones;
- trazabilidad y reintentos desde `OutboxMessages`.

El backend también permite a un administrador ejecutar manualmente el procesamiento pendiente mediante `POST /api/admin/notifications/dispatch`. Este archivo y el workflow no contienen tokens, identificadores ni credenciales reales.
