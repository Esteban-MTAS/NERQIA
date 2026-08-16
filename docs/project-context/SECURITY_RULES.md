# NERQIA - Reglas de seguridad

## Controles obligatorios

- ASP.NET Core Identity para gestión segura de identidad y hash de contraseñas.
- JWT conforme al contrato de autenticación que se apruebe para la API.
- Autorización por los roles oficiales: Paciente, Médico, Recepcionista y Administrador.
- Protección del backend incluso cuando la interfaz oculte acciones.
- Validación de entradas en el backend antes de procesar o persistir.
- Privacidad de datos médicos, consultas e historial según propiedad y rol.
- Mensajes de autenticación y errores sin exposición de información sensible.
- Integridad contra citas duplicadas para un mismo médico, fecha y horario.
- El rol Recepcionista solo puede consultar datos administrativos básicos de pacientes y citas y ejecutar las transiciones operativas autorizadas; nunca recibe diagnósticos, indicaciones ni historial clínico completo.
- El médico solo puede registrar consultas sobre sus propias citas y consultar historiales cuando existe relación asistencial con el paciente.
- El paciente solo puede leer su propio historial y su propia afiliación ARS simulada.
- Los fallos de n8n o WhatsApp se aíslan mediante outbox y nunca modifican el resultado de una operación clínica o de agenda ya confirmada.

## Secretos y datos

- Nunca guardar contraseñas en texto plano.
- Nunca versionar tokens, credenciales, secretos o archivos de entorno con valores reales.
- No utilizar datos médicos personales reales en desarrollo, pruebas, capturas o demostraciones.
- Los datos ficticios de ARS solo pueden representar la simulación académica definida.
- Revisar logs y evidencias para evitar filtraciones.

## Revisión obligatoria

Security Reviewer debe intervenir antes de cerrar funcionalidades de autenticación, roles, endpoints protegidos, historial, datos médicos, CORS, secretos, n8n o WhatsApp. Un hallazgo crítico impide declarar terminada la historia.

## Decisiones pendientes

Política concreta de CORS, almacenamiento de secretos, expiración/renovación de tokens, auditoría y configuración por entorno deben definirse al diseñar el módulo correspondiente; no inventarlas anticipadamente.
