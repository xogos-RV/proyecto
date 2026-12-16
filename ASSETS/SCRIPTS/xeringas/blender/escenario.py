# ==============================================================================
# escenario.py - xera en Blender o ESCENARIO da pista de Xeringas (o .blend orixinal)
# Executar dentro de Blender CON VENTANA: blender-mcp execute_code, ou o Text Editor.
# Gardase en ASSETS/3D_MODELS/BLENDER/xeringas/escenario/xeringas_escenario.blend (UNICO orixinal).
# Despois hai que EXPORTAR a Unity: Tools/Blender/Exportar modelos ou
#   powershell -File ASSETS/SCRIPTS/general/blender/exportar_fbx.ps1 -Modelo xeringas_escenario
# Documentacion do fluxo Blender -> Unity e da sincronia: DOCS/FLUJO_BLENDER_UNITY.md
# ==============================================================================

import bpy, bmesh, math, os, json
from mathutils import Vector

ROOT = r"J:\programacion\FP_a__Distancia\_JUEGOS\PROYECTO\proyecto"
OUT = ROOT + r"\ASSETS\3D_MODELS\BLENDER\xeringas\escenario"
TEX = ROOT + r"\PROJECT\prototipos\patinete\Assets\Xeringas\Texturas"
CELL = 2.0  # subdivision maxima das caras (o construtor usa 1 m polo depth priming/neboa por vertice)

# Xera o escenario da pista de Xeringas no Blender aberto (blender-mcp execute_code ou Text Editor) a partir das
# medidas e funcions de PROJECT/prototipos/patinete/Assets/Editor/XeringasConstrutor.cs (Caixa, Parede, Cilindro...).
# Despois gardase o .blend (ORIXINAL) e expórtase a Unity con ASSETS/SCRIPTS/general/blender/exportar_fbx.ps1.
# --- medidas (XeringasConstrutor.cs l.31-53)
AltoOco=2.9; AnchoOco=4.6; MedioColumna=0.45; FondoColumna=0.9; GrosorFachada=0.5; AltoTeito=3.05; D=4.0
ZEscalon=29.0; Fondo=7.4*D; Baixada=0.57; NChanzos=3; TramoChanzo=0.4; ZParedeFondo=Fondo+5.4
AltoViga=5.4; AnchoFachada=16.0; BordoOco=MedioColumna+AnchoOco; NivelChan=-0.3; AltoChanzo=0.3
VentaZ0,VentaZ1,VentaY0,VentaY1 = 1.9,3.7,0.45,2.55

def U2B(v):  # Unity (x,y,z) Y-arriba/Z-adiante -> Blender (-x,-z,y); o FBX (-Z fwd, Y up) desfai isto
    return Vector((-v[0], -v[2], v[1]))

# --- limpar escena
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
for c in list(bpy.data.collections): bpy.data.collections.remove(c)
for me in list(bpy.data.meshes): bpy.data.meshes.remove(me)
for ma in list(bpy.data.materials): bpy.data.materials.remove(ma)
sc = bpy.context.scene
sc.unit_settings.system = 'METRIC'; sc.unit_settings.scale_length = 1.0

