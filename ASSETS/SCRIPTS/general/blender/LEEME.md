# Scripts del flujo Blender → Unity

Documentación completa: [DOCS/FLUJO_BLENDER_UNITY.md](../../../DOCS/FLUJO_BLENDER_UNITY.md)

| Archivo | Para qué sirve |
|---|---|
| `exportar_fbx.py` | Lo ejecuta Blender sin ventana (`blender -b`). Exporta el `.blend` a FBX con ajustes fijos y apunta los SHA1 en el registro. |
| `exportar_fbx.ps1` | Lanzador: todos los modelos, `-Modelo <nombre>` o `-SoDesfasados`. |
| `modelos_blender.json` | Mapa editable `.blend` (desde la raíz del repo) → `.fbx` (desde el proyecto Unity) y ruta de Blender por defecto. |
| `rexistro_exportacions.json` | Lo escribe el exportador. Referencia de sincronía; se versiona y no se edita a mano. |

Regla: el `.blend` de `ASSETS/3D_MODELS/BLENDER/` es el único original; el FBX de `Assets/<Escena>/Modelos/` es generado y nunca se edita a mano.
En Unity: `Tools/Blender/Exportar modelos` y `Tools/Blender/Comprobar desfase`.
