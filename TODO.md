# TODO · A Cabalo da Navalla

Pendientes e ideas del proyecto, por categorías. Marca `- [x]` al completar cada uno.

Fuentes citadas: `DOCS/GDD.md`, `DOCS/GAMEPITCH.md`, `PLANIFICACION.md`, `README.md` (guía del curso), `PROJECT/prototipos/patinete/README.md` (tareas Playa), `PROJECT/prototipos/patinete/RESUMEN_PROYECTO_UNITY.md` y `DIALOGO_TTS_UNITY.md` (análisis de dic. 2025), `cursor.md` (notas de trabajo; ya no está en el árbol de la rama `playa`, se leyó de `refs/backup/antes-volver-2025`) y comentarios TODO del código.

`(¿hecho?)` = no se ha podido confirmar en el código si ya está.

## Próximo

- [ ] Cambiar el texto de ayuda de los minijuegos del saco y del portal, que ahora está al revés, a «PULSAR: A / BACKSPACE   SAIR: B / ESC». Hoy pone «A / RETROCESO: PULSAR      B / ESC: SAIR» (`MinixogoPulso.cs:37`) y «A / BACKSPACE: PULSAR      B / ESC: SAIR» (`MinixogoMechero.cs:77`); la base común es `MinixogoPulsoBase`.
- [ ] Backup en `proyecto\ASSETS`: todo recurso descargado (Mixamo, etc.) tiene que estar también ahí, como copia alineada con lo que usa el proyecto Unity.
  - [ ] Copiar lo ya descargado: `Remy@Old Man Walk.fbx`, `Remy@Treading Water.fbx` y `Remy@Standing React Small From Right.fbx`, más los derivados `Old Man Walk_chan.anim`, `Treading Water_chan.anim` y `Dolor_chan.anim`. En el proyecto están en `Assets/Animations/Downloads/Agua/` y `Assets/Animations/Downloads/Dolor/`.
  - [ ] Alinear el resto de `ASSETS` con el proyecto. Ahora `ASSETS` se ordena por tipo en MAYÚSCULAS y, dentro, por escena/objeto en minúsculas (`general` si no se sabe la escena): `3D_MODELS/BLENDER` (`playa`, `patinete`, `xeringas`, `general`), `3D_MODELS/FBX` (`playa`, `patinete`), `AUDIO` (`MUSICA` con las canciones mezcladas, `CUBASE` con sus proyectos y `MEZCLAS`, `xeringas/sfx`), `FONTS/general`, `IMG` (`playa`, `xeringas`, `creditos`, `general`), `PSD` (`playa`, `general`), `TEXTURES/xeringas`, `MIXERS/xeringas`, `SCRIPTS/xeringas`, `UNITY/xeringas` y `tienda`; y no tiene ninguna animación. Faltan, por ejemplo, el resto de `Assets/Animations/Downloads/` (`Muerte/`, `Salto/`, `zombie/`), los personajes `Remy.fbx`, `Ch30_nonPBR.fbx` y `Parasite.fbx`, y las imágenes nuevas de `Assets/Resources/Images/` (`navalla.png`, `mechero.png`, `mechero_rueda.png`, `vela.png`, `chama.png`). Hay que decidir si también se guardan los `.meta`.

## Playa

### Vixiantes y enemigos
- [ ] Estado de alerta de los vixiantes: si entras en su visión sin escarbar, se pone en alerta y se acerca despacio con la visión visible; si sales, vuelve a patrullar. Hoy `CarPatrolling` solo tiene `Patrolling` y `Chasing`, y solo persigue si escarbas dentro del decal (`DecalCollision.cs:65`). (README patinete §1, cursor.md «Qué probar en Play» 1)
- [ ] Recuperar los vixiantes en la playa: (¿hecho?) ahora la escena Playa tiene una instancia del prefab `Vigilante`, pero no se encuentra ningún `CarPatrolling` ni el objeto con tag `Decal`. Hay que comprobar en Play si patrullan y persiguen. (GDD tabla, README patinete §2)
- [ ] Vixiantes que patrullan la playa; hay que huir de su campo de visión (estilo Commandos) o enfrentarse a una tunda. (GDD tabla, terciaria)
- [ ] Sistema de alerta de los vixiantes centrado en el camino que une una playa con otra, donde suele haber más marisco. (GDD tabla, sistema/NPCs)
- [ ] Visión cónica y transiciones de estado más suaves en la IA enemiga. (RESUMEN «Áreas de mejora» 2, DIALOGO_TTS)
- [ ] Evitar que se apilen AudioSource de sirena. Ahora cada vez que escarbas dentro del decal se añade un `AudioSource` nuevo en bucle (`DecalCollision.cs:72-76`). (cursor.md «Qué probar en Play» 2)
- [ ] `CarPatrolling`: parametrizar la distancia `< 1` al destino. (CarPatrolling.cs:251)
- [ ] Más tipos de enemigos en la playa, como aves o cangrejos. (RESUMEN «Posibles extensiones»)