# --- materiais (nome Unity, textura, cor, unlit, smoothness) - Materiais() l.178-215
W=(1,1,1)
MAT = {
 'Formigon':('xer_fachada_branca',W,False,0.15), 'Columna_Fronte':('xer_columna_fronte',W,False,0.15),
 'Columna_Lateral':('xer_columna_lateral',W,False,0.15), 'Baixante':('xer_baixante',W,False,0.3),
 'Baixante_Gris':(None,(0.45,0.46,0.48),False,0.3), 'Tubo_Crema':(None,(0.78,0.72,0.58),False,0.35),
 'Chanzo_Arriba':('xer_chanzo_arriba',W,False,0.1), 'Chanzo_Fronte':('xer_chanzo_fronte',W,False,0.1),
 'Asfalto':('xer_asfalto',W,False,0.05), 'Cable':(None,(0.05,0.05,0.05),False,0.3),
 'Parede_Grafitis':('xer_parede_grafitis',W,False,0.08), 'Parede_Lisa':('xer_parede_lisa',W,False,0.08),
 'Azulexo_Liso':('xer_azulexo_liso',W,False,0.38), 'Baldosa':('xer_baldosa',W,False,0.18),
 'Teito':('xer_formigon',(0.8,0.78,0.75),False,0.05), 'Columna_Redonda':('xer_columna_redonda',W,False,0.1),
 'Columna_Cadrada':('xer_formigon',(0.3,0.29,0.27),False,0.06), 'Persiana':('xer_persiana',W,False,0.3),
 'Azulexo_Grafitis':('xer_azulexo_grafitis',W,False,0.38), 'Porta_Escura':(None,(0.025,0.022,0.02),False,0.05),
 'Parede_Habitaculo':('xer_formigon',(0.62,0.61,0.57),True,0), 'Venta_Textura':('xer_ventana',(1.35,1.35,1.3),True,0),
 'Marco_Branco':(None,(1.5,1.5,1.45),True,0), 'Luz_Rua':(None,(4.5,4.4,4.1),True,0),
 'Chan_Fora':('xer_asfalto',(1.6,1.6,1.6),True,0),
}
mats = {}
def mat(nome):
    if nome in mats: return mats[nome]
    tex,col,unlit,sm = MAT[nome]
    m = bpy.data.materials.new(nome); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear()
    outn = nt.nodes.new('ShaderNodeOutputMaterial'); outn.location=(600,0)
    mx = max(col); c = tuple(x/mx for x in col) if mx>1 else col
    if unlit:
        sh = nt.nodes.new('ShaderNodeEmission'); sh.inputs['Strength'].default_value = max(1.0,mx); inp = sh.inputs['Color']
    else:
        sh = nt.nodes.new('ShaderNodeBsdfPrincipled'); sh.inputs['Roughness'].default_value = 1-sm; inp = sh.inputs['Base Color']
    sh.location=(300,0); nt.links.new(sh.outputs[0], outn.inputs['Surface'])
    m.diffuse_color = (c[0],c[1],c[2],1)
    if tex:
        im = bpy.data.images.load(os.path.join(TEX, tex+'.png'), check_existing=True)
        tn = nt.nodes.new('ShaderNodeTexImage'); tn.image = im; tn.location=(-300,0)
        if c != W:
            mix = nt.nodes.new('ShaderNodeMixRGB'); mix.blend_type='MULTIPLY'; mix.inputs[0].default_value=1; mix.location=(0,0)
            nt.links.new(tn.outputs['Color'], mix.inputs[1]); mix.inputs[2].default_value=(c[0],c[1],c[2],1)
            nt.links.new(mix.outputs[0], inp)
        else:
            nt.links.new(tn.outputs['Color'], inp)
    else:
        inp.default_value = (c[0],c[1],c[2],1)
    m['unity_material'] = nome
    mats[nome] = m; return m

# --- coleccions
def col(nome, pai=None):
    c = bpy.data.collections.new(nome)
    (pai or sc.collection).children.link(c); return c

class Cara:
    def __init__(s, m, tu=1.0, tv=None, encaixar=False): s.m=m; s.tu=tu; s.tv=tu if tv is None else tv; s.encaixar=encaixar
def Enc(m): return Cara(m, encaixar=True)
def Todas(c, sen=()):  # sen: indices de caras ocultas que se quitan
    return [None if i in sen else c for i in range(6)]

N = [Vector((1,0,0)),Vector((-1,0,0)),Vector((0,1,0)),Vector((0,-1,0)),Vector((0,0,1)),Vector((0,0,-1))]
R = [Vector((0,0,1)),Vector((0,0,-1)),Vector((1,0,0)),Vector((1,0,0)),Vector((-1,0,0)),Vector((1,0,0))]
A = [Vector((0,1,0)),Vector((0,1,0)),Vector((0,0,1)),Vector((0,0,-1)),Vector((0,1,0)),Vector((0,1,0))]
STATS = {'obj':0,'tris':0}

