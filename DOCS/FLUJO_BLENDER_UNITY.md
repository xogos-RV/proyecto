# Flujo Blender → Unity

Documento de referencia del flujo de modelos 3D de Blender a Unity y de cómo se mantienen sincronizados.
Resumen corto también en `TODO.md` → «Arte/Assets» → «Flujo Blender → Unity».

## 1. Principio: una sola fuente

- **El `.blend` de `ASSETS/3D_MODELS/BLENDER/<escena>/<objeto>/` es el ÚNICO original.** Todo cambio de geometría, UV o materiales de un modelo se hace ahí (en Blender).
- **El FBX de `PROJECT/prototipos/patinete/Assets/<Escena>/Modelos/<nombre>.fbx` es un artefacto generado** por el exportador. **Nunca se edita a mano** y **no se guarda una copia en `ASSETS`** (el duplicado que había junto al escenario se borró).
- Si el FBX se pierde o se estropea, se vuelve a exportar desde el `.blend`. Si el `.blend` cambia, el FBX queda «desfasado» y el Editor avisa (sección 6).
- No hace falta renderizar nada para pasar un modelo a Unity: lo que se exporta es la geometría (mallas, UVs, nombres de material). Un render solo produce imágenes.

```mermaid
flowchart LR
    B[".blend (ORIGINAL)<br/>ASSETS/3D_MODELS/BLENDER/&lt;escena&gt;/&lt;objeto&gt;/"]
    E["exportar_fbx.py<br/>(blender -b, ajustes fijos)"]
    F[".fbx (GENERADO)<br/>Assets/&lt;Escena&gt;/Modelos/"]
    I["ImportadorModelosBlender<br/>(AssetPostprocessor)"]
    C["Constructor de la escena<br/>(p.ej. XeringasConstrutor)"]
    S["Escena .unity"]
    R["rexistro_exportacions.json<br/>(SHA1 blend + fbx)"]
    D["Aviso de desfase<br/>ModelosBlender [InitializeOnLoad]"]

    B -->|Tools/Blender/Exportar modelos<br/>o exportar_fbx.ps1| E
    E --> F
    E -->|apunta hashes| R
    F --> I --> C --> S
    B -.compara SHA1.-> D
    F -.compara SHA1.-> D
    R -.hashes de la última exportación.-> D
```

## 2. Estructura de carpetas

Normas de `ASSETS`: carpetas de TIPO en MAYÚSCULAS, hijas de escena/objeto en minúsculas, `general` si no es de una escena.

```
proyecto/                                          (raíz del repo)
├── DOCS/FLUJO_BLENDER_UNITY.md                    este documento
├── ASSETS/
│   ├── 3D_MODELS/BLENDER/xeringas/escenario/
│   │   ├── xeringas_escenario.blend               ORIGINAL del escenario
│   │   └── capturas/                              renders de referencia (no van a Unity)
│   └── SCRIPTS/
│       ├── general/blender/
│       │   ├── exportar_fbx.py                    exportador (se ejecuta dentro de Blender)
│       │   ├── exportar_fbx.ps1                   lanzador PowerShell (todos / uno / desfasados)
│       │   ├── modelos_blender.json               MAPA .blend → .fbx + ruta de Blender
│       │   ├── rexistro_exportacions.json         SHA1 de la última exportación (se versiona)
│       │   └── LEEME.md                           resumen de estos archivos
│       └── xeringas/blender/escenario.py          genera el escenario de Xeringas en Blender
└── PROJECT/prototipos/patinete/Assets/
    ├── Editor/Blender/
    │   ├── ModelosBlender.cs                      menús + exportación desde Unity + aviso de desfase
    │   └── ImportadorModelosBlender.cs            importación fija de Assets/*/Modelos/*.fbx
    ├── Editor/XeringasConstrutor.cs               usa el FBX del escenario (usarModeloBlender)
    └── Xeringas/Modelos/xeringas_escenario.fbx    FBX GENERADO (no editar)
```

## 3. Scripts y responsabilidades

