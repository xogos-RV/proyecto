# Aclara e "desilumina" as texturas recortadas das maquetas (v2: cores de día como A10)
# Orixes en tex/out_v1 (v1 escura), saída en tex/out
import numpy as np
from PIL import Image
import cv2
def gaussian_filter(y,sigma,mode=None): return cv2.GaussianBlur(y,(0,0),sigma,borderType=cv2.BORDER_REFLECT)
SRC='/workspace/jeringas/tex/out_v1/'; DST='/workspace/jeringas/tex/out/'
def load(n): return np.asarray(Image.open(SRC+n).convert('RGB')).astype(np.float32)/255.
def lin(a): return np.where(a<=0.04045,a/12.92,((a+0.055)/1.055)**2.4)
def srgb(a): a=np.clip(a,0,1); return np.where(a<=0.0031308,a*12.92,1.055*a**(1/2.4)-0.055)
def plano(a, sigma, forza=1.0):
    # quita o gradiente de luz cocido: divide pola media local (luminancia)
    L=lin(a); y=L.mean(2)
    b=gaussian_filter(y,sigma,mode='reflect')+1e-4
    f=(b.mean()/b)**forza
    return L*f[...,None]
def ton(L, obx, contraste=1.0):
    # leva a cor media (sRGB) ao obxectivo mantendo o detalle
    obx=lin(np.array(obx,np.float32)); m=L.reshape(-1,3).mean(0)+1e-5
    y=L.mean(2,keepdims=True); ym=y.mean()
    det=(y/ym)**contraste            # detalle relativo
    return det*obx
def escala(L, lum):
    # conserva a cor orixinal (persiana): só escala o brillo medio
    return L*(lin(np.float32(lum))/(L.mean()+1e-5))
def save(a,n): Image.fromarray((srgb(a)*255+0.5).astype(np.uint8)).save(DST+n); print(n)
def proc(n, obx, sigma=40, forza=1.0, contraste=1.0, crop=None, out=None):
    a=load(n)
    if crop: a=a[crop[1]:crop[3],crop[0]:crop[2]]
    L=plano(a,sigma,forza)
    save(escala(L,obx) if isinstance(obx,float) else ton(L,obx,contraste), out or n)
proc('xer_formigon.png',(0.48,0.47,0.45),60,1.0,0.8)
proc('xer_columna_lateral.png',(0.48,0.47,0.45),80,1.0,0.9)
proc('xer_columna_fronte.png',(0.76,0.75,0.73),120,0.6,1.0)
proc('xer_chanzo_arriba.png',(0.34,0.32,0.30),40,1.0,0.8)
proc('xer_chanzo_fronte.png',(0.29,0.27,0.25),40,1.0,0.8)
proc('xer_asfalto.png',(0.24,0.23,0.22),60,1.0,0.9)
proc('xer_parede_grafitis.png',(0.36,0.33,0.29),60,1.0,1.0)
proc('xer_parede_lisa.png',(0.32,0.30,0.27),60,1.0,0.9)
proc('xer_azulexo_liso.png',(0.52,0.33,0.20),60,1.0,1.0)
proc('xer_baldosa.png',(0.34,0.31,0.27),60,1.0,1.0)
proc('xer_teito.png',(0.22,0.15,0.09),40,1.0,0.8)
proc('xer_columna_redonda.png',(0.38,0.35,0.31),80,1.0,1.0)
proc('xer_fondo.png',(0.16,0.15,0.135),200,0.3,1.0)
# parede dereita: persiana e tramo de azulexos con grafitis por separado
proc('xer_parede_azulexos.png',0.33,60,0.7,1.0,crop=(240,120,652,505),out='xer_persiana.png')
proc('xer_parede_azulexos.png',(0.52,0.33,0.20),60,1.0,1.0,crop=(684,40,1024,544),out='xer_azulexo_grafitis.png')

# vexetación/claridade vista polos ocos ao exterior (procedural, borrosa)
def vexetacion():
    rng=np.random.default_rng(7); W=H=512
    ceo=np.ones((H,W,3),np.float32)*np.array([0.82,0.85,0.86],np.float32)
    m=np.zeros((H,W),np.float32)
    for _ in range(260):
        x,y=rng.integers(0,W),rng.integers(int(H*0.15),H); r=rng.integers(10,60)
        cv2.circle(m,(int(x),int(y)),int(r),float(rng.uniform(0.6,1.0)),-1)
    m=np.clip(cv2.GaussianBlur(m,(0,0),9),0,1)
    ruido=cv2.GaussianBlur(rng.random((H,W)).astype(np.float32),(0,0),2)
    verde=np.stack([0.30+0.15*ruido,0.42+0.2*ruido,0.22+0.1*ruido],2)
    a=ceo*(1-m[...,None])+verde*m[...,None]
    a=cv2.GaussianBlur(a,(0,0),3)
    Image.fromarray((np.clip(a,0,1)*255).astype(np.uint8)).save(DST+'xer_vexetacion.png'); print('xer_vexetacion.png')
vexetacion()
