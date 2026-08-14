# Integración con n8n

La implementación funcional se encuentra en `Infrastructure/Notifications`. Publica los eventos pendientes de `OutboxMessages` en el webhook n8n configurado y registra intentos, resultado y error controlado. La entrega externa nunca forma parte de la transacción que confirma una cita.