| Archivo | Qué hace | Quién lo ejecuta |
|---|---|---|
| `ASSETS/SCRIPTS/general/blender/exportar_fbx.py` | Exporta el `.blend` abierto a un FBX con ajustes fijos (sección 4), solo mallas, excluyendo la colección `Referencia`. Calcula SHA1 del `.blend` y del FBX y los escribe en el registro. | Blender en segundo plano (`blender -b ... --python`) |
| `ASSETS/SCRIPTS/general/blender/exportar_fbx.ps1` | Lee `modelos_blender.json`, localiza la raíz del repo y lanza Blender `-b` por cada modelo. Modos: todos, `-Modelo <nombre>`, `-SoDesfasados`. | PowerShell, o el menú de Unity (que hace lo mismo sin PowerShell) |
| `ASSETS/SCRIPTS/general/blender/modelos_blender.json` | Mapa editable: lista `modelos` con `blend` (ruta desde la raíz del repo) y `fbx` (ruta desde el proyecto Unity); `blender` (ruta por defecto de `blender.exe`); `proxectoUnity`. | Se edita a mano al añadir modelos |
| `ASSETS/SCRIPTS/general/blender/rexistro_exportacions.json` | Por cada `.blend`: `blend_sha1`, `fbx_sha1`, fecha, versión de Blender, objetos y triángulos. Es la referencia para saber si algo cambió. **Se versiona con git**; no editarlo a mano. | Lo escribe `exportar_fbx.py` |
| `ASSETS/SCRIPTS/xeringas/blender/escenario.py` | Reconstruye en Blender el escenario de Xeringas a partir de las medidas de `XeringasConstrutor.cs` (port de `Caixa`, `Parede`, `Cilindro`...). Borra la escena abierta y la regenera. Los modelos hechos a mano en Blender no lo necesitan. | Blender con ventana (blender-mcp `execute_code` o el Text Editor) |
| `Assets/Editor/Blender/ModelosBlender.cs` | Menús `Tools/Blender/Exportar modelos`, `Tools/Blender/Comprobar desfase` y `Tools/Blender/Ruta de Blender...`. `ExportarTodos()` lanza Blender con `System.Diagnostics.Process` y después `AssetDatabase.Refresh()`. `Comprobar()` compara SHA1 y avisa. | Unity Editor |
| `Assets/Editor/Blender/ImportadorModelosBlender.cs` | `AssetPostprocessor` para `Assets/<Escena>/Modelos/*.fbx`: escala 1, sin cámaras/luces/animación, no legible, normales del archivo, tangentes Mikk, materiales embebidos solo para conservar los nombres. | Unity, en cada importación |
| `Assets/Editor/XeringasConstrutor.cs` | `usarModeloBlender` (por defecto `true`): instancia el FBX en `Galeria/Escenario_Blender` con `ConstruirDesdeModeloBlender`, que asigna materiales del proyecto por nombre, colliders (BoxCollider; cápsula en cilindros; MeshCollider en `Suelo_Asfalto`; ninguno en `Chan_Fora`, `Luz_Rua` y `Cable`) y sombras como las primitivas. Con `false`, o si falta el FBX, usa las primitivas. | Menú `Tools/Xeringas/Construir escena` |

## 4. Ajustes de exportación y ejes

Exportación FBX (`exportar_fbx.py`), equivalente en el diálogo de Blender:

| Opción | Valor |
|---|---|
| Selección | solo los objetos seleccionados (mallas visibles fuera de `Referencia`) |
| Tipo de objeto | solo `MESH` (sin cámaras, luces, vacíos ni armatures) |
| Apply Scalings | `FBX All` (`apply_scale_options='FBX_SCALE_ALL'`) |
| Forward / Up | `-Z Forward`, `Y Up` |
| Apply Unit | activado (`apply_unit_scale=True`) |
| Apply Transform | activado (`bake_space_transform=True`) |
| Escala global | 1.0 (metros) |
| Suavizado | `Face` |
| Animación | desactivada |
| Texturas | no se incrustan (`path_mode='AUTO'`) |

**Conversión de ejes.** Blender es Z-arriba y Unity Y-arriba. Los modelos se construyen en Blender con:

```
Blender (X, Y, Z) = (-x, -z, y)   a partir de Unity (x, y, z)
Unity   (x, y, z) = (-X,  Z, -Y) a partir de Blender (X, Y, Z)
```

Con Forward `-Z`, Up `Y` y Apply Transform, el FBX deshace esa conversión: el origen y la orientación coinciden con los de la escena de Unity (comprobado en Xeringas: bounds de las 48 piezas iguales a 1 mm a los de las primitivas). En un modelo hecho a mano hay que respetar esa orientación en Blender (el «delante» de Unity, +Z, es −Y en Blender) o comprobarlo al importar.

## 5. Materiales y texturas

- Los shaders de Blender **no pasan a URP**. Lo que viaja en el FBX es el **nombre del material** y el reparto por submalla.
- Por eso los materiales de Blender deben llamarse **igual que los `.mat` de `Assets/<Escena>/Materiais`** (p.ej. `Formigon`, `Baldosa`, `Persiana`). El constructor los busca por nombre en su clase `Materiais` y asigna `sharedMaterials`; si un nombre no existe, deja un aviso en la consola.
- Las texturas viven en `Assets/<Escena>/Texturas` y las usan esos materiales. En Blender solo sirven para ver el modelo; conviene enlazarlas desde ahí y no empaquetarlas en el `.blend`.
- Los materiales embebidos del FBX quedan dentro del propio FBX (`materialLocation = InPrefab`), no se crean `.mat` sueltos.

## 6. Sincronía

1. **Registro por contenido (SHA1).** Al exportar, `exportar_fbx.py` guarda el SHA1 del `.blend` y del FBX en `rexistro_exportacions.json`. Se usa hash y no fecha porque git y las copias cambian las fechas de los archivos.
2. **Aviso automático.** `ModelosBlender` (`[InitializeOnLoad]`) comprueba al abrir el Editor y tras cada recompilación, y escribe un `Debug.LogWarning` que empieza por `[Blender]` si:
   - falta el `.blend` original;
   - falta el FBX;
   - el SHA1 del `.blend` cambió desde la última exportación → «FBX DESACTUALIZADO»;
   - el SHA1 del FBX no es el exportado → «el FBX no es el que se exportou» (editado a mano o de otra exportación).