### Jugador
- [ ] Caídas desde altura: tras caer más de unos 6 m no mueres, pero caminas y corres más lento y saltas menos; una segunda caída no lo empeora. Falta la animación de cojo. Hoy solo hay animación de aterrizaje. (README patinete §3, cursor.md «Qué probar en Play» 3)
- [ ] Escalar paredes: empujando el stick contra una pared vertical subes; al soltar o saltar dejas de trepar, y mientras trepas no escarbas. No está en el código actual. (README patinete §6, cursor.md «Qué probar en Play» 6)
- [ ] Knockback al ser atropellado: calcular `targetPosition.y` con la altura del terreno donde cae el jugador. (PlayerControllerPlaya.cs:635, RESUMEN «Otros aspectos»)

### Almejas y excavación
- [ ] Movimiento de las almejas: en modo `Asoma` suben y se entierran, y solo se recogen cuando asoman (estilo Whac-A-Mole). Hoy los grupos están quietos, se hunden al recogerlos y solo se sacan escarbando agachado. (README patinete §4, cursor.md «Qué probar en Play» 4, GDD tabla)
- [ ] Sin decidir: `SandDigger` no tiene límite de profundidad. Solo se limita a 0 (`SandDigger.cs:156`).

### Agua, marea y cielo
- [ ] Cielo y luz nocturna: de noche el sol se apaga, entra una luz de luna azul y el ambiente se oscurece sin dejar la playa negra. Hoy de noche `sunLight.color` pasa a negro y no hay luz de luna (`SunController.cs:153`). (README patinete §5, cursor.md «Qué probar en Play» 5)
- [ ] Efecto de rayo verde al atardecer: `raioVerde` está declarado pero no se usa. (SunController.cs:29, SunController.cs:137)
- [ ] Sin decidir: la marea va rápida. `TimeManager.timeSpeed` está a 5 en Playa y el ciclo (`tideCycleDuration` 12,24) dura unos 2,5 min.
- [ ] Sin decidir: el agua no tiene profundidad visual. `Water_mat_01` tiene la propiedad `Depth` a 0.
- [ ] Barra o indicador en el HUD del tiempo que falta para que suba la marea. (RESUMEN «Áreas de mejora» 4, DIALOGO_TTS)
- [ ] Misión: recoger X almejas antes de que suba la marea. (RESUMEN «Posibles extensiones», DIALOGO_TTS)
- [ ] Limpiar los `// TODO` vacíos que quedan en el código del agua, que ya está resuelto con `AguaXogador`. (PlayerControllerPlaya.cs:248, :257, :412)

### Ambientación y herramientas
- [ ] Bañistas y gente para la playa, con animaciones de Mixamo.
- [ ] Herramientas como una pala para excavar más rápido o un detector de almejas. (RESUMEN «Posibles extensiones»)

## Xeringas (minijuego das xeringas, `Assets/Scenes/Xeringas.unity`)

Escena reconstruíble con `Tools/Xeringas/Construir escena` (`Assets/Editor/XeringasConstrutor.cs`); a xeometría queda gardada na escena (non se rexenera en Play). Recursos copiados por tipo en `ASSETS` (`TEXTURES/xeringas/`, `AUDIO/xeringas/sfx/`, `IMG/xeringas/`, `MIXERS/xeringas/`, `SCRIPTS/xeringas/`, `UNITY/xeringas/`...).