def Caixa(nome, colec, mn, mx, caras, rot=None):
    """Port de Caixa() (l.324): UVs iguais (mundo/tile ou encaixada). rot(v)->v opcional en coords Unity."""
    mn=Vector(mn); mx=Vector(mx); centro=(mn+mx)*0.5; medio=(mx-mn)*0.5
    ce = rot(centro) if rot else centro
    bm = bmesh.new(); uvl = bm.loops.layers.uv.new('UVMap')
    slots = []
    for f in range(6):
        c = caras[f]
        if c is None: continue
        n,r,u = N[f],R[f],A[f]
        hw=abs(medio.dot(r)); hh=abs(medio.dot(u)); hd=abs(medio.dot(n)); cc=n*hd
        nu=max(1,math.ceil(2*hw/CELL-1e-6)); nv=max(1,math.ceil(2*hh/CELL-1e-6))
        if c.m.name not in slots: slots.append(c.m.name)
        mi = slots.index(c.m.name)
        grid=[]; uvs=[]
        for j in range(nv+1):
            row=[]; urow=[]
            for i in range(nu+1):
                v = cc + r*(-hw+2*hw*i/nu) + u*(-hh+2*hh*j/nv)
                if c.encaixar: uv=(v.dot(r)/(2*hw)+0.5, v.dot(u)/(2*hh)+0.5)
                else:
                    w=v+centro; uv=(w.dot(r)/c.tu, w.dot(u)/c.tv)
                wv = v+centro
                if rot: wv = rot(wv)
                row.append(bm.verts.new(U2B(wv)-U2B(ce))); urow.append(uv)
            grid.append(row); uvs.append(urow)
        nb = U2B(n) if not rot else (U2B(rot(centro+n))-U2B(rot(centro)))
        for j in range(nv):
            for i in range(nu):
                idx=[(j,i),(j,i+1),(j+1,i+1),(j+1,i)]
                fc = bm.faces.new([grid[a][b] for a,b in idx])
                fc.normal_update()
                if fc.normal.dot(nb) < 0:
                    fc.normal_flip(); idxl = idx[::-1]
                else: idxl = idx
                # asignar UV por vertice
                for lp in fc.loops:
                    for (a,b) in idx:
                        if grid[a][b] is lp.vert: lp[uvl].uv = uvs[a][b]
                fc.material_index = mi; fc.smooth=False
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    for s in slots: me.materials.append(mats[s] if s in mats else mat(s))
    ob = bpy.data.objects.new(nome, me); ob.location = U2B(ce); colec.objects.link(ob)
    STATS['obj']+=1; STATS['tris']+=sum(len(p.vertices)-2 for p in me.polygons)
    return ob

def Cilindro(nome, colec, centro, radio, alto, m, segs=12, tapas=(True,True)):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=radio, radius2=radio, depth=alto, calc_uvs=False)
    # UVs como o cilindro primitivo de Unity: lateral u arredor (costura detras, +Z de Unity), v de abaixo a arriba; tapas planas
    uvl = bm.loops.layers.uv.new('UVMap')
    for f in bm.faces:
        if len(f.verts) == 4:
            us = []
            for lp in f.loops:
                ux, uz = -lp.vert.co.x, -lp.vert.co.y  # Blender local -> Unity
                us.append(0.5 + math.atan2(ux, -uz) / (2 * math.pi))
            if max(us) - min(us) > 0.5: us = [u + 1 if u < 0.5 else u for u in us]
            for lp, u in zip(f.loops, us): lp[uvl].uv = (u, lp.vert.co.z / alto + 0.5)
        else:
            for lp in f.loops: lp[uvl].uv = (-lp.vert.co.x / (2 * radio) + 0.5, -lp.vert.co.y / (2 * radio) + 0.5)
    # quitar tapas ocultas (z<0 = abaixo, z>0 = arriba)
    rm=[f for f in bm.faces if len(f.verts)==segs and ((f.calc_center_median().z<0 and not tapas[0]) or (f.calc_center_median().z>0 and not tapas[1]))]
    bmesh.ops.delete(bm, geom=rm, context='FACES_ONLY')
    for f in bm.faces: f.smooth = len(f.verts)==4
    me = bpy.data.meshes.new(nome); bm.to_mesh(me); bm.free()
    me.use_auto_smooth=True; me.auto_smooth_angle=math.radians(40)
    me.materials.append(mat(m))
    ob = bpy.data.objects.new(nome, me); ob.location=U2B(Vector(centro)); colec.objects.link(ob)
    STATS['obj']+=1; STATS['tris']+=sum(len(p.vertices)-2 for p in me.polygons)
    return ob

def Parede(nome, colec, cara, xa, xb, z0, z1, yB, yT, c, ocos=()):
    caras=[None]*6; caras[cara]=c
    cortes=sorted([z0,z1]+[x for o in ocos for x in (o[0],o[1])]); n=0
    for i in range(len(cortes)-1):
        za,zb=cortes[i],cortes[i+1]
        if zb-za<0.001: continue
        zm=(za+zb)*0.5; oco=False
        for o in ocos:
            if o[0]<zm<o[1]:
                oco=True
                if o[2]>yB+0.001: Caixa(f"{nome}_{n}",colec,(xa,yB,za),(xb,o[2],zb),caras); n+=1
                if o[3]<yT-0.001: Caixa(f"{nome}_{n}",colec,(xa,o[3],za),(xb,yT,zb),caras); n+=1
        if not oco: Caixa(f"{nome}_{n}",colec,(xa,yB,za),(xb,yT,zb),caras); n+=1

