# Texturas reais recortadas da foto de Google Maps do interior (rectificadas e repetibles)
import numpy as np, cv2
from PIL import Image
SRC='/workspace/jeringas/foto_maps_interior.png'; OUT='/workspace/jeringas/tex/maps/'
im=cv2.cvtColor(cv2.imread(SRC),cv2.COLOR_BGR2RGB).astype(np.float32)/255.
def lin(a): return np.where(a<=0.04045,a/12.92,((a+0.055)/1.055)**2.4)
def srgb(a): a=np.clip(a,0,1); return np.where(a<=0.0031308,a*12.92,1.055*a**(1/2.4)-0.055)
def warp(q,w,h):
    M=cv2.getPerspectiveTransform(np.float32(q),np.float32([[0,0],[w,0],[w,h],[0,h]]))
    return cv2.warpPerspective(im,M,(w,h),flags=cv2.INTER_CUBIC,borderMode=cv2.BORDER_REFLECT)
def plano(a,sigma):
    L=lin(a); y=L.mean(2); b=cv2.GaussianBlur(y,(0,0),sigma)+1e-4
    return L*(b.mean()/b)[...,None]
def nivel(L,lum):  # conserva a cor, escala o brillo medio (sRGB) a lum
    return L*(lin(np.float32(lum))/(L.mean()+1e-6))
def grisear(L,k):  # achega a cor ao gris (k=0 nada, 1 gris)
    y=L.mean(2,keepdims=True); return L*(1-k)+y*k
def repetible(a,bx,by):
    # funde bordos opostos (bx,by px) para que repita sen costura
    h,w,_=a.shape; o=a.copy()
    if bx:
        r=np.linspace(0,1,bx)[None,:,None]
        o[:, :bx]=a[:, :bx]*r+a[:, w-bx:]*(1-r); o=o[:, :w-bx]
    if by:
        h,w,_=o.shape; r=np.linspace(0,1,by)[:,None,None]
        o2=o.copy(); o2[:by]=o[:by]*r+o[h-by:]*(1-r); o=o2[:h-by]
    return o
def save(L,n,size=None):
    a=(srgb(L)*255+0.5).astype(np.uint8); img=Image.fromarray(a)
    if size: img=img.resize(size,Image.LANCZOS)
    img.save(OUT+n); print(n,img.size,np.round(np.asarray(img).reshape(-1,3).mean(0)/255,2))

# persiana verde grafiteada (parede dereita, moi escorzada): bordos de arriba/abaixo cara ao punto de fuga
vp=(1060,320)
def fuga(x,px,py): return vp[1]+(py-vp[1])*(x-vp[0])/(px-vp[0])
q=[(1480,fuga(1480,1628,200)),(1628,200),(1628,903),(1480,fuga(1480,1628,903))]
p=warp(q,330,620)
save(nivel(plano(p,90),0.30),'xer_persiana.png',(420,560))

# azulexo marrón grisáceo con grafitis (parede dereita preto da cámara)
vp=(1060,320)
def liñaParede(x,t):  # t=0 liña do teito, t=1 liña do chan, polo punto de fuga
    yt=vp[1]+(0-vp[1])*(x-vp[0])/(1905-vp[0])*1.0
    yb=vp[1]+1.47*(x-vp[0])
    return yt+(yb-yt)*t
q=[(1655,liñaParede(1655,0.06)),(1903,liñaParede(1903,0.06)),(1903,liñaParede(1903,0.55)),(1655,liñaParede(1655,0.55))]
az=warp(q,512,640)
azL=grisear(plano(az,70),0.35)
save(nivel(azL,0.36),'xer_azulexo_grafitis.png',(400,560))
# azulexo liso: o mesmo azulexo sen os trazos de grafiti (inpaint dos escuros) e repetible
a8=(srgb(azL)*255).astype(np.uint8)
gr=cv2.cvtColor(a8,cv2.COLOR_RGB2GRAY); bl=cv2.GaussianBlur(gr,(0,0),15)
masc=((gr.astype(int)<bl.astype(int)-18)|(np.abs(a8[...,2].astype(int)-a8[...,0].astype(int))>25)).astype(np.uint8)*255
masc=cv2.dilate(masc,np.ones((7,7),np.uint8))
li=cv2.inpaint(cv2.cvtColor(a8,cv2.COLOR_RGB2BGR),masc,9,cv2.INPAINT_TELEA)
li=lin(cv2.cvtColor(li,cv2.COLOR_BGR2RGB).astype(np.float32)/255.)
save(nivel(repetible(li,40,40),0.34),'xer_azulexo_liso.png',(512,512))

# baldosa do chan (trapecio cara ao punto de fuga, lonxe das marcas de Google), repetible
yb,yt=868,762; xb0,xb1=1010,1300
k=(yt-vp[1])/(yb-vp[1]); xt0=vp[0]+(xb0-vp[0])*k; xt1=vp[0]+(xb1-vp[0])*k
ba=warp([(xt0,yt),(xt1,yt),(xb1,yb),(xb0,yb)],512,350)
baL=repetible(grisear(plano(ba,60),0.25),32,24)
save(nivel(baL,0.22),'xer_baldosa.png',(512,360))

# columna redonda con grafitis: desenrolar o cilindro visible e espellar para dar a volta enteira
cx,r=598,121; y0,y1=70,770
ang=np.linspace(-np.pi*0.36,np.pi*0.36,300)
xs=cx+r*np.sin(ang)
mapx=np.tile(xs[None,:],(y1-y0,1)).astype(np.float32); mapy=np.tile(np.arange(y0,y1,dtype=np.float32)[:,None],(1,len(ang)))
col=cv2.remap(im,mapx,mapy,cv2.INTER_CUBIC)
colL=plano(col,80)
colL=repetible(np.concatenate([colL,colL],1),40,0)  # volta enteira, costura fundida
save(nivel(colL,0.50),'xer_columna_redonda.png',(512,768))

# parede esquerda escura (anaco sen o reflexo da lente)
q=[(30,liñaParede(30,0.0)*0+80),(400,95),(400,270),(30,250)]
pe=warp(q,512,256)
peL=repetible(grisear(plano(pe,60),0.6),32,16)
save(nivel(peL,0.22),'xer_parede_lisa.png',(512,256))

# --- axustes finais ---
# persiana: fóra a cuña de parede de arriba e o bordo esquerdo
pz=np.asarray(Image.open(OUT+'xer_persiana.png')).astype(np.float32)/255.
h,w,_=pz.shape; Image.fromarray((pz[int(h*0.07):, int(w*0.05):]*255).astype(np.uint8)).resize((420,560),Image.LANCZOS).save(OUT+'xer_persiana.png')
# baldosa: a foto non resolve as xuntas; cor e textura da foto + retícula de baldosas pequenas (8x8 por repetición)
bz=lin(np.asarray(Image.open(OUT+'xer_baldosa.png').resize((512,512))).astype(np.float32)/255.)
rng=np.random.default_rng(3); n=8; t=512//n
var=np.kron(rng.uniform(0.82,1.12,(n,n)),np.ones((t,t)))[...,None]
xu=np.zeros((512,512),np.float32); 
for i in range(n):
    xu[i*t:i*t+3,:]=1; xu[:,i*t:i*t+3]=1
xu=cv2.GaussianBlur(xu,(0,0),0.8)[...,None]
bz=bz*var*(1-0.55*xu)
save(nivel(bz,0.15),'xer_baldosa.png')
