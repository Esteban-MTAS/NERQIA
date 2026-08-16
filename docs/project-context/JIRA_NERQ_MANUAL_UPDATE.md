# Actualización manual de Jira — proyecto NERQ

Destino confirmado por el propietario: `NERQ` en `matajosue484-1786500799935.atlassian.net`.

La instancia correcta no está autorizada en el conector actual y el navegador solicita inicio de sesión. No se creó ni modificó contenido en `NERQ`. En la instancia antigua se crearon por error `KAN-1` a `KAN-26`; las historias raíz `KAN-1` a `KAN-13` quedaron prefijadas con `[CREADO POR ERROR — ELIMINAR]`. Deben eliminarse junto con sus subtareas.

## Historias y puntos

| Historia | Resumen | SP | Estado verificable |
|---|---|---:|---|
| HU-01 | Registro de paciente | 3 | Finalizado |
| HU-02 | Inicio de sesión y acceso por roles | 5 | Finalizado |
| HU-03 | Gestión de médicos y especialidades | 3 | Finalizado |
| HU-04 | Configuración de disponibilidad médica | 5 | Finalizado |
| HU-05 | Búsqueda por especialidad | 3 | Finalizado |
| HU-06 | Reservación de cita | 8 | Finalizado |
| HU-07 | Cancelación y agenda de citas | 3 | Finalizado |
| HU-08 | Registro de consulta | 5 | Finalizado |
| HU-09 | Historial médico | 5 | Finalizado |
| HU-10 | Validación simulada de ARS | 5 | Finalizado |
| HU-11 | Confirmaciones y recordatorios por WhatsApp | 8 | En curso: envío externo pendiente |
| HU-12 | Panel administrativo | 5 | Finalizado |
| HU-13 | Gestión de recepción y confirmación de llegada | 5 | Finalizado |

## HU-13 para crear

**Historia:** Como recepcionista, quiero gestionar la llegada y las citas del día para coordinar la atención sin acceder a información clínica.

**Criterios de aceptación:**

- Consulto las citas del día y busco pacientes o citas utilizando únicamente información administrativa básica.
- Confirmo la llegada con el estado `Presente` o marco `No asistió` conforme a la fecha y hora autorizadas.
- Reprogramo o cancelo cuando corresponde, con confirmación, trazabilidad y conservación de la cita.
- No accedo a diagnósticos, historial clínico completo ni registro consultas.
- No administro usuarios sensibles ni accedo a funciones exclusivas del Administrador.
- Respeto `Programada → Presente → En consulta → Completada`, y las salidas `Cancelada` y `No asistió`.

## Subtareas exactas para crear

Cada viñeta representa una subtarea independiente. Usar `Finalizado` únicamente donde se indica.

### HU-01

- `HU-01 · Backend/API e Identity` — registro, validaciones y rol Paciente — **Finalizado**.
- `HU-01 · Frontend responsive` — formulario, confirmación y errores controlados — **Finalizado**.
- `HU-01 · Base de datos` — unicidad de correo e Identity — **Finalizado**.
- `HU-01 · Seguridad` — hash y bloqueo de elección de roles privilegiados — **Finalizado**.
- `HU-01 · Pruebas API/NUnit` — válido, duplicado, inválido y hash — **Finalizado**.
- `HU-01 · Selenium/QA` — registro desktop/móvil y regresión — **Finalizado**.

### HU-02

- `HU-02 · Backend/API de sesión` — login, perfil, logout y revocación — **Finalizado**.
- `HU-02 · Frontend por rol` — acceso y navegación diferenciada — **Finalizado**.
- `HU-02 · Persistencia de identidad` — usuarios, roles y sello de seguridad — **Finalizado**.
- `HU-02 · Seguridad y rate limiting` — JWT/cookie, 401/403 y HTTP 429 — **Finalizado**.
- `HU-02 · Pruebas API/NUnit` — credenciales, sesión, roles y límite — **Finalizado**.
- `HU-02 · Selenium/QA` — login/logout y rutas prohibidas — **Finalizado**.

