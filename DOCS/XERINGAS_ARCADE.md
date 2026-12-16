# Xeringas: modo arcade, billetes y pausa (v16, actualizado el 15 dic 2026)

Documento técnico del minijuego Xeringas tal como queda tras aplicar el parche v16. En pantalla el juego se llama «NON ME XIRINGUES»; el código, los archivos y las escenas siguen llamándose Xeringas. El juego es el mismo en el modo historia y en el arcade; solo cambia el menú desde el que se entra.

## Entradas
| Modo | Escena inicial | Dinero inicial | Al terminar |
|---|---|---|---|
| Historia | Main → Xeringas (SceneController, pantalla de carga) | el del progreso (`dineiroInicialHistoriaCents`, -1 = no tocar) | ganar: escena siguiente o Main; perder: partida nueva con el fiado |
| Arcade | ArcadeXeringas (título / attract) → Xeringas | **0 €** (`ArcadeXeringas.dineiroInicialCents`) | final → **iniciales siempre** → GAME OVER → título |

El arcade no guarda nada en `progress.json`: aparta el dinero del jugador al empezar y lo restaura al acabar (`RepeticionXeringas.BloquearGardado`). Los récords se guardan en `persistentDataPath/arcade_xeringas_records.json` (top 10).

### Iniciales
Pantalla de 3 casillas con alfabeto A–Z más CH (después de C), Ñ (después de N), 0–9, `.` y `-`. Se puede usar el teclado (C y luego H = CH) o los botones arriba/abajo y A/Enter. Si la puntuación entra en el top 10, se guarda con el título «NOVO RECORD». Si no entra, sale igualmente con el título «O TEU NOME» («fóra do top 10») y no se guarda.

## Billetes (`BilletesXeringas.cs`)
- Cuando se duerme un camello (`XogoXeringas.CamelloDurmido`), salen `billetesPorCamello` billetes (6 por defecto) disparados desde su cuerpo, a `alturaSaida`, hacia el jugador.
- Caen planeando (`caidaMaxima`, `freadoAire`) y se posan en el suelo (raycast que ignora a los camellos).
- Desde v20 (`esparexerTodoOAncho`) se reparten por todo el ancho de la zona jugable (±`limiteX` del brazo + 0,4 m, unos 9 m): cada billete va a una franja distinta del ancho, en orden mezclado y con algo de azar, calculando la velocidad lateral según el tiempo de vuelo real (simulado con la misma caída que en el juego). Las franjas extremas llegan a los bordes (±4,4 m) y, si un billete cae antes de llegar, sigue deslizándose por el suelo hacia su punto hasta 0,9 s (máx. 3,5 m/s). En las pruebas los 6 billetes quedaron repartidos entre unos -4,4 y +4,4 m (unos 8,5 m), dentro de la zona (±4,6 m). Siguen siendo 6 billetes de 5 € y el radio de recogida sigue en 1,2 m.
- Se cogen pasando a `radioRecoller` (1,2 m en XZ) del brazo (la mano que mueve el jugador), en el aire o en el suelo. Cada uno suma `valorBilleteCents` (500 = 5 €): resta deuda o suma si ya estás en positivo.
- Al cogerlos suena `Resources/Audio/FX/Coins` (el sonido de las almejas de la playa) y sale el popup verde «+5 €» (`HUDXeringas.PopupCartos`).
- La malla (caja low-poly) y la textura (64×32) son procedurales, sin assets nuevos. El material copia el Lit del brazo para que el shader entre en la build y tiene el instancing activado.
- Usa una semilla propia por camello (`System.Random`) y no consume `RNGXeringas`, así que las repeticiones siguen siendo deterministas. El dinero se corrige con las fotos de estado.
- XogoXeringas lo añade en ejecución si la escena no lo trae. Para ajustar los valores en el Inspector, añade el componente al objeto de XogoXeringas.

## Controles (historia y arcade)
- **Moverse:** A-D / flechas, o stick izquierdo.
- **Coger:** Enter o Enter del teclado numérico, o A en el mando. Desde el 16 dic 2026 Backspace ya no coge.
- **Lanzar:** Espacio o Backspace (mantener para cargar, soltar para lanzar), o RT en el mando.
- **Empezar la partida** (pantalla de inicio): A / Enter / Espacio / Backspace.
- **Pausa:** Start / Esc / P.
- **Salir del juego (cerrar la app):** en el título del arcade, Esc o B; en la pausa, Q o Y (mando). Lo hace `SairDoXogo.Sair()`: en el Editor para el Play, en la build llama a `Application.Quit()`.

## Pausa (`PausaXeringas.cs`)
- **Abrir:** Start (mando) o Esc / P (teclado) durante la partida, en historia y en arcade.
- **Qué pausa:** `Time.timeScale = 0` y `AudioListener.pause = true`; la música sigue sonando (`ignoreListenerPause`). El brazo se desactiva para que A/RT no actúen.
- **Panel:** PAUSA y la leyenda en tres columnas (acción / teclado / mando). Lanzar figura como «ESPAZO / RETROCESO»; el aviso del HUD durante la carga dice «MANTER RT / ESPAZO / RETROCESO E SOLTAR».
- **Salir de la pausa:** Start/Esc/P o A/Enter continúan. B/Retroceso sale al menú en historia y al título en arcade (`ArcadeXeringas.Abandonar()`, sin puntuación). Si se sale con Backspace, esa pulsación no lanza al volver al juego: Backspace queda ignorado para lanzar hasta que se suelta (`BrazoXeringas.IgnorarBackspaceAtaSoltar()`).
- **Choque con el menú Main:** durante la partida XogoXeringas pone `SceneController.PausaBloqueada = true` para que no se abra también la pausa general (menú Main).
- **Cuándo no se abre:** en repeticiones, en la demo ni con la cámara libre (F1 / Select).
- En el título del arcade, Start sigue empezando la partida (lo gestiona ArcadeXeringas, no la pausa).

