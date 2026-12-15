# Mostra cores medias por zona (coords en 1024x576, escaladas) de A10 e dunha captura
import sys; from PIL import Image; import numpy as np
R={'fachada':(10,120,60,400),'viga':(450,20,900,70),'col_fronte':(345,150,400,400),'pared_izq':(75,120,200,380),'azulexo':(860,120,930,400),'persiana':(775,180,830,340),'suelo':(450,330,700,410),'teito':(450,90,700,130),'fondo':(540,200,600,260),'col_redonda':(490,180,535,320),'chanzo_top':(450,420,900,445),'chanzo_fronte':(450,450,900,490),'asfalto':(100,500,900,570)}
ims=[np.asarray(Image.open(f).convert('RGB').resize((1024,576))).astype(float)/255 for f in sys.argv[1:]]
for k,(x0,y0,x1,y1) in R.items():
    print(f'{k:14s}', '  '.join(str(a[y0:y1,x0:x1].reshape(-1,3).mean(0).round(2)) for a in ims))