### HU-03

- `HU-03 · Backend/API` — CRUD y desactivación de médicos/especialidades — **Finalizado**.
- `HU-03 · Frontend administrativo` — formularios, estados y confirmaciones — **Finalizado**.
- `HU-03 · Base de datos` — relaciones médico-especialidad y conservación histórica — **Finalizado**.
- `HU-03 · Seguridad` — endpoints exclusivos de Administrador — **Finalizado**.
- `HU-03 · Pruebas API/NUnit` — creación, actualización, duplicados y desactivación — **Finalizado**.
- `HU-03 · Selenium/QA` — catálogo administrativo desktop/móvil — **Finalizado**.

### HU-04

- `HU-04 · Backend/API` — disponibilidad, actualización y validación de solapamientos — **Finalizado**.
- `HU-04 · Frontend médico` — publicación de agenda con fecha/hora — **Finalizado**.
- `HU-04 · Base de datos` — integridad de bloques y médico activo — **Finalizado**.
- `HU-04 · Seguridad` — disponibilidad limitada al médico propietario — **Finalizado**.
- `HU-04 · Pruebas API/NUnit` — válidos, duplicados, pasados y solapados — **Finalizado**.
- `HU-04 · Selenium/QA` — agenda médica responsive — **Finalizado**.

### HU-05

- `HU-05 · Backend/API` — médicos activos por especialidad y slots reales — **Finalizado**.
- `HU-05 · Frontend` — especialidad, médico, fecha y horarios visuales — **Finalizado**.
- `HU-05 · Consultas EF Core` — exclusión de slots ocupados, inactivos o pasados — **Finalizado**.
- `HU-05 · Seguridad` — catálogo de reserva exclusivo del paciente autenticado — **Finalizado**.
- `HU-05 · Pruebas API/NUnit` — filtros y disponibilidad real — **Finalizado**.
- `HU-05 · Selenium/QA` — selección y responsive — **Finalizado**.

### HU-06

- `HU-06 · Backend/API` — reserva transaccional y respuesta de conflicto — **Finalizado**.
- `HU-06 · Frontend` — resumen, confirmación y estado Programada — **Finalizado**.
- `HU-06 · Base de datos` — índice único filtrado y relaciones de la cita — **Finalizado**.
- `HU-06 · Seguridad/concurrencia` — propiedad y doble reserva simultánea — **Finalizado**.
- `HU-06 · Pruebas API/NUnit` — válida, pasada, ocupada y concurrencia — **Finalizado**.
- `HU-06 · Selenium/QA` — reserva desktop/móvil — **Finalizado**.

### HU-07

- `HU-07 · Backend/API` — agenda propia y cancelación lógica — **Finalizado**.
- `HU-07 · Frontend` — cards, estados, filtro y confirmación — **Finalizado**.
- `HU-07 · Base de datos` — CancelledAt, conservación y liberación de slot — **Finalizado**.
- `HU-07 · Seguridad` — paciente y médico limitados a sus citas — **Finalizado**.
- `HU-07 · Pruebas API/NUnit` — cancelación, privacidad y reutilización del horario — **Finalizado**.
- `HU-07 · Selenium/QA` — cancelación y agenda propia — **Finalizado**.

### HU-08

- `HU-08 · Backend/API clínica` — iniciar/completar consulta y validar transiciones — **Finalizado**.
- `HU-08 · Frontend médico` — diagnóstico, observaciones e indicaciones — **Finalizado**.
- `HU-08 · Base de datos` — consulta asociada a cita/paciente/médico/especialidad — **Finalizado**.
- `HU-08 · Seguridad clínica` — solo médico asignado y estados autorizados — **Finalizado**.
- `HU-08 · Pruebas API/NUnit` — flujo positivo, cita ajena y estado inválido — **Finalizado**.
- `HU-08 · Selenium/QA` — Presente → En consulta → Completada — **Finalizado**.

### HU-09