## Intro y textos
- **«PREPÁRATE…»** (intro de la música, al principio de la pista): junto al texto se muestra un teclado español ISO completo (filas de números, QWERTY, ASDF con Ñ, ZXCV, fila inferior con la barra espaciadora y bloque de flechas en T invertida, sin teclado numérico; desde v20b, a petición de Rutita: las teclas en su posición física, las que no se usan en gris oscuro con letra tenue y solo las del juego en color) hecho por código (`TeclasInicioXeringas`, rectángulos y textos en LiberationSans SDF) con tres colores: W A S D y flechas (moverse), Enter (pillar ao voo), Retroceso y barra espaciadora (lanzar), y debajo la leyenda «MOVERSE / PILLAR AO VOO / LANZAR». Desde v20d las teclas Enter, Retroceso, barra espaciadora y las 4 flechas no llevan texto: Enter muestra la flecha en ángulo ↵, Retroceso la flecha ←, las flechas de dirección triángulos y la barra solo el color (símbolos dibujados con UI porque LiberationSans SDF no tiene esos glifos). Desaparece al acabar la intro.
- **Fuentes (v20):** la Cowboy Movie SDF queda solo para los títulos y los marcadores (euros y tiempo). Los textos explicativos (inicio, ayuda, aviso de carga, modo recorrido, pausa, cartelas, gráfico de teclas) van en LiberationSans SDF; el HUD cambia la fuente en ejecución (`HUDXeringas.FontesExplicacions`). Con LiberationSans el texto de inicio ya podría llevar la tilde de «LÁNZALLAS», pero se deja como está hasta que Rutita lo decida.
- **Inicio de la partida** (`HUDXeringas.MostrarInicio`): «COLLE AS XERINGUILLAS E LANZALLAS AOS CAMELLOS» (sin tilde: la Cowboy Movie SDF no dibuja las vocales acentuadas), en ámbar (`corInicio`) con contorno negro y panel semitransparente (`opacidadeFondoInicio`). No lleva la leyenda de botones, que está en la pausa. En historia se avisa «PULSA A / ENTER PARA EMPEZAR    START / ESC: PAUSA».
- **Cartelas del arcade** (`ArcadeXeringas.intro`, texto en LiberationSans SDF):
  1. «Sobrevives na vila como mariscador furtivo. / Sempre lle falta pasta e sempre lle sobran problemas.»
  2. «hoxe toca chuzar polos pisos, os camellos están a la espera»
  3. «COLLE AS XERINGUILLAS E LÁNZALLAS AOS CAMELLOS»

  Abajo siguen mostrando la ayuda «A / ENTER: seguinte    START / ESC: saltar».
- **Pantalla de carga** (historia, `SceneObjectives`): «COLLE AS XERINGUILLAS E LANZALLAS AOS CAMELLOS. / CADA PICOTAZO CUSTA 6 EUROS. / RECOLLE OS BILLETES QUE SOLTAN.»
- El protagonista (O Punti) no se nombra en el juego: el título de las cartelas de la intro es «NON ME XIRINGUES» (Cowboy Movie SDF). En el título del arcade, bajo «A CABALO DA NAVALLA», pone «MODO ARCADE · NON ME XIRINGUES», y la pantalla de carga de la historia titula «NON ME XIRINGUES».

## Repeticiones
Se guarda un top 3 por modo en `persistentDataPath`:
- Historia: `repeticions/`. La usa AtraccionMenu en Main.
- Arcade: `repeticions_arcade/`. La usa la demo del título arcade.

Las repeticiones antiguas mezcladas se quedan en `repeticions/`. Mientras no haya partidas arcade nuevas, el attract del arcade muestra los récords.

## Probar en el Editor (`Assets/Editor/ProbarXeringas.cs`)
- Play arranca siempre la escena abierta: el script deja `playModeStartScene` sin fijar (si estaba fijada en otra escena, Play arrancaba ahí aunque tuvieras abierta ArcadeXeringas, y al morir ibas a Main/Playa).
- **Tools → Xeringas → Probar Arcade (Play desde ArcadeXeringas)** y **Probar Historia (Play desde Xeringas)** abren esa escena y entran en Play.
- Red de seguridad: si la ejecución empezó en ArcadeXeringas (`ArcadeXeringas.SesionArcade`), al terminar la partida, salir de la pausa o de una repetición se vuelve al título del arcade, nunca a Main/Playa.

## Build Steam
La build de Windows del arcade está en `PROJECT/prototipos/patinete/builds/Xiringas_Win64/` y la genera `Assets/Editor/Publicacion/BuildArcadeXiringas.cs` (menús `Publicacion/Build Xiringas Win64 (IL2CPP)` y `(Mono)`, solo ArcadeXeringas + Xeringas). Es de Constructor y Publicación.

## Escenario
Pared frontal (fachada) blanca como la columna central: material `Formigon` con `xer_fachada_branca.png`.
