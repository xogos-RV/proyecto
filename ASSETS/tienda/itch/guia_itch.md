# Guía: publicar «Non me xiringues» gratis en itch.io

Material en `ASSETS\tienda\itch\`: `cover_630x500.png`, `banner_960x300.png`, `captura_01…06_1920x1080.png`, `ficha_itch.md`.
Página prevista: `https://USUARIO.itch.io/non-me-xiringues` (sustituye USUARIO por tu nombre de usuario de itch.io).

> Crear la cuenta, iniciar sesión y publicar lo haces tú. Yo preparo el material y, si me das permiso, puedo subir la build.

## 1. Crear el proyecto
1. Entra en https://itch.io con tu cuenta (inicio de sesión con GitHub).
2. Arriba a la derecha: **Dashboard** → **Create new project** (en algunas versiones, *Upload new project*).
3. Rellena (detalle de cada valor en `ficha_itch.md`):
   - **Title:** `Non me xiringues`
   - **Project URL:** cambia lo que proponga itch por `non-me-xiringues`.
   - **Short description or tagline:** la tagline de `ficha_itch.md`.
   - **Classification:** **Games**.
   - **Kind of project:** **Downloadable**.
   - **Release status:** **Released**.
   - **Pricing:** **No payments** (gratis, sin pagos ni donaciones).
   - **Créditos:** «Desarrollo: Vayapedal».

## 2. Subir la build
Primero hay que tener la build nueva: `PROJECT\prototipos\patinete\builds\NonMeXiringues_Win64\` (con `NonMeXiringues.exe`). Todavía no está hecha: se hará cuando Unity Juego termine los textos.

### Opción A · Zip a mano (sin instalar nada)
1. En el Explorador, entra en `builds\NonMeXiringues_Win64\`, selecciona **todo lo que hay dentro** (`NonMeXiringues.exe`, `NonMeXiringues_Data`, DLLs…), clic derecho → *Comprimir en archivo ZIP*. Que el exe quede en la raíz del zip, no dentro de otra carpeta.
2. En **Uploads** → **Upload files**, sube el zip.
3. Marca la plataforma **Windows**.
4. Opcional: en el nombre visible puedes poner, por ejemplo, `Non me xiringues (Windows)`.

### Opción B · butler (subidas incrementales; solo con tu visto bueno para instalarlo)
1. Descarga butler desde https://itch.io/docs/butler/ e instálalo (o usa la app de itch.io, que lo incluye). Comprueba con `butler version`.
2. Inicia sesión (abre el navegador para autorizar):
   ```
   butler login
   ```
3. Sube la carpeta de la build al canal `windows` (butler comprime y sube solo lo que cambió):
   ```
   butler push builds\NonMeXiringues_Win64 USUARIO/non-me-xiringues:windows
   ```
   Ejecútalo desde `PROJECT\prototipos\patinete\`. Para numerar versiones: `--userversion 1.0`.
4. Ver las builds subidas: `butler status USUARIO/non-me-xiringues`.

## 3. Descripción, arte y metadatos
1. **Description:** pega el texto de `ficha_itch.md` y dale formato con el editor (títulos con **Header 2**).
2. **Cover image:** `cover_630x500.png`.
3. **Screenshots:** sube `captura_01_1920x1080.png` … `captura_06_1920x1080.png`.
4. **Gameplay video or trailer:** opcional; enlace de YouTube o Vimeo si subís el vídeo de partida.
5. **Genre:** Action. **Tags:** los 10 de `ficha_itch.md`.
6. Guarda y, en la pestaña **Metadata**, pon **Made with: Unity**, sesión de pocos minutos, mando y teclado.
7. **Save & view page** para verla en privado (las páginas nuevas son borrador por defecto).
8. Opcional: **Edit theme** en la página → **Banner** = `banner_960x300.png`, y ajusta colores oscuros.

## 4. Publicar
1. Prueba la descarga desde la página en borrador: baja el zip, descomprímelo y ejecuta `NonMeXiringues.exe`.
2. Edita el proyecto → **Visibility & access** → **Public** → **Save**.
3. Ya está publicado y se puede descargar gratis.

## Actualizar más adelante
- Con zip: sube el nuevo, marca Windows y borra el anterior.
- Con butler: repite `butler push` al mismo canal `windows`.

Fuentes: https://itch.io/docs/creators/getting-started · https://itch.io/docs/creators/pricing · https://itch.io/docs/creators/design · https://itch.io/docs/butler/pushing.html · https://itch.io/docs/butler/login.html