- `HU-09 · Backend/API de historial` — vistas de paciente y médico relacionado — **Finalizado**.
- `HU-09 · Frontend` — historial del paciente y consulta autorizada del médico — **Finalizado**.
- `HU-09 · Consultas EF Core` — trazabilidad y orden por finalización — **Finalizado**.
- `HU-09 · Privacidad` — solo lectura del paciente y prohibición para recepción — **Finalizado**.
- `HU-09 · Pruebas API/NUnit` — propiedad y relación asistencial — **Finalizado**.
- `HU-09 · Selenium/QA` — consulta completada visible al paciente — **Finalizado**.

### HU-10

- `HU-10 · Backend/API ARS` — proveedores, planes, afiliación y gateway simulado — **Finalizado**.
- `HU-10 · Frontend` — panel ARS y cobertura del paciente identificada como ficticia — **Finalizado**.
- `HU-10 · Base de datos` — relaciones, actualización y desactivación lógica — **Finalizado**.
- `HU-10 · Seguridad` — administración exclusiva y cobertura propia — **Finalizado**.
- `HU-10 · Pruebas API/NUnit` — crear, actualizar, desactivar y conservar — **Finalizado**.
- `HU-10 · Selenium/QA` — cobertura simulada responsive — **Finalizado**.

### HU-11

- `HU-11 · Backend/outbox` — confirmación, recordatorio, reprogramación y cancelación — **Finalizado**.
- `HU-11 · Flujo n8n` — webhook y nodo oficial de WhatsApp Cloud API — **Finalizado**.
- `HU-11 · Base de datos` — claves idempotentes, intentos, error y fecha de envío — **Finalizado**.
- `HU-11 · Seguridad/configuración` — secretos fuera del repositorio y webhook configurable — **Finalizado**.
- `HU-11 · Pruebas API/NUnit` — aislamiento de fallos y reintentos — **Finalizado**.
- `HU-11 · Integración/QA externa` — importar/activar n8n y evidenciar un mensaje real — **Pendiente**.

### HU-12

- `HU-12 · Backend/API administrativa` — dashboard, usuarios, citas y estados — **Finalizado**.
- `HU-12 · Frontend` — resumen y módulos centralizados — **Finalizado**.
- `HU-12 · Base de datos/soft-delete` — conservación de historia y relaciones — **Finalizado**.
- `HU-12 · Seguridad` — solo Administrador, autodesactivación y último administrador — **Finalizado**.
- `HU-12 · Pruebas API/NUnit` — creación, actualización, desactivación y revocación — **Finalizado**.
- `HU-12 · Selenium/QA` — panel, catálogos y responsive — **Finalizado**.

### HU-13

- `HU-13 · Backend/API de recepción` — agenda del día, búsqueda, check-in, no-show, reprogramación y cancelación — **Finalizado**.
- `HU-13 · Frontend responsive` — cards, filtros, estados y confirmaciones — **Finalizado**.
- `HU-13 · Base de datos` — estados, timestamps, RowVersion y ocupación activa — **Finalizado**.
- `HU-13 · Seguridad y roles` — información administrativa mínima y prohibición clínica/admin — **Finalizado**.
- `HU-13 · Pruebas API/NUnit` — acciones válidas, estados y acceso prohibido — **Finalizado**.
- `HU-13 · Selenium/QA` — llegada → consulta → historial y responsive — **Finalizado**.

## Evidencia para transición a Finalizado

- API/NUnit: `Documentacion/04 - Evidencias/Finalizacion_2026-08-13/api-nunit-final-clean.trx` — 45/45.
- Selenium: `Documentacion/04 - Evidencias/Finalizacion_2026-08-13/selenium-e2e-final-current.trx` — 12/12.
- Capturas: `Documentacion/04 - Evidencias/Finalizacion_2026-08-13/screenshots/` — 16 archivos reales.
- HU-11 externa permanece pendiente hasta contar con canal, credenciales e historial real de ejecución n8n/WhatsApp.
