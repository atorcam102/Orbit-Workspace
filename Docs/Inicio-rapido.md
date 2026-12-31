# Orbit Workspace sin gafas

Si tienes el ZIP, extrae la carpeta completa y abre **OrbitWorkspace.exe**. En Unity, abre [Workspace.unity](../Assets/Orbit/Scenes/Workspace.unity) y pulsa **Play**. La aplicación funciona sin cuenta, conexión ni IA. Si aparece en inglés, pulsa **ES**.

![Pantalla de creación de Orbit en español](Orbit-Inicio.png)

Orbit guarda una segunda copia local del tablero y de las rutinas. Si se daña una de las dos, usa la otra al abrirse. Si cierras Orbit mientras escribes, al volver encontrarás el borrador sin terminar. **Listo** guarda los cambios y la flecha para volver los descarta. Las dos copias se actualizan cuando borras algo. Si desinstalas la aplicación o borras sus datos puedes perder las dos copias.

## Prueba los tres paneles

Al crear o recuperar un panel, Orbit busca un hueco libre. Los demás se quedan donde los colocaste. Si queda poco sitio, el nuevo puede aparecer en tamaño reducido. Pulsa su chincheta para ampliarlo. También puedes separar los paneles o pulsar **Reunir**.

1. **Lista.** Escribe «Pan», pulsa **Otro**, escribe «Tomates» y pulsa **Listo**. Toca una fila para marcarla y el lápiz para corregirla o quitarla. En **… → Cambiar nombre** puedes llamar a la lista «La compra». Si prefieres empezar sin escribir, pulsa **Lista → Plantillas**. Puedes elegir «La compra», «Antes de salir» o «Para el viaje». Al terminar, **Repetir lista** desmarca las casillas y mantiene tus cambios y la ubicación.
2. **Nota.** Pulsa **+ → Nota** y escribe «Acuérdate de llevar las llaves». Pulsa Intro o **Listo**. Puedes volver a escribirla con **Editar nota**. El icono del teclado abre las teclas en pantalla.
3. **Temporizador.** Pulsa **+ → Temporizador**, elige 5, 10 o 25 minutos y pulsa **Iniciar**. Pulsa las cifras del reloj para elegir una duración exacta. Marca **30** para medio minuto o **230** para dos minutos y medio. Puedes guardar el tiempo, iniciar la cuenta atrás desde ahí, ponerla en pausa y añadir un minuto en marcha. La duración puede ir de 1 segundo a 99 minutos y 59 segundos. Al terminar aparece el nombre del temporizador arriba, incluso en silencio o mientras escribes. Los avisos requieren que Orbit esté abierto. Al volver a entrar, Orbit calcula cuánto tiempo queda.

![Una nota, una lista y un reloj en la cámara de la versión de Windows](Orbit-Paneles.png)

Puedes elegir tres del mismo tipo. Con el espacio libre, el primero aparece en el centro, el segundo a la izquierda y el tercero a la derecha.

## Mueve un panel y comprueba que Orbit lo recuerda

Arrástralo por la barra superior. Gira la rueda encima de esa barra para acercarlo o alejarlo. Cierra Orbit y vuelve a abrirlo. El contenido y la posición se guardan automáticamente en ese PC.

- **Ver de cerca.** Pulsa el nombre del panel en la barra inferior. Pulsa de nuevo o usa Esc para volver.
- **Fijar aquí.** Abre la chincheta para bloquear un panel en el escritorio. Elige **Soltar panel** para moverlo otra vez. También puedes reducirlo o ampliarlo.
- **Reunir.** Devuelve los paneles libres a su posición inicial. Los fijados conservan su vínculo. Elige **Volver al sitio** desde su chincheta para devolverlos al lugar guardado.
- **Hacer sitio.** Abre **… → Guardar para después**. Si está fijado, suéltalo primero. Si es un temporizador, páusalo o acepta el aviso. Pulsa **Crear → Guardados** y elige el elemento para recuperarlo. Con tres paneles, abre el icono de Orbit y pulsa **Guardados**. Elige el que quieres recuperar y luego el que vas a guardar. El nuevo ocupará su sitio y mantendrá el tamaño. Orbit protege los que estén fijados o tengan un aviso pendiente. La colección admite 48 paneles en total.

## Opciones para más adelante

**Rutinas.** En el inicio pulsa **Rutinas**. Prueba «Té helado» y activa el reloj que propone el segundo paso. Puedes seguir otra actividad y volver desde el botón **Paso 2** de ese reloj. La flecha superior de la guía vuelve a tu espacio.

Desde la guía, pulsa **Rutinas → Nueva** para crear una rutina con hasta ocho pasos. En **Portada**, deja las iniciales automáticas o elige una de las seis ilustraciones. Los dos relojes y la posición de la guía se guardan por separado.

**Objetos que se mueven.** En la chincheta, elige **Simular tarjeta**. Arrastra la pequeña tarjeta que aparece debajo y verás cómo la sigue el panel. El PC simula la referencia sin usar la cámara. En la versión para gafas la referencia es una [tarjeta impresa](Orbit-Tarjetas.pdf) de 8 cm. Comprueba en el menú la letra que corresponde a cada panel.

## En el emulador PICO

El código para las gafas admite la pinza con cualquiera de las dos manos. Un círculo señala dónde apuntas. La mano que empezó el gesto controla el panel hasta soltarlo. Si pierde el seguimiento, el panel vuelve al sitio anterior. Al mover un panel libre y soltarlo intenta guardar un anclaje en la habitación. Si se guarda, otro movimiento de pinza actualiza la posición. Las tarjetas impresas son opcionales y solo hacen falta para seguir un objeto marcado. Orbit no reconoce cualquier objeto por su apariencia.

1. Abre Orbit en el emulador. Si aparece el aviso de seguimiento de manos, léelo y elige si quieres dar permiso. Orbit necesita este permiso para recibir la pinza simulada.
2. En la esquina inferior derecha, despliega la flecha que está junto al mando y elige **Eye Gesture Mode**. Si al volver a abrir el emulador aparece **Right Controller Mode**, cambia otra vez de modo. Puedes hacer la prueba con el ratón y la cámara apagada.
3. Lleva el círculo a una casilla y espera a que se ilumine. Haz clic izquierdo para marcarla y repite para desmarcarla.
4. Para mover el panel, apunta a una zona libre de la barra superior. Mantén pulsado el botón izquierdo medio segundo, arrastra despacio y suelta. Un gesto demasiado rápido puede contar como un clic. En este modo el ratón mueve el panel a una distancia fija mientras mantienes la misma vista.
5. Dos pinzas en el aire reúnen los paneles delante de ti. La opción **Volver al sitio** devuelve un panel a su anclaje cuando PICO lo encuentra.

Una chincheta verde indica que se ha encontrado la referencia. Si aparece en amarillo, pulsa la chincheta para ver el motivo. Si PICO aún está buscando la habitación, Orbit puede mostrar una posición aproximada. Cuando la fijación fue automática, puedes mover esa copia con la pinza. El vínculo original se conserva y el panel vuelve al lugar guardado al recuperar la referencia.

En el emulador oficial hemos probado la mano derecha simulada, el teclado en pantalla, el temporizador y la recuperación de una lista tras cerrar la aplicación. Quedan por comprobar los gestos en unas gafas físicas, la permanencia en una habitación real, la vista del entorno y las tarjetas impresas.
