# NERQIA - Decisiones y restricciones de arquitectura

Este archivo registra decisiones técnicas sin reemplazar la documentación oficial. Una entrada solo se considera aprobada si no contradice una instrucción reciente ni `Documentacion/`.

## AD-000 - Separación de responsabilidades

- Estado: restricción oficial.
- Decisión: separar interfaz web, lógica de negocio/API, persistencia de datos y automatizaciones externas.
- Fuente: planificación del proyecto.
- Límite: todavía no define capas internas, proyectos, carpetas ni patrón arquitectónico concreto.

## AD-001 - Stack obligatorio

- Estado: restricción oficial.
- Frontend: Next.js y TypeScript.
- Backend: C# y ASP.NET Core Web API.
- Datos: SQL Server y Entity Framework Core.
- Identidad: ASP.NET Core Identity y JWT.
- Contrato API: OpenAPI/Swagger.
- Automatización: n8n y WhatsApp Business API.
- Pruebas: NUnit y Selenium WebDriver.
- Entorno: Docker.

## AD-002 - Seguridad de identidad

- Estado: restricción oficial.
- Decisión: usar ASP.NET Core Identity para credenciales seguras y control de identidad, con JWT para autenticación/autorización de la API según la planificación.
- Reglas: jamás guardar contraseñas en texto plano y proteger recursos por rol.

## AD-003 - ARS académica simulada

- Estado: alcance oficial con diferencia de trazabilidad pendiente.
- Decisión: la validación de afiliación, cobertura, copago y autorización usa datos ficticios controlados por NERQIA; no consulta servicios oficiales de una ARS.
- Advertencia: el Plan de Pruebas la identifica como RF-17, pero la planificación solo enumera RF-01 a RF-16.

## AD-004 - Recordatorios externos

- Estado: restricción oficial.
- Decisión: n8n orquesta el flujo y WhatsApp Business API actúa como canal de recordatorios.
- Pendiente: contratos, autenticación, reintentos, observabilidad y despliegue se definirán al abordar el módulo.

## AD-005 - Arquitectura base del Módulo 02

- Estado: autorizada por instrucción directa del propietario.
- Runtime: .NET 10 LTS fijado con `global.json`; Node.js 24 LTS y Next.js estable.
- Capas: `Api` compone `Application` e `Infrastructure`; `Application` depende de `Domain`; `Infrastructure` depende de `Application` y `Domain`. No existen referencias circulares.
- Datos: instancia predeterminada de SQL Server local, base exclusiva `NERQIA_DB`, EF Core e Identity en Infrastructure. Se usa autenticación integrada sin modificar la instancia.
- Puertos locales: frontend 3100 y API 5080 para evitar el puerto 3000 ocupado por otro proyecto.
- CORS: origen de desarrollo limitado a `http://localhost:3100`.
- Docker: frontend y API contenerizables; SQL Server permanece local. n8n se prepara como perfil opcional sin workflows funcionales.
- Identidad: roles `Paciente`, `Medico` y `Administrador` sembrados sin usuarios ni contraseñas.

## Decisiones todavía no tomadas después del Módulo 02

No asumir como aprobados:

- Versionado de API.
- Librerías de UI, formularios, estado o acceso HTTP.
- Proveedor y estrategia de secretos.
- Topología de despliegue productivo; Compose solo cubre el entorno local del Módulo 02.
- Esquema relacional de los módulos clínicos posteriores; las migraciones actuales cubren Identity, roles y los datos mínimos de acceso de HU-01/HU-02.
- Contrato técnico concreto con n8n y WhatsApp.

Para decidir: identificar alternativas, explicar riesgos, elegir la opción de menor riesgo compatible, registrar la decisión y pedir autorización si afecta producto, alcance o negocio.

## AD-006 - Autenticación del Módulo 03

- Estado: autorizada por instrucción directa del propietario para HU-01 y HU-02.
- Identidad: ASP.NET Core Identity conserva usuarios, hash de contraseñas y roles. El registro público no recibe un rol y asigna exclusivamente `Paciente` en el backend.
- Datos mínimos: `ApplicationUser` incorpora nombre y apellido; el correo se utiliza también como nombre de acceso normalizado y permanece protegido por la unicidad de Identity.
- Contraseña: mínimo 10 caracteres con mayúscula, minúscula, número y símbolo; máximo de entrada 128 caracteres. Identity realiza el hash y nunca se persiste el valor original.
- Sesión: JWT HS256 de 20 minutos en cookie `HttpOnly`, `SameSite=Strict` y `Secure` fuera de Development. La clave se obtiene por configuración externa y no se versiona.
- Logout: cada JWT incorpora un identificador de sesión persistido como token de Identity. La API comprueba que siga activo en cada solicitud protegida y logout lo revoca.
- Protección: autorización exacta para `Paciente`, `Medico` y `Administrador`, CORS con credenciales limitado al origen configurado, bloqueo temporal después de cinco intentos fallidos y rate limit en registro/login.
- Límite: no se crean perfiles clínicos, médicos, paneles funcionales ni recuperación/confirmación de correo en estas historias.