def ChanEn(z): return NivelChan if z<ZEscalon else NivelChan-Baixada*min(1,max(0,math.ceil((z-ZEscalon)/TramoChanzo)/NChanzos))

G = col('Galeria')
# ===== Fachada (l.433)
f = col('Fachada', G); b=BordoOco; y0=NivelChan
fz = Cara(mat('Formigon'),2.5,5.0)
Caixa('Fachada_Viga', f, (-AnchoFachada,AltoOco,0),(AnchoFachada,AltoViga,GrosorFachada), Todas(fz,(2,)))
Caixa('Fachada_Muro_Esquerdo', f, (-AnchoFachada,y0,0),(-b-0.3,AltoOco,GrosorFachada), Todas(fz,(2,3)))
Caixa('Fachada_Muro_Dereito', f, (b+0.01,y0,0),(AnchoFachada,AltoOco,GrosorFachada), Todas(fz,(2,3)))
Caixa('Fachada_Piar_Esquerdo', f, (-b-0.3,y0,-0.04),(-b,AltoOco,GrosorFachada), Todas(fz,(2,3)))
cc_ = col('Columna_Central', f)
lat = Enc(mat('Columna_Lateral'))
Caixa('Columna_Central_Columna', cc_, (-MedioColumna,y0,0),(MedioColumna,AltoOco,FondoColumna), [lat,lat,None,None,fz,Enc(mat('Columna_Fronte'))])
bx0=-MedioColumna+0.06; bx1=bx0+0.3; gris=Cara(mat('Baixante_Gris'),1)
Caixa('Columna_Central_Baixante', cc_, (bx0,AltoChanzo+0.18,-0.16),(bx1,2.35,-0.005), [gris,gris,gris,gris,None,Enc(mat('Baixante'))])
Caixa('Columna_Central_Baixante_Saida', cc_, (bx0-0.01,AltoChanzo,-0.2),(bx1+0.01,AltoChanzo+0.2,-0.005), Todas(gris,(3,4)))
Cilindro('Columna_Central_Tubo_Crema', cc_, ((bx0+bx1)/2,(2.35+AltoViga)/2,-0.085), 0.085, AltoViga-2.35, 'Tubo_Crema', 8, (True,False))
Cilindro('Columna_Central_Cable', cc_, (bx1+0.04,AltoOco+1.1,-0.03), 0.012, 2.2, 'Cable', 4, (False,False))

# ===== Interior (l.501)
it = col('Interior', G); y2=NivelChan-Baixada; g=0.3
pe = col('Parede_Esquerda', it); z0=GrosorFachada; zG=z0+3.1
Caixa('Parede_Esquerda_Tramo_Grafitis', pe, (-b-g,y2,z0),(-b,AltoTeito,zG), [Enc(mat('Parede_Grafitis')),None,None,None,None,None])
lisa = Cara(mat('Parede_Lisa'),3.0,1.5)
Parede('Parede_Esquerda_Tramo_Liso', pe, 0, -b-g, -b, zG, Fondo, y2, AltoTeito, lisa)
pd = col('Parede_Dereita', it); az=Cara(mat('Azulexo_Liso'),2.5); xw=b-0.01
Caixa('Parede_Dereita_Tramo_Grafitis', pd, (xw,y2,-0.04),(b+g,AltoTeito,VentaZ0), [None,Enc(mat('Azulexo_Grafitis')),None,None,None,None])
Parede('Parede_Dereita_Azulexo_Venta', pd, 1, xw, b+g, VentaZ0, VentaZ1, y2, AltoTeito, az, [(VentaZ0,VentaZ1,VentaY0,VentaY1)])
# Venta (l.600)
ve = col('Venta', pd); fo_=0.14
Caixa('Venta_Persiana', ve, (xw+fo_,VentaY0,VentaZ0),(xw+fo_+0.05,VentaY1,VentaZ1), [None,Enc(mat('Persiana')),None,None,None,None])
Caixa('Venta_Mocheta_Fronte', ve, (xw,VentaY0,VentaZ0-0.05),(xw+fo_,VentaY1,VentaZ0), [None,None,None,None,az,None])
Caixa('Venta_Mocheta_Fondo', ve, (xw,VentaY0,VentaZ1),(xw+fo_,VentaY1,VentaZ1+0.05), [None,None,None,None,None,az])
Caixa('Venta_Mocheta_Riba', ve, (xw,VentaY1,VentaZ0),(xw+fo_,VentaY1+0.05,VentaZ1), [None,None,None,az,None,None])
Caixa('Venta_Alfeizar', ve, (xw-0.1,VentaY0-0.06,VentaZ0-0.06),(xw+fo_,VentaY0,VentaZ1+0.06), Todas(Cara(mat('Parede_Lisa'),1.2),(0,)))
portas=[(VentaZ1+1.0,0.95),(VentaZ1+2.3,0.95)]
ocosD=[(z,z+w,ChanEn(z)-0.01,ChanEn(z)+2.25) for z,w in portas]
zH0=ZEscalon
Parede('Parede_Dereita_Tramo_Azulexo', pd, 1, xw, b+g, VentaZ1, zH0, y2, AltoTeito, az)
Parede('Parede_Dereita_Tramo_Habitaculo', pd, 1, xw, b+g, zH0, ZParedeFondo+0.2, y2, AltoTeito, Cara(mat('Parede_Habitaculo'),3))
po = col('Portas', pd)
for i,o in enumerate(ocosD):
    Caixa(f'Portas_Porta_{i}', po, (xw-0.02,o[2]+0.01,o[0]),(xw,o[3],o[1]), [None,Cara(mat('Porta_Escura'),1),None,None,None,None])
