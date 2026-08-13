# NERQIA — Reglas Visuales Oficiales

Estas reglas constituyen la guía visual oficial de NERQIA.

Antes de crear, modificar o rediseñar cualquier pantalla del frontend, se deben revisar estas reglas y comprobar los recursos gráficos disponibles dentro del proyecto.

La interfaz debe sentirse como un producto tecnológico moderno y profesional, no como un sistema administrativo antiguo.

---

## 1. Identidad de NERQIA

NERQIA es una plataforma web para gestión médica.

La identidad visual debe transmitir:

- Modernidad.
- Tecnología.
- Confianza.
- Claridad.
- Profesionalismo.
- Seguridad.
- Simplicidad.
- Elegancia.

Aunque se trate de una plataforma médica, no se utilizará el diseño tradicional de sistemas hospitalarios llenos de azul, verde, tablas densas y formularios antiguos. NERQIA debe sentirse más cercana visualmente a un producto tecnológico moderno.

## 2. Logo oficial

El logo principal y oficial es `Documentacion/Recursos/Logo/Logo de NERQIA.png`.

Debe utilizarse como identidad principal en:

- Login.
- Registro.
- Navbar.
- Sidebar.
- Página principal.
- Paneles.
- Pantallas institucionales.
- Loading cuando corresponda.
- Otros lugares donde sea necesario mostrar la marca.

No se debe:

- Cambiar sus proporciones.
- Deformarlo.
- Redibujarlo.
- Cambiar arbitrariamente sus colores.
- Aplicarle efectos excesivos.
- Sustituirlo por otro icono.

Existe un logo secundario, pero no se utilizará automáticamente. Su uso será indicado posteriormente.

## 3. Referencia visual

DriCloud se ha proporcionado únicamente como referencia del nivel de modernidad esperado.

No se debe copiar:

- Su estructura exacta.
- Su diseño.
- Sus componentes.
- Su distribución.
- Sus textos.
- Sus ilustraciones.
- Sus colores.
- Su código.

La referencia sirve únicamente para comprender que se espera una experiencia moderna, limpia, visual, profesional y bien organizada. NERQIA debe tener una identidad completamente propia.

## 4. Paleta oficial

Se utilizarán como base los colores del logo de NERQIA.

### Colores principales

- Negro principal `#0A0A0A`: botones principales, sidebar, elementos importantes, logo cuando corresponda y texto de alto contraste.
- Negro secundario o carbón `#151515`: superficies oscuras, hover oscuro, headers específicos y componentes premium.
- Gris grafito `#2A2A2A`: elementos secundarios oscuros, bordes en modo oscuro y contenedores secundarios.

## 5. Fondos

- Blanco `#FFFFFF`: fondo principal de la mayoría de las pantallas.
- Gris claro `#F7F8FA`: fondo de dashboard, secciones secundarias, separación visual entre tarjetas y paneles administrativos.
- Gris de borde `#E5E7EB`: bordes, inputs, divisores, tablas y cards.

## 6. Colores de texto

- Texto principal: `#111111`.
- Texto secundario: `#6B7280`.
- Texto deshabilitado: `#9CA3AF`.

Debe mantenerse un contraste adecuado. No se utilizará texto gris demasiado claro sobre fondos blancos.

## 7. Colores funcionales

Estos colores no representan la marca y se utilizarán únicamente para estados:

- Éxito `#22C55E`: cita confirmada, operación completada, afiliación activa o validación correcta.
- Advertencia `#F59E0B`: cita pendiente, autorización en proceso o advertencia.
- Error `#EF4444`: cita cancelada, error de validación, cuenta bloqueada o fallo de operación.
- Información `#3B82F6`: información complementaria, estados informativos y ayudas contextuales.

El azul no debe convertirse en el color principal de NERQIA.

## 8. Filosofía general de diseño

Aplicar:

- Mucho espacio en blanco.
- Jerarquía visual clara.
- Componentes limpios.
- Pocas líneas innecesarias.
- Pocas sombras fuertes.
- Bordes suaves.
- Tipografía clara.
- Información organizada.
- Acciones principales fáciles de identificar.

Evitar:

- Interfaces sobrecargadas.
- Grandes bloques de texto.
- Tablas densas.
- Colores saturados.
- Exceso de gradientes.
- Exceso de animaciones.
- Bordes gruesos.
- Componentes visualmente antiguos.

## 9. Tipografía

La familia preferida es `Geist`. Si existe una incompatibilidad importante, se utilizará `Inter`. Se mantendrá una única familia tipográfica principal en toda la plataforma.

Jerarquía recomendada:

- Título principal: `32px–40px`.
- Título de pantalla: `24px–30px`.
- Subtítulo: `18px–22px`.
- Texto normal: `14px–16px`.
- Texto auxiliar: `12px–14px`.

Pesos aproximados:

- 400 para texto normal.
- 500 para información importante.
- 600 para subtítulos.
- 700 para títulos principales.

Se evitará el uso excesivo de negrita.

## 10. Bordes redondeados

NERQIA utilizará bordes modernos, pero no exagerados:

