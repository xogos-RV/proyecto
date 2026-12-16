# Guía Steamworks para publicar «Non me xiringues» (desde cero)

Guía paso a paso para alguien que no ha publicado nunca en Steam. Los datos (tarifa, plazos y tamaños) están comprobados en la documentación oficial de Steamworks a **15 de diciembre de 2026**, con el enlace a la fuente en cada apartado. Valve puede cambiarlos: repasad los enlaces antes de pagar.

> Lo que tienes que hacer tú (no lo puede hacer ningún agente): crear la cuenta, firmar, pagar y verificar tu identidad, tus datos fiscales y tu banco. Todo lo demás (build, arte y textos) ya está preparado en `ASSETS\tienda\steam\`.

---

## Resumen de plazos y costes
| Qué | Dato oficial | Fuente |
|---|---|---|
| Tarifa Steam Direct | **100 USD por juego** (o el equivalente). No se devuelve, pero se recupera cuando el juego llega a **1.000 USD de ingresos brutos ajustados** | [Steam Direct](https://partner.steamgames.com/steamdirect) |
| Papeleo (banco, impuestos e identidad) | **15–30 días** | [Steam Direct](https://partner.steamgames.com/steamdirect) |
| Verificación fiscal | **hasta 30 días** (pueden pedir más documentos) | [Onboarding](https://partner.steamgames.com/doc/gettingstarted/onboarding) |
| Espera mínima entre el pago y el lanzamiento | **21 días** | [Steam Direct](https://partner.steamgames.com/steamdirect) |
| Página «Próximamente» visible antes de lanzar | **al menos 2 semanas** | [Coming Soon](https://partner.steamgames.com/doc/store/coming_soon) |
| Revisión de la página de tienda | normalmente **3–5 días laborables**; mandadla **al menos 7 días** antes de cuando la queráis publicar | [Release Process](https://partner.steamgames.com/doc/store/releasing) · [Review](https://partner.steamgames.com/doc/store/review_process) |
| Revisión de la build | **1–5 días** | [Steam Direct](https://partner.steamgames.com/steamdirect) |

**Calendario realista:** desde que pagas hasta que puedes lanzar pasan entre **5 y 7 semanas**: papeleo, luego la revisión de la página, luego 2 semanas como «Próximamente», y a la vez la revisión de la build.

---

## Paso 1 · Cuenta de Steam y alta en Steamworks
1. Si no tienes cuenta de Steam, créala en https://store.steampowered.com/join. Ponle teléfono o Steam Guard móvil: hará falta para publicar builds en un juego ya lanzado ([Uploading](https://partner.steamgames.com/doc/sdk/uploading)).
2. Entra en https://partner.steamgames.com y pulsa **unirse al programa Steamworks (Steam Direct)** ([Steam Direct](https://partner.steamgames.com/steamdirect)).
3. Firma por vía electrónica el **acuerdo de confidencialidad (NDA)** y el **Steam Distribution Agreement** ([Onboarding](https://partner.steamgames.com/doc/gettingstarted/onboarding)).

## Paso 2 · Identidad («Company Identification»)
- Escribe tu **nombre y apellidos legales**, sin alias ni apodos.
- Si publicas como persona física (sin empresa), en «Company Form» pon **Sole Proprietorship** y como «Company Name» tu nombre y apellidos legales ([Onboarding](https://partner.steamgames.com/doc/gettingstarted/onboarding)).
- Si publicáis los dos autores, decidid antes quién firma o si montáis una sociedad. Steam solo paga a la entidad que firma.
- Esto es solo la identidad legal ante Valve, que es privada. En la página pública de la tienda, **Developer** y **Publisher** se ponen como `Vayapedal`. Ver `ficha_steam.md`.

## Paso 3 · Pagar la tarifa Steam Direct
- **100 USD por cada juego** (el arcade «Non me xiringues» sería un juego y *A Cabalo da Navalla* otro). Se paga con cualquier método de Steam de tu región que **no sea el monedero de Steam** ([Steam Direct](https://partner.steamgames.com/steamdirect)).
- **No se devuelve.** Se recupera en el pago de ventas siguiente a que el juego llegue a 1.000 USD de ingresos brutos ajustados.
- Desde este pago empiezan a contar los **21 días** de espera mínima antes del lanzamiento.

## Paso 4 · Banco e impuestos
- **Banco:** IBAN/número de cuenta, código de ruta (SWIFT/BIC) y dirección del banco. **El titular de la cuenta tiene que coincidir con el nombre legal** que pusiste al darte de alta ([Steam Direct](https://partner.steamgames.com/steamdirect)).
- **Impuestos:** es un cuestionario. Si no eres de EE. UU., el formulario es del tipo **W-8BEN**: España tiene convenio fiscal con EE. UU., lo que reduce la retención si das tu NIF. Lo verifica un servicio externo, tarda **hasta 30 días** y mientras tanto no se puede cambiar ([Onboarding](https://partner.steamgames.com/doc/gettingstarted/onboarding)).
- Consulta con un gestor cómo declarar en España los ingresos de Steam (IRPF, y alta de autónomo si los ingresos son habituales). Esto no lo cubre la documentación de Steam.

## Paso 5 · Crear la app y obtener el App ID
1. Con el alta completada, ve al panel de Steamworks y pulsa **«Create New App…»** ([Coming Soon](https://partner.steamgames.com/doc/store/coming_soon)). Allí sale el **App ID** del juego, el número que lo identifica en Steam.
2. Ese App ID se usa en los scripts de subida (paso 9). Normalmente viene con un **depot** por defecto, cuyo ID suele ser el App ID + 1.
3. Para publicar sin más **no hace falta el SDK de Steam (Steamworks.NET) dentro del juego**. Solo haría falta para logros, marcadores online u overlay avanzado, y sería una tarea aparte (habría que instalar un paquete y Rutita tendría que dar el visto bueno).

## Paso 6 · Página de la tienda («Store Presence»)
En la página de la app, sigue la lista de comprobación de **«Your Store Presence»**. Todo lo de esa sección es obligatorio para poder publicar la página ([Coming Soon](https://partner.steamgames.com/doc/store/coming_soon)).
- **Textos:** están en `ficha_steam.md` (descripción breve, descripción larga, características, etiquetas, requisitos e idiomas).
- **Cuestionario de contenido:** tiene 3 partes (contenido general, contenido para adultos e IA generativa) y es obligatorio antes de mandar nada a revisión ([Content Survey](https://partner.steamgames.com/doc/gettingstarted/contentsurvey)). La nota sobre drogas e IA está en `ficha_steam.md`.
- **Arte** (tamaños oficiales; [Store Assets](https://partner.steamgames.com/doc/store/assets/standard) · [Library Assets](https://partner.steamgames.com/doc/store/assets/libraryassets)):

| Recurso | Tamaño | Archivo preparado |
|---|---|---|
| Header capsule | 920×430 | `header_capsule_920x430.png` |
| Small capsule | 462×174 (Steam genera 120×45 y 184×69) | `small_capsule_462x174.png` |
| Main capsule | 1232×706 | `main_capsule_1232x706.png` |
| Vertical capsule | 748×896 | `vertical_capsule_748x896.png` |
| Capturas | mínimo 1920×1080, 16:9 (mínimo 5) | `capturas/captura_01…06_1920x1080.png` |
| Library capsule | 600×900 | `library_capsule_600x900.png` |
| Library header | 920×430 | `library_header_920x430.png` |
| Library hero | 3840×1240, **sin texto**; la cara del personaje va en la zona segura central | `library_hero_3840x1240.png` |
| Library logo | PNG transparente de 1280 px de ancho o 720 px de alto | `library_logo_1280.png` |
| Icono de comunidad | 184×184 | `community_icon_184x184.png` |
| Fondo de página (opcional) | 1438×810 | si no lo subís, Steam lo genera a partir de la última captura |

- En las cápsulas solo puede ir el **nombre del juego**: ni frases ni premios ([Store Assets](https://partner.steamgames.com/doc/store/assets/standard)).
- **Precio:** se propone en Steamworks y Valve lo revisa junto con la página.

## Paso 7 · Revisión de la página y «Próximamente»
1. Cuando la lista esté completa, pulsa **«Mark as ready for review»**. Mándala **al menos 7 días laborables** antes de cuando la queráis publicar ([Coming Soon](https://partner.steamgames.com/doc/store/coming_soon)).
2. Cuando la aprueben, pulsa el botón verde **«Post as Coming Soon»**. La página pasa a ser pública, se abre el centro de la comunidad y la gente puede añadir el juego a su lista de deseados.
3. Tiene que estar **al menos 2 semanas** como «Próximamente» antes de lanzar ([Steam Direct](https://partner.steamgames.com/steamdirect)).
- Para publicar la página o lanzar el juego, la cuenta necesita los permisos **«Publish app changes to Steam»** y **«Manage pricing and discounts»** ([Release Process](https://partner.steamgames.com/doc/store/releasing)).

## Paso 8 · Preparar la instalación (lanzamiento y depots)
Todo esto está en la documentación de subida ([Uploading](https://partner.steamgames.com/doc/sdk/uploading)):
1. **Installation > General:** define al menos una **opción de lanzamiento**, con el ejecutable `NonMeXiringues.exe` y el sistema Windows. Elige también el nombre de la carpeta de instalación, por ejemplo `Non me xiringues`.
2. **Depots:** renombra el depot por defecto a «Non me xiringues Windows». Déjalo en todos los idiomas y todos los sistemas, porque solo hay versión de Windows.
3. **Publish:** publica los cambios de configuración.
4. **Associated Packages & DLC:** comprueba que el depot está en el paquete **Developer Comp**, para que podáis descargarlo vosotros.
5. **Redistribuibles:** Unity no necesita instalar nada aparte en Windows 10/11. No marques ninguno salvo que la revisión lo pida.

## Paso 9 · Subir la build con SteamPipe (ContentBuilder)
1. Crea, si quieres, una **cuenta de Steam solo para subir builds**, con los permisos «Edit App Metadata» y «Publish App Changes To Steam» ([Uploading](https://partner.steamgames.com/doc/sdk/uploading)).
2. Descarga el **Steamworks SDK** desde Steamworks y descomprímelo. Usarás `tools\ContentBuilder\`:
   - `builder\steamcmd.exe`: ejecútalo una vez para que se actualice.
   - `content\`: copia aquí **el contenido de** `PROJECT\prototipos\patinete\builds\NonMeXiringues_Win64\` (`NonMeXiringues.exe`, `NonMeXiringues_Data\`, `UnityPlayer.dll`, `UnityCrashHandler64.exe`, `D3D12\` y lo demás).
   - **No copies** `builds\NonMeXiringues_NoDistribuir\`, que guarda los símbolos de Burst («DoNotShip») y los intermedios de IL2CPP («BackUpThisFolder_ButDontShipItWithYourGame», unos 850 MB). El script de build ya los saca de `NonMeXiringues_Win64`, que pesa unos **126 MB**.
   - La carpeta de datos tiene que llamarse igual que el ejecutable (`NonMeXiringues_Data` para `NonMeXiringues.exe`). Si renombras uno, Unity no arranca ([Review](https://partner.steamgames.com/doc/store/review_process)).
3. Crea `scripts\app_build_nonmexiringues.vdf`, cambiando 1234560 y 1234561 por tu App ID y tu Depot ID:
```
"AppBuild"
{
	"AppID" "1234560"
	"Desc" "Non me xiringues v0.1.0"
	"ContentRoot" "..\content\"
	"BuildOutput" "..\output\"
	"Depots"
	{
		"1234561"
		{
			"FileMapping"
			{
				"LocalPath" "*"
				"DepotPath" "."
				"recursive" "1"
			}
			"FileExclusion" "*_DoNotShip*"
			"FileExclusion" "*_ButDontShipItWithYourGame*"
		}
	}
}
```
4. Sube la build:
```
tools\ContentBuilder\builder\steamcmd.exe +login TU_CUENTA_DE_BUILDS +run_app_build ..\scripts\app_build_nonmexiringues.vdf +quit
```
5. La build aparece en `https://partner.steamgames.com/apps/builds/<AppID>`. Desde ahí se pone **en vivo** en la rama `default` o en una rama beta privada para probar. Si prefieres no usar la línea de comandos, el SDK trae **SteamPipeGUI** para Windows ([Uploading](https://partner.steamgames.com/doc/sdk/uploading)).

