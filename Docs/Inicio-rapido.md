# Orbit Workspace sin gafas

La versión de Windows funciona con ratón y teclado. No necesita cuenta, conexión ni un modelo de IA. Si tienes el ZIP, extrae la carpeta completa antes de abrir **OrbitWorkspace.exe**. Si estás en Unity, abre [Workspace.unity](../Assets/Orbit/Scenes/Workspace.unity) y pulsa **Play**.

## Crea una rutina

1. Pulsa **Rutinas → Nueva**. Escribe el título, por ejemplo, «Regar las plantas».
2. Escribe el primer paso y pulsa **Añadir paso** si quieres otro. Puedes cambiar el orden con las flechas y asignar minutos a un paso.
3. En **Portada**, deja **Iniciales automáticas** o elige una de las seis ilustraciones reutilizables. Pulsa **Guardar**. No hace falta buscar una foto para cada actividad.
4. Usa **Hecho** para avanzar o **Pasos** para marcar las tareas en el orden que prefieras. Las tres rutinas de ejemplo se pueden copiar y adaptar.

![El selector de portadas de Orbit en español](Orbit-Covers.png)

## Prueba las dos formas de colocar un panel

**Un sitio fijo.** Arrastra la barra superior del reloj A. Pasa la rueda por esa barra para cambiar la distancia. Pulsa la chincheta, elige **Reducir** si quieres y pulsa **Fijar aquí**. El panel permanece en ese punto del escritorio cuando vuelves a abrir Orbit.

**Un objeto que se mueve.** Abre la chincheta del reloj B y pulsa **Simular tarjeta B**. Arrastra la pequeña tarjeta que aparece debajo. El reloj la sigue. La misma prueba funciona con la tarjeta A y con la O de la guía central. El PC simula estas referencias sin usar la cámara.

![El menú Ubicación con las opciones de fijar y simular](Orbit-Placement.png)

**Recuperar los paneles.** Pulsa **Recolocar** en la barra inferior. Los paneles libres vuelven a su posición inicial y los fijados conservan su vínculo. Elige **Volver al sitio** desde su chincheta para devolver cada uno a su lugar. Usa **Soltar panel** para cambiarlo de sitio manualmente.

**Leer de cerca.** Pulsa el reloj o la rutina en la barra inferior para ver ese panel en grande. Repite la pulsación para volver. **Esc** cierra el menú activo o vuelve atrás.

## Usa dos temporizadores

En **Té helado**, avanza hasta el segundo paso e inicia la infusión. Arranca también el otro reloj. Puedes cambiar de rutina y volver al paso de la infusión desde el botón **Paso 2** de su reloj. El aviso sonoro solo funciona con Orbit abierto. El tiempo pendiente se calcula de nuevo al volver a abrir la aplicación.

## Qué queda por probar en PICO

El código para las gafas usa anclajes locales para lugares fijos y seguimiento de imagen para objetos que llevan una [tarjeta impresa](Orbit-Tarjetas.pdf). Al imprimir al 100 %, cada cuadrado debe medir 8 cm. La posición se actualiza cuando las gafas detectan la tarjeta. Orbit no reconoce cualquier objeto por su apariencia. Falta validar el APK y comprobar en un visor real la precisión, el seguimiento y la recuperación de los anclajes.
