# NERQIA - Contexto general

## Propósito

NERQIA, Núcleo Estratégico de Relaciones, Calidad, Innovación y Atención, es una plataforma web para centralizar la gestión de citas y atención médica de una clínica o centro médico con múltiples profesionales y especialidades.

## Fuente oficial

Este resumen es operativo. La autoridad permanece en `Documentacion/` y en la jerarquía establecida por `AGENTS.md`.

## Primer Release

El incremento debe permitir:

- Registro, inicio/cierre de sesión y acceso por roles.
- Gestión de médicos, especialidades y disponibilidad.
- Búsqueda por especialidad y consulta de horarios.
- Reserva, prevención de duplicados, cancelación y consulta de citas.
- Registro básico de consultas e historial con privacidad por rol.
- Simulación académica de ARS, afiliación, cobertura, copago y autorización con datos ficticios.
- Recordatorios mediante n8n y WhatsApp.
- Supervisión mediante panel administrativo.
- API documentada y flujos principales probados.

## Organización funcional

Las 7 épicas oficiales son: Acceso y usuarios; Gestión médica; Agenda y citas; Consultas e historial; Seguros y ARS simulada; Recordatorios y automatización; Administración.

El backlog inicial contiene 12 historias de usuario y 56 Story Points. Los criterios de aceptación completos deben consultarse en el documento Scrum antes de implementar cada historia.

## Roles funcionales

- Paciente.
- Médico.
- Administrador.

## Exclusiones del primer Release

Pagos en línea, facturación electrónica, telemedicina, laboratorios/imágenes/farmacia, recetas electrónicas avanzadas y aplicaciones móviles nativas.

## Estado actual

El Módulo 02 autoriza la creación y validación de la arquitectura base. Todavía no se consideran implementadas las historias de usuario ni las funcionalidades clínicas del primer Release.