vy0=y2+1.2; vy1=AltoTeito-0.5
Caixa('Portas_Venta_Dereita_Habitaculo', po, (xw-0.06,vy0,zH0+0.5),(xw,vy1,zH0+3.8), [None,Enc(mat('Venta_Textura')),None,None,None,None])
Caixa('Portas_Porta_Habitaculo', po, (xw-0.06,y2+0.01,ZParedeFondo-1.9),(xw,y2+2.2,ZParedeFondo-0.9), [None,Cara(mat('Porta_Escura'),1),None,None,None,None])
Caixa('Portas_Marco_Porta_Habitaculo', po, (xw-0.055,y2+2.2,ZParedeFondo-1.98),(xw,y2+2.26,ZParedeFondo-0.82), [None,Cara(mat('Marco_Branco'),1),None,None,None,None])
Caixa('Interior_Teito', it, (-b,AltoTeito,0),(b,AltoTeito+0.25,ZParedeFondo+0.2), [None,None,None,Cara(mat('Teito'),2.5),None,None])
Caixa('Interior_Viga_Fondo', it, (-b,AltoTeito-0.45,Fondo),(b,AltoTeito,Fondo+0.4), [None,None,None,lisa,None,lisa])
cr = col('Columnas_Centrais', it); ac=AltoTeito-y0
Cilindro('Columnas_Centrais_Columna_Redonda', cr, (0,y0+ac*0.5,D), 0.42, ac, 'Columna_Redonda', 12, (False,False))
ccd = Cara(mat('Columna_Cadrada'),1.5)
for i in (2,3):
    Caixa(f'Columnas_Centrais_Columna_Cadrada_{i}', cr, (-0.32,y0,i*D-0.32),(0.32,AltoTeito,i*D+0.32), [ccd,ccd,None,None,ccd,ccd])
mu = col('Murete_Central', it); zm0=ZEscalon; zm1=ZParedeFondo; am=0.85
Caixa('Murete_Central_Murete', mu, (-0.18,y2,zm0),(0.18,y2+am,zm1), Todas(lisa,(3,)))
i=4
while i*D < zm1:
    if i*D < zm0: Caixa(f'Murete_Central_Columna_{i}', mu, (-0.32,y0,i*D-0.32),(0.32,AltoTeito,i*D+0.32), [ccd,ccd,None,None,ccd,ccd])
    else: Caixa(f'Murete_Central_Columna_{i}', mu, (-0.17,y2+am,i*D-0.17),(0.17,AltoTeito,i*D+0.17), [ccd,ccd,None,None,ccd,ccd])
    i+=1