### Feito
- [x] Galería porticada low-poly persistente e ordenada: `Galeria/Fachada`, `Interior`, `Suelo`, `Iluminacion`.
- [x] Fachada: dous ocos iguais, columna cadrada branca con grafitis e baixante, viga por riba, chanzo continuo diante que se perde polos lados e estrada que sobe un pouco cara á dereita.
- [x] O chan interior está á altura da rúa: só o chanzo de diante está elevado.
- [x] Á dereita non hai piar: a parede de azulexo une coa fachada.
- [x] Interior segundo a foto de Maps (descrición de Rutita):
  - fila central de columnas á mesma distancia das dúas paredes: a da fachada a 0, a redonda a D e dúas cadradas escuras a 2D e 3D;
  - o chan segue a nivel ata ~29 m; alí empeza o murete central con columnas enriba e, só á dereita do murete, baixan TRES chanzos iguais (0,57 m en total) cara ao habitáculo; á esquerda non hai chanzos (as columnas anteriores seguen no chan, a nivel);
  - ao fondo, o habitáculo (ata ~35 m): a súa parede do fondo é unha parede máis coa textura da ventá 3x3 (`xer_ventana`); só á esquerda, onde seguen o murete e as columnas, queda aberto e vese a luz da rúa (non hai edificio);
  - parede esquerda lisa e continua, sen ocos nin vexetación.
- [x] Parede dereita: azulexo marrón, dúas portas escuras pintadas (paneis, sen ocos) e unha ventá preto da boca coa persiana verde grafiteada (a «verxa») e alféizar, sen barrotes.
- [x] Parede esquerda escura con grafitis; teito de formigón; chan de baldosa.
- [x] Texturas recortadas das maquetas (A10/A18) e axustadas con `ASSETS/SCRIPTS/xeringas/fonte/aclarar.py` (os valores de cor saen de A10, medidos con `mostrar.py`).
- [x] Iluminación en penumbra:
  - luz ambiente Trilight baixa e sol suave con sombras suaves;
  - spots na boca e no fondo claro;
  - lámpadas puntuais tenues e cálidas;
  - néboa escura lineal, SSAO (xa activo no `PC_Renderer`), tonemapping ACES e Bloom suave.
- [x] Brazo low-poly esmirriado, co antebrazo recto e o puño pechado, que sae pola parte de abaixo da pantalla.
- [x] Cámara en perspectiva que só se move en X seguindo o brazo, con límites.
- [x] Controis: stick, cruceta, A/D ou frechas.
- [x] As xeringas caen sen parar, apuntando sobre todo á X do xogador (dispersión configurable). Se non se move, cáenlle enriba.
- [x] Cada picotazo resta 6 €, sen tope, e pode quedar en negativo. Sae o popup «-6 €», a xeringa crávase no cóbado coa animación da inxección e sobe o efecto.
- [x] Conta atrás. Ao chegar a 0:
  - con diñeiro > 0 gañas, gárdase e vas a Main;
  - con diñeiro <= 0 perdes e a seguinte partida empeza «fiada», coa débeda (`ProgressService.NovaPartida`, `TenFiado`).
- [x] Efecto drogado sen tope ata o fundido a NEGRO: DOF, aberración cromática, viñeta, desaturación e imaxe dobre. Os picotazos ata o negro total son configurables (`golpesParaNegro`). Co negro total antes do tempo pérdese por desmaio (`derrotaPorDesmaio`, configurable).
- [x] Botón de acción (A / Backspace): o antebrazo fai un vaivén «buscando pelea» e o puño queda activo. Un picotazo nese intre resta igual 6 €, pero:
  - fai un destello con Bloom forte;
  - o negro acumulado vólvese resplandor durante 5 s e despois volve PROGRESIVAMENTE ao nivel de antes.
  - Configurable: `duracionVaiven`, `ventaActiva`, `intensidadeResplandor`, `duracionResplandor`, `retornoResplandor`.
- [x] HUD estilo Praia con Cowboy Movie: tempo arriba no centro e diñeiro abaixo á dereita coa icona do turuto; o diñeiro negativo sae en vermello.
- [x] Modo percorrido (cámara libre) con F1 ou Select/View: WASD + rato, Q/E e Shift; no mando, sticks e gatillos. Pausa as xeringas e o tempo.
- [x] Controis táctiles para Android / móbil no arcade (`ControisTactilesXeringas.cs` + integración en `BrazoXeringas`, `XogoXeringas`, `HUDXeringas`, `PausaXeringas`, `TeclasInicioXeringas`, `ArcadeXeringas` e `RepeticionXeringas`): orientación horizontal forzada, multitouch por `touchId` (arrastre esquerda para mover + botóns PILLAR / LANZAR + PAUSA), tarxeta táctil de inicio, pausa táctil e pantallas de arcade/iniciais táctiles; sen cambios en PC.

