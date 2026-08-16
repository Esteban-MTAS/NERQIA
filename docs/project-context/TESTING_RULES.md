# NERQIA - Reglas de pruebas

## Autoridad

El documento `Documentacion/03 - Plan de Pruebas/NERQIA_Etapa_3_Plan_de_Pruebas.docx` define la estrategia oficial. Sus resultados y evidencias aún están pendientes y no deben inventarse.

## Cobertura prevista

- 22 casos mínimos, CP-01 a CP-22.
- 8 automatizaciones previstas, AUT-01 a AUT-08.
- Tipos: funcionales, negativas, límites, seguridad funcional, integridad, integración y regresión.
- Herramientas oficiales: NUnit, Selenium WebDriver, Swagger/OpenAPI, SQL Server Management Studio, n8n y el canal de WhatsApp habilitado.

## Reglas de ejecución

- Consultar siempre la historia y todos sus criterios antes de diseñar o ejecutar pruebas.
- Mantener trazabilidad HU/RF/RNF/caso.
- Preparar precondiciones y datos reproducibles separados de datos personales reales.
- Usar usuarios específicos para Paciente, Médico y Administrador.
- Verificar resultados positivos, negativos, límites y accesos no autorizados.
- Repetir flujos críticos después de corregir defectos.
- No desactivar pruebas para obtener una ejecución verde.
- Registrar fallos con pasos, severidad, evidencia real y resultado de regresión.

## Estados oficiales

- Aceptada: coincide con lo esperado y cumple criterios.
- Rechazada: difiere, viola reglas, falla sin control o permite acceso no autorizado.
- Bloqueada: una dependencia o fallo crítico impide ejecutar.
- No aplica: requiere justificación respecto al Release o entorno.

## Evidencias

Solo capturas, videos, reportes y ejecuciones reales. Las evidencias EV-01 a EV-05 continúan pendientes hasta que el sistema exista y las pruebas se ejecuten.

## Aprobación

QA no aprueba una historia con defectos críticos asociados a sus criterios. Compilar no equivale a terminar.