## Paso 10 · Revisión de la build y lanzamiento
1. Completa la lista **«Game Build»**: build casi final en la rama `default` y opción de lanzamiento configurada. Luego pulsa **«Mark as ready for review»**. **Primero hay que haber mandado la página** ([Release Process](https://partner.steamgames.com/doc/store/releasing)).
2. La revisión de la build tarda **1–5 días**. Valve arranca el juego y comprueba que funciona y que coincide con la página ([Steam Direct](https://partner.steamgames.com/steamdirect)).
3. Antes de lanzar, alguien tiene que haber jugado **al menos 5 minutos desde Steam** (botón Jugar) en los últimos 7 días, o desde la última build ([Review](https://partner.steamgames.com/doc/store/review_process)).
4. Cuando todo esté aprobado, hayan pasado los 21 días desde el pago y la página lleve 2 semanas como «Próximamente», pulsa **Release** tú mismo. Steam avisa por correo a quien tenga el juego en su lista de deseados ([Coming Soon](https://partner.steamgames.com/doc/store/coming_soon)).

---

## Notas técnicas de esta build
- **Ruta:** `PROJECT\prototipos\patinete\builds\NonMeXiringues_Win64\NonMeXiringues.exe` (Windows x64, solo las escenas ArcadeXeringas y Xeringas). **Pendiente:** esta build aún no está hecha; la anterior, `builds\Xiringas_Win64\`, se hizo con el nombre «Xiringas».
- **Guardado:** como el productName de la build es «Non me xiringues», los récords se guardan en `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Non me xiringues\` (con espacios) (`arcade_xeringas_records.json` y `repeticions_arcade\`) y no se mezclan con *A Cabalo da Navalla*. Si algún día cambiáis companyName, esa carpeta también cambia.
- **Steam Cloud** (opcional, sin SDK): en Steamworks, *Cloud > Auto-Cloud*, se puede sincronizar esa carpeta.