### Pendente
- [x] Referencias (foto de Maps, maqueta e maqueta anotada) copiadas a `ASSETS/IMG/xeringas/referencia/`.
- [x] Texturas recortadas da foto de Maps con `ASSETS/SCRIPTS/xeringas/fonte/maps.py`: persiana, azulexo marrón agrisado (liso e con grafitis), baldosa, columna redonda gris clara con grafiti lila e vermello, e parede esquerda. Perspectiva rectificada e repetibles.
- [x] Pasada de luz contra a foto: chan próximo máis escuro, paredes lavadas con spots laterais, fondo máis claro e vexetación atenuada. A axuda do modo percorrido pódese ocultar para as capturas (`HUDXeringas.ocultarAxudaPercorrido`).
- [x] Habitáculo: na súa parede dereita non hai azulexos; hai unha ventá alongada coa mesma textura 3x3 e, cara á esquina do fondo, unha porta. O escaparate de cristal longo da parede dereita da galería elimínase (o cristal de grellas finas da foto é só esa parede do habitáculo).
- [x] Brazo ladeado (~16°) co vaivén só do antebrazo+puño (pivote no cóbado, cara atrás): brazo en dúas mallas, `BrazoXeringas.antebrazo`.
- [x] O tramo longo da parede dereita saía negro (sombras recibidas): `receiveShadows=false`; ventá e porta do habitáculo 6 cm separadas da parede (z-fighting).
- [x] `Construir(true)` xa funciona aínda que Xeringas sexa a única escena aberta (e non está modificada).
- [ ] Rutita: validar luz e cor (a vista libre queda algo máis escura cá foto, sobre todo a parede dereita e o fondo).
- [x] Escala decidida por Rutita: D = 4 m entre columnas (mitade 14,4 m, fondo 29,6 m, persiana en z 4,8-6,6, máis alá da columna redonda). Luz dereita/fondo axustada á foto (parede dereita ~0,26, teito ~0,11, fondo ~0,29, chan próximo ~0,07-0,10).
- [x] Retardo de entrada (vaivén e movemento horizontal): a causa era o rendemento, ~19 fps (52 ms/frame) nesta GT 710, non a lectura da entrada. Xeringas usa un renderer propio sen SSAO (Assets/Xeringas/Xeringas_Renderer.asset, índice 1 en PC_RPAsset), as luces da escena sen sombras en tempo real e escala de render 0,6 só mentres a escena está activa (RendementoXeringas). Pasa a 60 fps.
- [ ] Entrada desde Main ou o menú á escena Xeringas. O GDD non define a escena seguinte: de momento, ao gañar vólvese a Main.
- [ ] Opcional: hornear a iluminación (lightmaps con GI) para a xeometría estática.
- [ ] Probar en Play co mando real o vaivén e a cámara libre (as probas fixéronse por Pipeline/eval).
- [x] Xeringas: avance lento polo corredor ata a luz do fondo á esquerda (meta, substitúe o temporizador); coller xeringas con A a tempo; chute normal = resplandor, -6 € e 5 s de brillo; lanzar mantendo A (barra de carga); 3 camellos provisionais que bloquean, reclaman e disparan con aviso (3 impactos matan). `PasilloXeringas`, `CamelloXeringas`, prefab `Assets/Xeringas/Prefabs/Camello_Provisional.prefab`.
- [ ] Camello: modelo low-poly (chándal, gorra, cadena) + animaciones de Mixamo (pistola idle, disparo, dormirse)
- [ ] Audio: voces y sonidos con ElevenLabs (bocadillos del camello y resto del juego)
- [ ] Xeringas: rendemento dentro da galería ao límite dos 60 fps (~16,7-17 ms/frame; en z≈4 ata 32 ms aínda sen camellos): revisar luces puntuais e o resto da escena.
- [ ] Rutita: probar co mando real e axustar velocidade de avance, ventá de coller, alcance do lanzamento e ritmo de disparo dos camellos.
- [x] Xeringas v11: brillo do chute 2 s (EfectoDrogado.duracionResplandor, retorno 1 s); avance automático por pasos (cada camello durmido = paso ata o seguinte; tras o último, á meta); un só camello á vista; punto de mira; lanzar con RT / Espazo (manter e soltar); coller con A / Enter / Backspace; chutas almacenadas (máx. 5) con iconas arriba á dereita; xesto de roubar ao coller; chándal dunha cor por camello; chegada en patinete eléctrico (primitivas, branco).
- [ ] Rutita: probar v11 co mando e teclado (RT/Espazo, A/Enter) e axustar velocidadePaso, duracionRoubo, maxChutas e duracionEntrada do camello.
- [x] Xeringas: pared frontal (fachada: viga, muros e piar) co mesmo branco ca a columna central: textura `xer_fachada_branca.png` (ASSETS/TEXTURES/xeringas e Assets/Xeringas/Texturas) no material Formigon (XeringasConstrutor.cs e escenario.py).
- [x] Xeringas v16 (parche aplicado e verificado en Play o 15/12/2026, capturas en /workspace/jeringas/v16/): billetes ao durmir un camello (BilletesXeringas: 6 x 5 EUR, son Coins, popup verde), pausa Start/Esc/P con lenda de teclado e mando (PausaXeringas), intro «COLLE AS XERINGUILLAS E LÁNZALLAS AOS CAMELLOS» en ámbar con contorno e panel sen lenda, texto novo da pantalla de carga. Doc: DOCS/XERINGAS_ARCADE.md.
- [x] Xeringas v19 (16/12/2026): Backspace lanza igual que Espazo (manter = cargar) en historia e arcade; Backspace deixa de coller (coller: Enter, Enter numérico, A). Backspace segue saíndo da pausa sen lanzar ao volver. Lendas da pausa e do HUD actualizadas. Aplicado e recompilado o 16/12/2026 (0 erros); comprobado por revision de codigo e en Play sen teclas (a simulacion de teclado non chegou ao xogo: Editor sen foco).
- [x] Xeringas v20 (16/12/2026): gráfico do teclado con 3 cores e lenda (MOVERSE / PILLAR AO VOO / LANZAR) durante «PREPÁRATE…»; saír do xogo (título arcade ESC / B, pausa Q / Y); explicacións en LiberationSans SDF (Cowboy só títulos e marcadores); billetes repartidos por todo o ancho da pista; cartela 2 con «a la espera» en minúscula.
- [x] Xeringas v20b (16/12/2026): o gráfico de «PREPÁRATE…» pasa a ser un teclado español ISO completo coas teclas na súa posición real; só as do xogo van en cor (WASD e frechas azul, Enter verde, Borrar e espazo laranxa), o resto en gris.
- [x] Xeringas v20d (16/12/2026): no gráfico de «PREPÁRATE…», Enter coa frecha ↵, Retroceso coa frecha ←, frechas de dirección con triángulos e barra espaciadora sen texto; «BORRAR» pasa a «RETROCESO» na pausa, no HUD e na pantalla de nome.
- [ ] Rutita: probar os billetes (cantidade, valor, radio de recoller) e a pausa co mando real.

