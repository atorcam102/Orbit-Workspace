# Orbit Workspace sin gafas

Si tienes el ZIP, extrae la carpeta completa y abre **OrbitWorkspace.exe**. En Unity, abre [Workspace.unity](../Assets/Orbit/Scenes/Workspace.unity) y pulsa **Play**. La aplicación funciona sin cuenta, conexión ni IA. Si aparece en inglés, pulsa **ES**.

![Pantalla de creación de Orbit en español](Orbit-Inicio.png)

Orbit guarda una segunda copia local del tablero y de las rutinas. Si se daña una de las dos, usa la otra al abrirse. Si cierras Orbit mientras escribes, al volver encontrarás el borrador sin terminar. **Listo** guarda los cambios y la flecha para volver los descarta. Ambas se actualizan cuando borras algo. Si desinstalas la aplicación o borras sus datos puedes perder las dos copias.

## Prueba los tres paneles

Al crear o recuperar un panel, Orbit busca un hueco libre. Los demás se quedan donde los colocaste. Si has acercado mucho dos paneles y no cabe un tercero, puedes separarlos o pulsar **Reunir**.

1. **Lista.** Escribe «Pan», pulsa **Otro**, escribe «Tomates» y pulsa **Listo**. Toca una fila para marcarla y el lápiz para corregirla o quitarla. En **… → Cambiar nombre** puedes llamar a la lista «La compra». Si prefieres empezar sin escribir, pulsa **Lista → Plantillas**. Puedes elegir «La compra», «Antes de salir» o «Para el viaje». Al terminar, **Repetir lista** desmarca las casillas y mantiene tus cambios y la ubicación.
2. **Nota.** Pulsa **+ → Nota** y escribe «Acuérdate de llevar las llaves». Pulsa Intro o **Listo**. Puedes volver a escribirla con **Editar nota**. El icono del teclado abre las teclas en pantalla.
3. **Temporizador.** Pulsa **+ → Temporizador**, elige 5, 10 o 25 minutos y pulsa **Iniciar**. Pulsa las cifras del reloj para elegir una duración exacta. Marca **30** para medio minuto o **230** para dos minutos y medio. Puedes guardar el tiempo, iniciar la cuenta atrás desde ahí, ponerla en pausa y añadir un minuto en marcha. La duración puede ir de 1 segundo a 99 minutos y 59 segundos. Al terminar aparece el nombre del temporizador arriba, incluso en silencio o mientras escribes. Los avisos requieren que Orbit esté abierto. Al volver a entrar, Orbit calcula cuánto tiempo queda.

![Una nota, una lista y un reloj en la cámara de la versión de Windows](Orbit-Paneles.png)

Puedes elegir tres del mismo tipo. El primer panel aparece en el centro, el segundo a la izquierda y el tercero a la derecha.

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

## Qué queda por probar en PICO

El código para las gafas admite la pinza con cualquiera de las dos manos. Un círculo señala dónde apuntas. La mano que empezó el gesto controla el panel hasta soltarlo. Si pierde el seguimiento, el panel vuelve al sitio anterior. Al mover un panel libre y soltarlo intenta guardar un anclaje en la habitación. Si se guarda, otro movimiento de pinza actualiza la posición. Las tarjetas impresas son opcionales y solo hacen falta para seguir un objeto marcado. Orbit no reconoce cualquier objeto por su apariencia.

Falta compilar y ejecutar el APK, probar el gesto en el emulador y comprobar el seguimiento y los anclajes en unas gafas físicas.