## AD-007 - Catálogo médico del Módulo 04

- Estado: autorizada por instrucción directa del propietario para HU-03 Médicos y HU-04 Especialidades.
- Identidad del médico: cada registro `Doctor` referencia un `ApplicationUser` exclusivo creado mediante ASP.NET Core Identity y asignado al rol `Medico`; no existe endpoint de autorregistro médico.
- Desactivación: médicos y especialidades conservan sus filas y relaciones mediante estado activo/inactivo. Desactivar un médico aplica bloqueo permanente de Identity y revoca sus sesiones; reactivarlo elimina ese bloqueo. El flujo de login también comprueba el estado del perfil médico.
- Especialidades: catálogo con nombre normalizado e índice único; relación muchos-a-muchos explícita `DoctorSpecialty` con borrado restringido para preservar integridad e historial futuro.
- Asignaciones: una especialidad inactiva no puede incorporarse a una asignación nueva. Las asociaciones previas se conservan y pueden retirarse al editar el médico.
- Contrato: endpoints agrupados bajo `/api/admin/doctors` y `/api/admin/specialties`, protegidos en backend exclusivamente con el rol `Administrador` y documentados por OpenAPI.
- Límite: no se implementa disponibilidad (HU-04 del Scrum original), búsqueda de pacientes ni citas (HU-05 en adelante). La instrucción directa de esta entrega reasigna HU-04 a Especialidades sin modificar la documentación académica original.

## AD-008 - Gestión de citas y agenda del Módulo 05

- Estado: autorizada por instrucción directa del propietario para HU-05, HU-06 y HU-07 de esta entrega.
- Trazabilidad: la instrucción directa agrupa disponibilidad/reserva en HU-05, cancelación en HU-06 y agenda de paciente/médico en HU-07. Esta numeración prevalece para la entrega sin modificar los documentos académicos, donde HU-05, HU-06 y HU-07 corresponden respectivamente a búsqueda, reserva y cancelación.
- Disponibilidad: el médico publica espacios explícitos con inicio y fin; no se generan horarios ficticios. Los espacios pasados, inválidos, duplicados o solapados se rechazan.
- Reserva: el paciente reserva por identificador de disponibilidad y la API vuelve a validar médico activo, especialidad activa/asignada, futuro y ausencia de otra cita `Programada`.
- Concurrencia: la reserva combina exclusión mutua por espacio dentro de la instancia, transacción serializable en proveedores relacionales e índices únicos filtrados de SQL Server para médico/inicio y disponibilidad cuando el estado es `Programada`.
- Cancelación: la cita cambia a `Cancelada`, conserva la fila y registra `CancelledAt`. El filtro de los índices libera el espacio para una reserva posterior.
- Integración futura: la cancelación agrega de forma transaccional un mensaje `AppointmentCancelled` a una tabla outbox. El procesamiento por n8n/WhatsApp no forma parte de este módulo.
- Privacidad: el paciente se obtiene siempre del JWT y solo consulta/cancela sus citas; el médico se obtiene siempre del JWT y no existe un parámetro para consultar la agenda de otro médico.
- Límite: no se implementan consultas, historial clínico ni HU-08; tampoco se procesa ni envía el evento outbox.

## AD-009 - Finalización técnica del primer Release y rol Recepcionista

- Estado: autorizada por instrucción directa del propietario para HU-08 a HU-13.
- Rol: `Recepcionista` se incorpora como cuarto rol funcional. Solo accede a información administrativa básica de pacientes y citas; no recibe endpoints de diagnósticos, indicaciones ni historial clínico.
- Flujo de estados: los valores persistidos existentes de `Programada`, `Cancelada` y `Completada` se conservan. Se agregan `Presente`, `EnConsulta` y `NoAsistio`, con transiciones explícitas y validadas en el backend.
- Consulta clínica: una consulta es única por cita y queda vinculada a paciente, médico y especialidad mediante la cita. Solo el médico asignado puede iniciar y completar la atención; completar exige diagnóstico, observaciones e indicaciones válidas.
- Historial: el paciente dispone únicamente de lectura sobre su propio historial. Un médico solo puede consultar el historial de un paciente con quien tenga una relación asistencial registrada; la recepción y la administración no reciben el contenido clínico.
- ARS: proveedores, planes y afiliaciones son datos ficticios identificados como simulación académica. El acceso a la validación queda detrás de un contrato de aplicación para permitir reemplazar la simulación por una API real futura sin alterar la interfaz consumidora.
- Conservación: citas, consultas, proveedores, planes y usuarios con relación histórica se desactivan o cambian de estado; no se eliminan físicamente desde la API.
- Automatización: confirmación, recordatorio y cancelación se escriben primero en una outbox transaccional. Un procesador independiente intenta entregar los eventos al webhook configurable de n8n; los fallos se registran y reintentan sin revertir citas ni consultas.
- Administración: el panel central usa endpoints exclusivos de `Administrador`; las acciones destructivas disponibles son cancelación o desactivación confirmada, no borrado físico de datos históricos.