## Patinete/Calle (reparto)

- [ ] En Patinete faltan la venta y su panel de parámetros, y la tecla Escape.
- [ ] En Patinete, el clic izquierdo de `SandDigger` (`SandDigger.cs:79`, con el Input Manager antiguo) se pisa con el de click-to-move. (¿hecho?) `SandDigger` no está en la escena Patinete; comprobar dónde ocurre.
- [ ] Sin decidir: revisar la recuperación de la excavación en Patinete.
- [ ] Lanzar «avisos» a las puertas de las casas. (¿hecho?) Hay lanzamiento con carga (`FireController`) de bolsas de almejas y flechas, pero no hay puertas ni casas que reaccionen. (GAMEPITCH «Fase 1»)
- [ ] Obstáculos del reparto: coches de policía, cortacéspedes, carros de la compra... (GDD tabla, primaria)
- [ ] Camiños secretos durante el reparto, que llevan a encuentros inesperados, como camellos que ofrecen recompensas o intentan cobrarlas. (GDD tabla, secundaria; cursor.md «Sistemas del GDD aún sin código»)
- [ ] Cabichas y otros productos a medio consumir que dan poderes temporales: más velocidad, invisibilidad o lanzar «chismes» con más precisión. (GDD tabla, secundaria; GAMEPITCH «Fase 1»)
- [ ] Eventos dinámicos en el reparto: ir bébedo y manejar peor el patinete, o entidades que bloquean el camino. (¿hecho?) Existe la animación `Drunk Run Forward.anim`, pero ningún controller la usa. (GDD tabla, terciaria)
- [ ] Corregir la postura del personaje montado en el patinete. El código está comentado. (PlayerControllerCalle.cs:50, :56)

## Negociación/Reparto