- Cards: `12px–16px`.
- Inputs: `8px–10px`.
- Botones: `8px–10px`.
- Modales: `16px–20px`.

No se utilizarán bordes completamente redondos en todos los elementos.

## 11. Sombras

Se usarán sombras muy suaves. Referencia conceptual: `0 4px 20px rgba(0,0,0,0.05)`.

Las tarjetas no deben parecer flotantes exageradamente. Se priorizarán bordes suaves, espaciado y jerarquía antes que sombras fuertes.

## 12. Botones

### Botón principal

- Fondo: `#0A0A0A`.
- Texto: `#FFFFFF`.
- Hover: `#1F1F1F`.
- Altura cómoda, bordes suaves, texto claro y transición ligera.

Ejemplos: reservar cita, crear cuenta, iniciar sesión, guardar y confirmar.

### Botón secundario

- Fondo: `#FFFFFF`.
- Borde: `#E5E7EB`.
- Texto: `#111111`.

### Botones destructivos

Se utilizará rojo solamente cuando corresponda, por ejemplo para cancelar una cita, desactivar un usuario o eliminar cuando realmente exista eliminación.

## 13. Inputs y formularios

Los formularios deben ser muy limpios. Cada input debe tener:

- Label visible.
- Tamaño cómodo.
- Borde sutil.
- Estado focus claramente visible.
- Mensaje de error cercano al campo.
- Estados de éxito cuando sea necesario.

No se dependerá exclusivamente del placeholder como etiqueta. Se evitarán formularios enormes en una sola pantalla. Cuando exista mucha información, se dividirá por secciones, pasos o cards.

## 14. Sidebar

Los dashboards de Paciente, Médico y Administrador utilizarán una sidebar moderna, blanca o negra profunda según el diseño final de la pantalla.

Debe contener:

- Logo NERQIA.
- Navegación.
- Iconos.
- Estado activo claramente visible.
- Perfil del usuario cuando corresponda.

No se mostrarán demasiadas opciones simultáneamente; se agruparán las funcionalidades relacionadas.

## 15. Navbar

Debe ser limpia, minimalista y compacta. Puede contener logo, nombre de usuario, notificaciones, avatar y menú de perfil. Se evitará llenarla de botones.

## 16. Cards

Las tarjetas serán uno de los componentes principales de NERQIA. Se utilizarán para citas, médicos, especialidades, métricas, ARS, próximas consultas y estados.

Características:

- Fondo blanco.
- Borde muy suave.
- Radio entre `12px` y `16px`.
- Padding cómodo.
- Sombras discretas.
- Buena separación entre información.

## 17. Dashboard

Los dashboards deben priorizar información útil.

- Paciente: próxima cita, citas pendientes, historial reciente, seguro o ARS y acciones rápidas.
- Médico: citas de hoy, próximo paciente, agenda, consultas pendientes y acciones rápidas.
- Administrador: pacientes, médicos, citas, especialidades, actividad general y estados importantes.

No se llenarán los dashboards con estadísticas que no aporten valor.

## 18. Citas médicas

La gestión de citas debe ser especialmente visual y no depender por completo de una tabla. Se utilizarán, cuando corresponda, calendario, selector de fecha, selector de hora, cards de médicos, cards de especialidades y estados visuales.

Estados de referencia:

- Programada: azul informativo o estado neutral.
- Confirmada: verde.
- Completada: verde o neutral.
- Cancelada: rojo.

## 19. Tablas

Las tablas siguen siendo necesarias en administración, pero deben ser modernas:

- Header limpio.
- Filas con suficiente altura.
- Hover ligero.
- Acciones mediante iconos o menú.
- Búsqueda.
- Filtros.
- Paginación cuando sea necesario.

Se evitarán bordes negros, celdas demasiado pequeñas y exceso de columnas visibles. En dispositivos móviles se considerará transformar tablas complejas en cards.

## 20. Iconografía

Se utilizará una única biblioteca de iconos consistente, preferiblemente `Lucide Icons`. No se mezclarán múltiples estilos. Los iconos apoyarán la navegación, pero no sustituirán todos los textos.

## 21. Imágenes e ilustraciones 3D

NERQIA puede utilizar ilustraciones 3D modernas. Deben tener buena calidad, ser coherentes con la identidad, utilizarse estratégicamente, mantener una estética tecnológica y no competir con el contenido.

Lugares recomendados:

- Landing page.
- Login.
- Registro.
- Empty states.
- Confirmación de acciones importantes.

No se colocarán ilustraciones 3D en todas las páginas ni se descargarán imágenes de sitios sospechosos. Los recursos externos deberán provenir de fuentes legales y confiables.

## 22. Animaciones

Se utilizarán microanimaciones para hover, cambios de estado, apertura de modal, aparición ligera de cards, loading y navegación. Duración aproximada: `150ms–300ms`.

Se evitarán animaciones largas, elementos rebotando, animaciones constantes y efectos visuales que distraigan.

## 23. Responsive Design

Toda NERQIA debe funcionar correctamente en desktop, laptop, tablet y smartphone, aplicando `mobile-first` cuando corresponda.

