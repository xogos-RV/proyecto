# Extrae texturas das maquetas (A10/A18/A15) con warp de 4 puntos
import numpy as np
from PIL import Image, ImageFilter, ImageEnhance, ImageOps
import os
SRC='/workspace/jeringas/'
OUT='/workspace/jeringas/tex/out/'
A10=Image.open('/workspace/jeringas/tex/A10_limpa.png').convert('RGB')

def homog(dst, src):
    # coeficientes PIL: mapa saida->entrada
    A=[];B=[]
    for (x,y),(u,v) in zip(dst,src):
        A.append([x,y,1,0,0,0,-u*x,-u*y]); B.append(u)
        A.append([0,0,0,x,y,1,-v*x,-v*y]); B.append(v)
    return np.linalg.solve(np.array(A,float),np.array(B,float)).tolist()

def warp(im, quad, size):
    # quad: TL,TR,BR,BL na imaxe orixe
    W,H=size
    dst=[(0,0),(W,0),(W,H),(0,H)]
    return im.transform(size, Image.PERSPECTIVE, homog(dst,quad), Image.BICUBIC)

def igualar_h(im, forza=1.0):
    # compensa o escurecemento coa profundidade (gradiente por columnas)
    a=np.asarray(im).astype(np.float32)
    lum=a.mean(axis=(0,2))
    from numpy import convolve
    k=max(3,len(lum)//6)
    lp=np.convolve(np.pad(lum,(k,k),mode='edge'),np.ones(k)/k,mode='same')[k:-k]
    obx=np.median(lum)
    g=(obx/np.maximum(lp,1))**forza
    a=a*g[None,:,None]
    return Image.fromarray(np.clip(a,0,255).astype(np.uint8))

def igualar_v(im, forza=1.0):
    return igualar_h(im.transpose(Image.TRANSPOSE),forza).transpose(Image.TRANSPOSE)

def seamless(im, borde=0.25):
    # mestura cos bordes opostos para que repita sen costura
    a=np.asarray(im).astype(np.float32); H,W,_=a.shape
    b=np.roll(a,(H//2,W//2),axis=(0,1))
    yy,xx=np.mgrid[0:H,0:W]
    dx=np.minimum(xx,W-1-xx)/(W*borde); dy=np.minimum(yy,H-1-yy)/(H*borde)
    m=np.clip(np.minimum(dx,dy),0,1)[...,None]
    return Image.fromarray(np.clip(a*m+b*(1-m),0,255).astype(np.uint8))

def seamless_h(im, borde=0.2):
    a=np.asarray(im).astype(np.float32); H,W,_=a.shape
    b=np.roll(a,W//2,axis=1)
    xx=np.arange(W); m=np.clip(np.minimum(xx,W-1-xx)/(W*borde),0,1)[None,:,None]
    return Image.fromarray(np.clip(a*m+b*(1-m),0,255).astype(np.uint8))

def brillo(im,f): return ImageEnhance.Brightness(im).enhance(f)
def save(im,n): im.save(OUT+n); print(n, im.size)

VP=(659,249)
# 1. Parede esquerda con grafitis
pe=warp(A10,[(85,110),(295,161),(295,437),(85,545)],(640,640))
pe=igualar_h(pe,0.8); save(brillo(pe,1.25),'xer_parede_grafitis.png')
# 2. Fronte da columna cadrada (o bajante tápase con xeometría: rechéase coa franxa limpa)
col=A10.crop((373,105,500,545))
a=np.asarray(col).copy()
face=np.asarray(A10.crop((436,105,499,545))).astype(np.float32)
fila=np.median(face,axis=1)  # cor por fila
rng=np.random.default_rng(3)
w=432-389+6
rep=np.repeat(fila[:,None,:],w,axis=1)+rng.normal(0,4,(440,w,1))
a[:,389-373-3:389-373-3+w]=np.clip(rep,0,255).astype(np.uint8)
a[:,0:3]=a[:,3:6]
col=Image.fromarray(a).resize((256,888),Image.BICUBIC)
# mais contraste para que os grafitis negros se vexan coa luz da rua
col=ImageEnhance.Contrast(ImageOps.autocontrast(col,cutoff=1)).enhance(1.35)
save(col,'xer_columna_fronte.png')
# lateral da columna
save(A10.crop((501,105,515,545)).resize((64,888),Image.BICUBIC),'xer_columna_lateral.png')
# 3. Baixante gris con pintada
save(A10.crop((390,175,431,540)).resize((128,1140),Image.BICUBIC),'xer_baixante.png')
# 4. Parede dereita de azulexos con persiana verde
pd=warp(A10,[(925,175),(1173,105),(1173,545),(925,402)],(1024,544))
pd=igualar_h(pd,0.7); save(brillo(pd,1.2),'xer_parede_azulexos.png')
# 5. Baldosa do chan
ref=np.asarray(A10.crop((700,450,1000,512))).reshape(-1,3).astype(np.float32)
base=np.median(ref,axis=0)*2.2
rng=np.random.default_rng(7)
T=512; n=8; t=T//n
a=np.zeros((T,T,3),np.float32)
for i in range(n):
    for j in range(n):
        a[i*t:(i+1)*t,j*t:(j+1)*t]=base*(0.85+0.3*rng.random())
a+=rng.normal(0,6,(T,T,1))
grosor=3
for k in range(n):
    a[k*t:k*t+grosor,:]*=0.45; a[:,k*t:k*t+grosor]*=0.45
ch=Image.fromarray(np.clip(a,0,255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.8))
# mestura coa textura real (sucidade)
real=warp(A10,[(674,440),(904,440),(1000,515),(680,515)],(512,512))
real=seamless(igualar_v(igualar_h(real,1.0),1.0))
r=np.asarray(real).astype(np.float32); r=r/np.maximum(r.mean(),1)
ch=Image.fromarray(np.clip(np.asarray(ch).astype(np.float32)*(0.6+0.4*r),0,255).astype(np.uint8))
save(ch,'xer_baldosa.png')
# 6. Chanzo (fronte e parte de arriba)
save(seamless_h(A10.crop((100,566,360,598)).resize((520,64),Image.BICUBIC)),'xer_chanzo_fronte.png')
save(seamless_h(igualar_v(A10.crop((100,522,360,562)).resize((520,80),Image.BICUBIC),0.8)),'xer_chanzo_arriba.png')
# 7. Formigón da fachada (piar dereito, limpo) para viga e fachada
fz=A10.crop((1185,130,1275,590)).resize((256,1308),Image.BICUBIC).crop((0,0,256,1024))
save(seamless(igualar_v(fz,1.0)).resize((512,1024)),'xer_formigon.png')
# 8. Teito (marrón) desde a zona limpa
te=warp(A10,[(615,150),(735,150),(745,110),(605,110)],(256,256))
save(seamless(igualar_h(te,1.0).filter(ImageFilter.GaussianBlur(1))),'xer_teito.png')
# 9. Columna redonda do fondo (envolve: espello en horizontal)
cr=A10.crop((606,206,675,412)); cr=igualar_h(cr,0.6)
save(seamless_h(brillo(cr.resize((512,768),Image.BICUBIC),1.5),0.1),'xer_columna_redonda.png')
# 10. Fondo do corredor
save(brillo(A10.crop((660,240,780,335)).resize((512,405),Image.BICUBIC),1.1),'xer_fondo.png')
# 11. Asfalto
save(seamless(A10.crop((700,628,1270,716)).resize((1024,158),Image.BICUBIC).crop((0,0,1024,158)).resize((512,512))),'xer_asfalto.png')
# 12. Azulexo e parede lisa repetibles (para os tramos fondos)
def azulexos_proc(base, n=6, grosor=3, sem=11, refimg=None):
    rng=np.random.default_rng(sem); T=512; t=T//n
    a=np.zeros((T,T,3),np.float32)
    for i in range(n):
        for j in range(n):
            a[i*t:(i+1)*t,j*t:(j+1)*t]=base*(0.88+0.24*rng.random())
    a+=rng.normal(0,5,(T,T,1))
    for k in range(n):
        a[k*t:k*t+grosor,:]*=0.55; a[:,k*t:k*t+grosor]*=0.55
    im=Image.fromarray(np.clip(a,0,255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.7))
    if refimg is not None:
        r=np.asarray(refimg.resize((T,T))).astype(np.float32); r=r/np.maximum(r.mean(),1)
        im=Image.fromarray(np.clip(np.asarray(im).astype(np.float32)*(0.7+0.3*r),0,255).astype(np.uint8))
    return im
pdi=Image.open(OUT+'xer_parede_azulexos.png')
base=np.median(np.asarray(pdi.crop((700,300,1000,520))).reshape(-1,3).astype(np.float32),axis=0)
save(azulexos_proc(base*1.05,n=6,refimg=seamless(pdi.crop((700,40,1000,340)))),'xer_azulexo_liso.png')
pei=Image.open(OUT+'xer_parede_grafitis.png')
liso=seamless(pei.crop((20,420,260,620)).filter(ImageFilter.GaussianBlur(2)).resize((512,512),Image.BICUBIC))
rng=np.random.default_rng(5); a=np.asarray(liso).astype(np.float32)+rng.normal(0,5,(512,512,1))
save(Image.fromarray(np.clip(a,0,255).astype(np.uint8)),'xer_parede_lisa.png')
