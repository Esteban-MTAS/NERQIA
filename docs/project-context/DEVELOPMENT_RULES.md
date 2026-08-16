# NERQIA - Reglas de desarrollo

## Antes de implementar

1. Confirmar que el propietario autorizó el módulo.
2. Releer planificación, historia de usuario y criterios de aceptación.
3. Identificar épica, Story Points, dependencias, RF/RNF y casos de prueba.
4. Verificar decisiones arquitectónicas vigentes.
5. Elaborar un plan antes de cambios estructurales o drásticos.

## Durante la implementación

- Limitarse al módulo e historia autorizados.
- Mantener responsabilidades separadas y contratos explícitos.
- Backend conserva reglas de negocio y validación autoritativa; frontend respeta el contrato publicado.
- Coordinar cualquier cambio de esquema entre Backend, DBA y Technical Lead.
- Aplicar seguridad y autorización desde el diseño, no como corrección posterior.
- Evitar duplicación, nombres ambiguos, acoplamiento innecesario y ampliación silenciosa del alcance.
- No eliminar funcionalidad ni realizar refactorizaciones grandes sin revisar impacto y regresión.
- No ocultar errores ni excepciones.

## Revisión y cierre

- Compilar y ejecutar.
- Comprobar criterios de aceptación.
- Ejecutar las pruebas aplicables y regresión proporcional.
- Revisar permisos, privacidad y persistencia.
- Someter el resultado a QA y revisión técnica.
- Corregir defectos y volver a validar.
- Mantener Jira y evidencias solo cuando existan resultados reales y se autorice su actualización.

## Git

No realizar commits, pushes, ramas ni publicaciones hasta autorización. Al autorizarse, revisar el diff, preservar cambios ajenos, mantener unidades pequeñas y no versionar secretos ni datos médicos reales.

Antes de preparar cualquier commit:

- Revisar `git status`, el diff y cada ruta candidata.
- Seleccionar archivos explícitamente; no ejecutar `git add .` sin revisión individual.
- Mostrar la lista que se incluirá antes de un commit importante.
- Excluir temporales, cachés, logs, archivos generados innecesarios, configuración local y secretos.
- Mantener separados los entregables académicos de la documentación operativa interna.
- Tratar `AGENTS.md` y `docs/project-context/` como archivos locales internos por defecto; no incluirlos públicamente sin aprobación.
- Consultar antes de excluir información exigida por evaluación o trazabilidad.

Antes del primer commit se debe proponer una estrategia de `.gitignore` que cubra Next.js, .NET, Visual Studio, VS Code, SQL Server, Selenium y configuración local. La propuesta debe recibir aprobación antes de crear o aplicar el archivo.
