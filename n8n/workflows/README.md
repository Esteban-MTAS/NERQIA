# Workflows de n8n

Este directorio contiene exportaciones revisadas de workflows de NERQIA.

- `appointment-notifications.json` recibe eventos de confirmación, recordatorio, reprogramación y cancelación mediante webhook.
- El workflow usa exclusivamente WhatsApp Cloud API oficial de Meta.
- `WHATSAPP_PHONE_NUMBER_ID` y `WHATSAPP_ACCESS_TOKEN` se configuran fuera del repositorio.
- Un error de n8n o WhatsApp devuelve fallo al procesador de outbox; la cita ya confirmada no se revierte y el evento queda pendiente de reintento.