- [ ] Escena de negociación: se activa al acertar la entrega de un aviso y una señora o un hostaleiro abre la puerta. Hay que convencerles de comprar marisco con diálogos y decisiones (puzzle contrarreloj). La escena `Negociacion.unity` solo tiene luz y cámara, y no está en Build Settings. (GDD tabla, primaria; GAMEPITCH «Fase 2»; cursor.md «Sistemas del GDD aún sin código»)
- [ ] Personalidades únicas de las señoras que afectan a la negociación. (GDD tabla, sistema/NPCs)
- [ ] Sistema de reputación: las decisiones en la negociación afectan a las recompensas. (GDD tabla, secundaria)
- [ ] Economía dinámica y apuestas: cuando ya has vendido parte del marisco, puedes seguir intentando vender más arriesgándote a no vender nada. (GDD tabla, sistema/NPCs; GDD narrativa cap. 2)
- [ ] Vender otros mariscos además de almejas: berberechos, nécoras, camarones, navajas, percebes... (GAMEPITCH, GDD tabla)

## Menú/UI

- [ ] Conectar `MenuProgressDisplay` en el menú: el componente existe, pero no está puesto en `Main.unity`.
- [ ] Botón «OPCIONS» del menú: no hace nada, porque `MenuNavigation.OnSelectOption` solo trata «Play» y «Exit». Falta un menú de opciones (controles, audio, pantalla). (MenuNavigation.cs:192-204; README guía, requisito opcional; cursor.md «Publicar»)
- [ ] Instrucciones de juego y de inicio de la partida en la pantalla inicial. (README guía, requisitos de diseño)
- [ ] Cámara de Playa: `followFactorX` y `followFactorZ` no se usan, y el `-180` corrige que «el mapa está al revés». (CamControllerPlaya.cs:12, :16, :97)

## Audio

- [ ] Más variedad de efectos de sonido y música ambiental en las escenas de juego. La música «invierno» solo suena en el menú (`MenuNavigation.cs:47`). (RESUMEN «Áreas de mejora» 5)
- [ ] Integrar el audio de Cubase (`AUDIO/CUBASE`) en el juego. (cursor.md «Código»: audio en juego, mixer y música de fondo)

## Arte/Assets

- Normas de ASSETS (obligatorio): carpetas de TIPO en MAYÚSCULAS y carpetas hijas de escena/objeto en minúsculas; lo que no tenga escena asignada va a `general` dentro de su tipo; las canciones ya mezcladas van en `ASSETS/AUDIO/MUSICA` (nunca dentro de `CUBASE`); las exportaciones de mezclas de Cubase van en `ASSETS/AUDIO/CUBASE/MEZCLAS`; los modelos de Blender van en `ASSETS/3D_MODELS/BLENDER/<escena>`. Mantener actualizadas las rutas de la documentación y borrar las carpetas vacías que no cumplan este criterio.
- Flujo Blender → Unity (obligatorio): el `.blend` de `ASSETS/3D_MODELS/BLENDER/<escena>/<objeto>/` es el ÚNICO original; los FBX de `PROJECT/prototipos/patinete/Assets/<Escena>/Modelos/` son artefactos generados que nunca se editan a mano (ni se guardan copias en `ASSETS`). El mapa `.blend` → `.fbx` está en `ASSETS/SCRIPTS/general/blender/modelos_blender.json`. Exportar: menú de Unity `Tools/Blender/Exportar modelos` o `powershell -File ASSETS/SCRIPTS/general/blender/exportar_fbx.ps1` (`-Modelo <nombre>`, `-SoDesfasados`, `-Blender <ruta>`), que lanza `blender -b` con `exportar_fbx.py` (Forward -Z, Up Y, Apply Unit, Apply Transform, FBX All, solo mallas, sin la colección `Referencia`) y apunta los SHA1 en `rexistro_exportacions.json`. `Tools/Blender/Comprobar desfase` (también al abrir el Editor y tras cada recompilación) avisa si un FBX falta o no corresponde a su `.blend`. La importación es fija (`Assets/Editor/Blender/ImportadorModelosBlender.cs`) y los materiales, colliders y sombras los pone el constructor de la escena. Ruta de Blender: `Tools/Blender/Ruta de Blender...`. No hace falta renderizar nada para pasar a Unity; `*.blend1` está en `.gitignore`. Detalle completo: [DOCS/FLUJO_BLENDER_UNITY.md](DOCS/FLUJO_BLENDER_UNITY.md).
- [x] Escenario de Xeringas modelado en Blender (`ASSETS/3D_MODELS/BLENDER/xeringas/escenario/xeringas_escenario.blend`, regenerable con `ASSETS/SCRIPTS/xeringas/blender/escenario.py`) e integrado: `XeringasConstrutor` instancia `Assets/Xeringas/Modelos/xeringas_escenario.fbx` en `Galeria/Escenario_Blender` (`usarModeloBlender = false` vuelve a las primitivas). Bounds, colliders, sombras, materiales y 168 raycasts idénticos a las primitivas; de 5542 a 1668 triángulos.
- [ ] Medir en la GT 710 (build) el FPS con el escenario FBX frente a las primitivas (en el Editor ambos van a ~60 fps con vsync).
- [ ] Personajes finales: El Punti, la Señora clienta y el Policía. (PLANIFICACION semana 5; GDD personajes)
- [ ] Escenarios finales: calles, playas e interiores. (PLANIFICACION semana 5)
- [ ] Narrativa: lore fragmentado mediante interacciones con los habitantes de la villa, y mini narrativas en eventos aleatorios sobre la adicción del protagonista. Final circular. (GDD narrativa)