3. **Aviso manual:** `Tools/Blender/Comprobar desfase` hace la misma comprobación y resume «modelos ao día / desfasados».
4. **Exportar solo lo desfasado:** `exportar_fbx.ps1 -SoDesfasados`.
5. Si un `.blend` no está en el registro, se compara por fecha (`mtime`) como respaldo.

## 7. Cómo se usa

### Modificar un modelo existente
1. Abrir el `.blend` en `ASSETS/3D_MODELS/BLENDER/<escena>/<objeto>/`, hacer los cambios y **guardar** (`Ctrl+S`).
2. Exportar: `Tools/Blender/Exportar modelos` en Unity, o
   ```powershell
   powershell -File ASSETS\SCRIPTS\general\blender\exportar_fbx.ps1 -Modelo xeringas_escenario
   ```
3. Unity reimporta el FBX solo. Si la escena se genera con un constructor, **reconstruirla** (Xeringas: `Tools/Xeringas/Construir escena`), porque los colliders y materiales se asignan al construir.
4. `Tools/Blender/Comprobar desfase` → «Todos os FBX están ao día».

### Añadir un modelo nuevo
1. Guardar el `.blend` en `ASSETS/3D_MODELS/BLENDER/<escena>/<objeto>/<nombre>.blend`. Escala en metros y la orientación de la sección 4. Las cámaras y guías van en una colección `Referencia`.
2. Añadir una entrada en `modelos_blender.json`:
   ```json
   { "blend": "ASSETS/3D_MODELS/BLENDER/xeringas/camello/camello.blend", "fbx": "Assets/Xeringas/Modelos/camello.fbx" }
   ```
3. Exportar y comprobar el desfase como arriba.
4. Usarlo en Unity desde el constructor de la escena (instanciar el FBX y asignar materiales por nombre), sin colocar ni editar a mano en la escena.

### Volver a primitivas (Xeringas)
Ejecutar por el Pipeline o con un script de Editor `XeringasConstrutor.usarModeloBlender = false;` y después `XeringasConstrutor.Construir(true)`. Para volver al FBX, `usarModeloBlender = true`.

### Cambiar la ruta de Blender
- En Unity: `Tools/Blender/Ruta de Blender...` (se guarda en `EditorPrefs` de ese PC).
- Desde PowerShell: `-Blender "C:\ruta\blender.exe"`, o cambiar `blender` en `modelos_blender.json` (por defecto `C:\Program Files\Blender Foundation\Blender 4.0\blender.exe`).

### Menús y comandos (resumen)
| Acción | Unity | Consola (raíz del repo) |
|---|---|---|
| Exportar todos | `Tools/Blender/Exportar modelos` | `powershell -File ASSETS\SCRIPTS\general\blender\exportar_fbx.ps1` |
| Exportar uno | — | `... exportar_fbx.ps1 -Modelo <nombre>` |
| Exportar solo desfasados | — | `... exportar_fbx.ps1 -SoDesfasados` |
| Comprobar sincronía | `Tools/Blender/Comprobar desfase` | — |
| Reconstruir Xeringas | `Tools/Xeringas/Construir escena` | — |

## 8. blender-mcp frente a exportación sin ventana

- **blender-mcp** (addon «MCP for Blender»): Blender **con ventana** abre un servidor en `127.0.0.1:9876`. Sirve para **modelar y ver los cambios en directo** (crear geometría con `execute_code`, consultar la escena, sacar capturas del viewport). **No se usa para exportar.**
- **Exportación sin ventana (`blender -b`)**: la usa el exportador. No necesita el addon ni el servidor, funciona con Blender cerrado y siempre aplica los mismos ajustes. Por eso la exportación es reproducible.
- Si guardas desde la ventana de Blender con mcp, recuerda exportar después: guardar el `.blend` no actualiza el FBX.

## 9. Copias automáticas de Blender

Blender guarda `*.blend1` (y a veces `.blend2`) al guardar. Están en `.gitignore` y no deben añadirse a git.

## 10. Checklist antes de commitear un cambio de modelo

- [ ] El `.blend` está guardado en `ASSETS/3D_MODELS/BLENDER/<escena>/<objeto>/`.
- [ ] Exportado con `Tools/Blender/Exportar modelos` o `exportar_fbx.ps1` (no a mano desde el diálogo de Blender).
- [ ] `Tools/Blender/Comprobar desfase` dice que todo está al día.
- [ ] `rexistro_exportacions.json` cambió y se incluye en el commit.
- [ ] El FBX está en `Assets/<Escena>/Modelos/` con su `.meta`; no hay copia del FBX en `ASSETS`.
- [ ] Materiales con nombres que existen en `Assets/<Escena>/Materiais`; consola sin avisos de material desconocido.
- [ ] Escena reconstruida con su constructor si depende del modelo; captura comparada con la anterior.
- [ ] Ningún `*.blend1` en `git status`.