No debe existir scroll horizontal innecesario, texto cortado, botones fuera de pantalla, tablas imposibles de utilizar ni formularios demasiado pequeños.

## 24. Accesibilidad

Como mínimo se implementarán:

- Labels correctos.
- Contraste suficiente.
- Navegación mediante teclado.
- Focus visible.
- HTML semántico.
- Alt text en imágenes relevantes.
- Botones identificables.
- Mensajes de error claros.

## 25. Loading

Se preferirán skeletons, spinners discretos y estados visuales dentro del componente. Se evitará bloquear toda la aplicación cuando solamente carga una sección.

## 26. Estados vacíos

Cuando no exista información, no se mostrará únicamente `No hay datos.`. Se crearán empty states claros, por ejemplo `Aún no tienes citas programadas.`, acompañados de una acción como `Reservar una cita` y, opcionalmente, una ilustración ligera.

## 27. Toasts y notificaciones

Se utilizarán notificaciones discretas para operaciones, por ejemplo `Cita reservada correctamente.`, `Cambios guardados.` o `No fue posible completar la operación.`. No se utilizarán alertas JavaScript tradicionales.

## 28. Modales

Se utilizarán para confirmaciones, acciones rápidas y operaciones de riesgo, no para procesos demasiado largos.

Una confirmación para cancelar una cita debe identificar al médico, la fecha y la hora, y ofrecer las acciones `Volver` y `Cancelar cita`.

## 29. Diseño del login y registro

HU-01 y HU-02 serán las primeras funcionalidades visuales importantes y deben establecer el estándar visual para todo NERQIA.

Login y registro deben ser modernos, minimalistas, profesionales, responsive y claros, e incluir el logo oficial.

Puede utilizarse una composición con el formulario y la identidad de NERQIA en un lado y un visual o ilustración 3D en el otro. En móvil, la sección visual puede reducirse o desaparecer, pero el formulario debe conservar toda la funcionalidad.

## 30. Dark Mode

No se desarrollará Dark Mode automáticamente. La identidad principal inicial será clara, basada en blanco, negro y gris. Puede dejarse preparada una arquitectura compatible con temas, pero Dark Mode no es requisito del primer Release salvo nueva instrucción.

## 31. Componentes reutilizables

No se repetirán estilos manualmente en cada página. Se crearán componentes reutilizables para elementos como:

- Button.
- Input.
- Select.
- Modal.
- Card.
- Badge.
- Table.
- EmptyState.
- Loading.
- Toast.
- Navbar.
- Sidebar.
- PageHeader.
- AppointmentCard.
- DoctorCard.

## 32. Sistema de diseño

Se centralizarán colores, tipografía, spacing, border radius, shadows, breakpoints y estados. No se colocarán valores visuales arbitrarios diferentes en cada componente.

## 33. Spacing

Se utilizará una escala consistente, por ejemplo: `4px`, `8px`, `12px`, `16px`, `24px`, `32px`, `48px` y `64px`. Se evitarán márgenes y paddings aleatorios sin seguir un sistema.

## 34. Principio principal

Cuando existan dos opciones de diseño, normalmente se elegirá:

- Simple sobre complejo.
- Claro sobre decorativo.
- Consistente sobre novedoso.
- Funcional sobre llamativo.
- Moderno sobre tradicional.

## 35. Prohibiciones visuales

No se debe:

- Copiar otro sistema.
- Utilizar plantillas médicas genéricas sin adaptar.
- Convertir NERQIA en una interfaz azul tradicional.
- Utilizar más colores de los necesarios.
- Llenar la pantalla de gradientes.
- Utilizar sombras excesivas.
- Mezclar tipografías.
- Mezclar estilos de iconos.
- Crear componentes diferentes para la misma función.
- Modificar el logo.
- Utilizar imágenes de baja calidad.
- Utilizar ilustraciones sin licencia o procedencia dudosa.

## 36. Revisión antes de implementar una pantalla

Antes de crear una nueva pantalla:

1. Revisar estas reglas.
2. Revisar el logo.
3. Identificar el usuario de la pantalla.
4. Identificar la historia de usuario asociada.
5. Revisar sus criterios de aceptación.
6. Definir qué información realmente necesita mostrar.
7. Reutilizar componentes existentes.
8. Comprobar el comportamiento responsive.
9. Comprobar la accesibilidad.
10. Mantener coherencia con las pantallas anteriores.

## 37. Prioridad inmediata

Al comenzar el Módulo 03, las primeras interfaces que establecerán el diseño base serán:

- Registro de paciente — HU-01.
- Inicio de sesión — HU-02.

Estas dos pantallas deben tratarse con especial cuidado porque definirán el lenguaje visual que se utilizará posteriormente en toda NERQIA. Antes de implementar su diseño final, se deberá revisar nuevamente esta guía.

## 38. Regla final

Estas reglas representan la identidad visual actual de NERQIA.

No se realizarán cambios importantes en la paleta, tipografía, estilo de navegación, filosofía visual, logo o diseño general sin autorización previa.

Cuando se proporcionen imágenes adicionales de referencia, se utilizarán para comprender preferencias visuales y mejorar la propuesta, nunca para copiar literalmente otra plataforma.