## Escenas futuras

- [ ] Escena de las jeringuillas después de la venta en la negociación (todavía en definición): caen desde arriba como en Space Invaders, abajo hay un brazo tipo Arkanoid que se mueve en horizontal para esquivarlas y cada impacto resta 6 €.
- [ ] Capítulo 4 «O Equilibrio»: El Punti logra un equilibrio temporal, pero su adicción le devuelve al punto de partida. (GDD narrativa)
- [ ] Revelación final: el policía es nombrado presidente de la Xunta. (GDD personajes)
- [ ] Escena de carretera de Angelito joyero: só ten unha perna pero conduce un coche normal de gasolina con 3 pedais (embrague, freo e acelerador); a mecánica céntrase en como manexa os pedais coa única perna. Frase: «como podo neno, como podo..».

## Técnico/Bugs

- [ ] Con Main y Playa cargadas a la vez quedan dos EventSystem activos (uno en cada escena).
- [ ] Usar pooling en los generadores de la playa. `ObjectPool` ya se usa en los generadores de Calle, pero no en `GeneradorAlrededorJugador` ni en `GeneradorAmeixas`. (RESUMEN «Áreas de mejora» 3)
- [ ] Multijugador cooperativo para recoger almejas. (RESUMEN «Posibles extensiones»; README guía, opcional)
- [x] Panel de depuración reutilizable en cualquier escena (`Assets/Scripts/Depuracion/PanelDepuracion.cs`): se autoinstala, apagado al arrancar, F3 o R3 (pulsar stick derecho) lo muestran/ocultan; gráfica de ms/frame con línea de 16,7 ms, FPS actual/mín/medio y latencia entrada→movimiento del objetivo (Xogador/Brazo en Xeringas). Solo en Editor y Development Build (o con PANEL_DEPURACION). `LatProbe.cs` se deja como estaba.

- [ ] Modo de ejecución de NPCs basado en datos: definir su comportamiento mediante archivos estructurados de funcionamiento (en lugar de lógica fija en scripts).

## Build/Entrega

- [ ] Build WebGL actualizada. Hay una build WebGL de mayo de 2026 en `PROJECT/prototipos/patinete/builds/`, anterior a los cambios de diciembre.
- [ ] Build final para la plataforma objetivo y subida a itch.io con la ficha del juego. (PLANIFICACION semana 8)
- [ ] Vídeo de presentación de 7-10 min. Ya existe `VIDEO/A CABALO DA NAVALLA.mp4`; revisar si sigue valiendo para la versión actual. (README guía, fase 2; PLANIFICACION semana 7)
- [x] Ajustes de rendimiento URP/Calidad + icono (menú `Publicacion/Aplicar ajustes de rendimiento`, `Assets/Editor/Publicacion/AjustesRendimiento.cs`): PC_RPAsset sombras 50 m, 2 cascadas, 1024, sin soft ni sombras adicionales, renderScale 0.85, sin opaque texture; PC_Renderer SSAO off (Decal se mantiene); LO lodBias 1, mipmap limit 1, vSync 1, sombras 50; PC mipmap limit 0; icono `Assets/Tienda/icono_1024.png`. (Constructor y Publicación, 15 dic 2026)
- [x] Build Steam del arcade (hecha como «Xiringas», antes del cambio de nombre a «Non me xiringues»): Windows x64 IL2CPP (stripping Low, Release), solo ArcadeXeringas + Xeringas, productName temporal «Xiringas» (menú `Publicacion/Build Xiringas Win64 (IL2CPP)`, salida `PROJECT/prototipos/patinete/builds/Xiringas_Win64/`, 126 MB, 11:40 min, 0 errores; arranca en GT 710 con D3D11). Lo que no se sube va en `builds/Xiringas_NoDistribuir/`. (Constructor y Publicación, 15 dic 2026)
- [x] Arte y textos de Steam de «Non me xiringues» (regenerados el 15 dic 2026 con el título nuevo) en `ASSETS/tienda/steam/`: cápsulas, library capsule/header/hero/logo, icono 184, 6 capturas 1920×1080, `ficha_steam.md` y `guia_steamworks.md`. (Constructor y Publicación, 15 dic 2026) Versiones con «Xiringas» en el box: /workspace/tienda/steam/prev_xiringas/.
- [ ] Cuenta de Steamworks, pago de Steam Direct (100 USD) y App ID: paso personal (alta, banco, impuestos e identidad), ver `ASSETS/tienda/steam/guia_steamworks.md`. (Constructor y Publicación)
- [ ] Repetir las capturas de Steam desde la build final a 1920×1080 nativo (las actuales salen del vídeo v11 a 720p). (Constructor y Publicación)
- [x] Rehacer build arcade como «Non me xiringues» cuando Unity Juego termine los textos. Hecho 16/12/2026: builds/NonMeXiringues_Win64/NonMeXiringues.exe (IL2CPP, 126 MB, 2:47 min, 0 errores, 0 avisos) y zip builds/NonMeXiringues_Win64_itch.zip (49 MB). (Constructor y Publicación)
- [x] Material de itch.io (ASSETS/tienda/itch)
- [x] Publicar Non me xiringues gratis en itch.io