fh = col('Fondo_Habitaculo', it); zb=ZParedeFondo; xb0=0.5; ez=ZParedeFondo+4.6
Caixa('Fondo_Habitaculo_Parede_Fondo_Habitaculo', fh, (xb0,y2-0.2,zb),(b+g,AltoTeito+0.25,zb+0.2), [None,None,None,None,None,Cara(mat('Parede_Habitaculo'),3)])
Caixa('Fondo_Habitaculo_Venta_Fondo', fh, (xb0+0.3,y2+1.2,zb-0.02),(b-0.15,AltoTeito-0.5,zb), [None,None,None,None,None,Enc(mat('Venta_Textura'))])
Caixa('Fondo_Habitaculo_Chan_Fora', fh, (-14,y0-0.2,Fondo),(0,y0,ez), [None,None,Cara(mat('Chan_Fora'),2.5),None,None,None])
Caixa('Fondo_Habitaculo_Luz_Rua', fh, (-14,y0-0.2,ez),(xb0+3,y0+10,ez+0.2), [None,None,None,None,None,Cara(mat('Luz_Rua'),1)])

# ===== Suelo (l.621)
s_ = col('Suelo', G); bal=Cara(mat('Baldosa'),1.6); chf=Cara(mat('Chanzo_Fronte'),1.8,0.3)
Caixa('Suelo_Chan_Baldosa', s_, (-b,NivelChan-0.4,0),(b,NivelChan,ZEscalon), [None,None,bal,None,chf,None])
Caixa('Suelo_Chan_Baldosa_Esq', s_, (-b,NivelChan-0.4,ZEscalon),(0,NivelChan,Fondo), [None,None,bal,None,None,None])
zFin=ZParedeFondo+0.2
for i in range(NChanzos):
    topo=NivelChan-Baixada*(i+1)/NChanzos; z0_=ZEscalon+i*TramoChanzo; z1_=zFin if i==NChanzos-1 else ZEscalon+(i+1)*TramoChanzo
    Caixa(f'Suelo_Chan_Baldosa_Baixo_{i}', s_, (0,NivelChan-Baixada-0.2,z0_),(b,topo,z1_), [None,None,bal,None,(None if i==NChanzos-1 else chf),None])
ca=Cara(mat('Chanzo_Arriba'),1.8)
Caixa('Suelo_Chanzo', s_, (-AnchoFachada,NivelChan-0.45,-0.7),(AnchoFachada,NivelChan+AltoChanzo,0), [ca,ca,Cara(mat('Chanzo_Arriba'),1.8,0.7),None,chf,chf])
ang=math.radians(0.6); piv=Vector((0,NivelChan,-0.7))
def rotAsf(v):  # RotateAround(piv, Vector3.forward, 0.6) de Unity
    d=v-piv; return piv+Vector((d.x*math.cos(ang)-d.y*math.sin(ang), d.x*math.sin(ang)+d.y*math.cos(ang), d.z))
Caixa('Suelo_Asfalto', s_, (-AnchoFachada-2,NivelChan-0.3,-10),(AnchoFachada+2,NivelChan,-0.7), [None,None,Cara(mat('Asfalto'),2.2),None,None,None], rot=rotAsf)

# ===== referencia (non se exporta): camaras
rf = col('Referencia')
def camara(nome, posU, rotB, lens_fov_v=None, ortho=None):
    cd = bpy.data.cameras.new(nome); ob=bpy.data.objects.new(nome, cd); rf.objects.link(ob)
    ob.location = U2B(Vector(posU)); ob.rotation_euler = [math.radians(a) for a in rotB]
    cd.clip_start=0.05; cd.clip_end=120
    if lens_fov_v: cd.sensor_fit='VERTICAL'; cd.angle_y=math.radians(lens_fov_v)
    if ortho: cd.type='ORTHO'; cd.ortho_scale=ortho
    return ob
camX = camara('Camara_Xogo', (-2.4*0.6,1.9,-6.0), (90-7,0,180), 45)
camA = camara('Camara_Aerea', (0,60,13), (0,0,-90), None, 50)
camP = camara('Camara_Perspectiva', (9,16,-9), (0,0,0), 50)
camP.rotation_euler = (U2B(Vector((0,-1,14)))-camP.location).to_track_quat('-Z','Y').to_euler()
sc.camera = camX

# ===== render / viewport
sc.render.engine='BLENDER_WORKBENCH'
sh=sc.display.shading; sh.light='STUDIO'; sh.color_type='TEXTURE'; sh.show_cavity=False
sc.render.resolution_x=1280; sc.render.resolution_y=720; sc.render.image_settings.file_format='PNG'
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        for sp in area.spaces:
            if sp.type=='VIEW_3D': sp.shading.type='SOLID'; sp.shading.color_type='TEXTURE'; sp.clip_end=200
print(json.dumps({'obj':STATS['obj'],'tris':STATS['tris'],'mats':sorted(mats.keys())}))
