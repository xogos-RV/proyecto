# Documentacion do fluxo Blender -> Unity e da sincronia: DOCS/FLUJO_BLENDER_UNITY.md
#
# Exporta o .blend aberto (blender -b <ficheiro.blend> --python exportar_fbx.py -- <saida.fbx> [rexistro.json] [clave])
# a FBX para Unity con axustes FIXOS. O .blend de ASSETS e o UNICO orixinal; o FBX de Unity e un artefacto xerado.
# Conversion de eixos: Blender (X, Y, Z) Z-arriba -> Unity (-X, Z, -Y) Y-arriba; e dicir, Unity (x, y, z) = Blender (-x, -z, y)
# (Forward -Z, Up Y, Apply Transform). Exporta so mallas; a coleccion "Referencia" (camaras, guias) nunca se exporta.
import bpy, sys, os, json, hashlib, datetime

def sha1(ruta):
    h = hashlib.sha1()
    with open(ruta, 'rb') as f:
        for b in iter(lambda: f.read(1 << 20), b''): h.update(b)
    return h.hexdigest()

def en_referencia(ob):
    return any(c.name.startswith('Referencia') for c in ob.users_collection)

def main():
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    if not args: raise SystemExit('uso: blender -b ficheiro.blend --python exportar_fbx.py -- saida.fbx [rexistro.json] [clave]')
    saida = os.path.abspath(args[0])
    rexistro = os.path.abspath(args[1]) if len(args) > 1 else None
    clave = args[2] if len(args) > 2 else os.path.basename(bpy.data.filepath)
    os.makedirs(os.path.dirname(saida), exist_ok=True)
    if bpy.context.object and bpy.context.object.mode != 'OBJECT': bpy.ops.object.mode_set(mode='OBJECT')
    for ob in bpy.context.view_layer.objects: ob.select_set(False)
    mallas = [ob for ob in bpy.context.view_layer.objects if ob.type == 'MESH' and not en_referencia(ob) and ob.visible_get()]
    for ob in mallas: ob.select_set(True)
    if not mallas: raise SystemExit('ningunha malla para exportar')
    bpy.ops.export_scene.fbx(filepath=saida, use_selection=True, use_visible=True, object_types={'MESH'},
        global_scale=1.0, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y', bake_space_transform=True,
        use_mesh_modifiers=True, mesh_smooth_type='FACE', use_tspace=False, use_custom_props=False,
        add_leaf_bones=False, bake_anim=False, path_mode='AUTO', embed_textures=False)
    tris = sum(sum(len(p.vertices) - 2 for p in ob.data.polygons) for ob in mallas)
    info = {'blend_sha1': sha1(bpy.data.filepath), 'fbx_sha1': sha1(saida), 'obxectos': len(mallas), 'triangulos': tris,
            'exportado': datetime.datetime.now().isoformat(timespec='seconds'), 'blender': bpy.app.version_string}
    if rexistro:
        datos = {}
        if os.path.exists(rexistro):
            with open(rexistro, encoding='utf-8') as f: datos = json.load(f)
        datos[clave] = info
        with open(rexistro, 'w', encoding='utf-8', newline='\n') as f: json.dump(datos, f, indent=2, ensure_ascii=False, sort_keys=True)
    print('EXPORTADO_FBX ' + json.dumps({'saida': saida, **info}))

main()