## Modos de juego (ideas, por decidir)

- [ ] Modo arcade, estilo recreativa: la historia empieza y acaba en una misma partida, encadenando las escenas sin guardar progreso. Convive con el modo historia definido en el GDD.
  - [x] Modo arcade de Xeringas (primer produto): escena ArcadeXeringas (título e attract con demo da mellor repetición, intro, partida, final con puntuación, iniciais e récords top 10 en JSON, sen tocar progress.json).
  - [x] Arcade v16 (aplicado e verificado): cada partida empeza en 0 EUR; ao morir (ou gañar) pásase sempre polas iniciais de 3 caracteres (CH/Ñ), aínda fóra do top 10 (non se garda), e despois GAME OVER, título e partida nova a 0 EUR. Top 3 de repeticións separado: historia en repeticions/, arcade en repeticions_arcade/ (a demo só usa as arcade).
  - [ ] Arcade standalone: build de proba Windows OK (%TEMP%\xer\build_arcade_test\, ~128 MB, ArcadeXeringas + Xeringas). Pendente: productName "propotipo-patinete" (título da ventá), probar intro e pausa na build co mando/teclado (non se puido dar o foco á ventá por script). Cowboy Movie SDF non ten rasterizadas as vogais con til: no HUD vai "LANZALLAS" sen til.
- [x] Grabador de partidas en el juego: grabar el estado por frame (posiciones, acciones y semilla) en un fichero ligero, guardar las mejores y reproducirlas en el menú principal como demo de la vieja escuela (attract mode).
  - Hecho (13 dic 2026): repeticiones híbridas en Xeringas (RepeticionXeringas.cs: entrada por frame + dt + foto del estado cada 1 s, RNG con semilla, binario .xrep en persistentDataPath/repeticions, top 3 automático) y attract mode en Main (AtraccionMenu.cs, 20 s de inactividad).
- [ ] Modo historia: arranca directamente en Xeringas antes do menú Main con 50 € (XogoXeringas.dineiroInicialHistoriaCents = 5000, xa configurable); ao morrer vai ao menú principal e de aí segue á Playa como xa funciona; gañar Xeringas queda como oco para un segundo final («non caíches nas drogas»).
- [ ] Vídeo de partida completa de Xeringas v11 feito con Unity Recorder 5.1.8 + piloto automático (PilotoXeringas.cs, Tools/Xeringas/Grabar partida): VIDEO/partida_xeringas_v11.mp4. Pendente: revisar o piloto cando cambie a mecánica e, se se quere, gravar con son (o Recorder en modo MP4 vai a ~1 fps nesta GPU; úsase secuencia JPEG + ffmpeg).
- [x] SFX Xiringas (ElevenLabs): 25 eventos (50 clips, 2 variantes) en ASSETS/AUDIO/xeringas/sfx y Assets/Audio/SFX/Xeringas; SonsXeringas.cs + Resources/Audio/SonsXeringas.asset (Tools/Xeringas/Construir sons), salida al grupo SFX del mixer.
- [ ] Voces del camello grabadas por Rutita en ElevenLabs
