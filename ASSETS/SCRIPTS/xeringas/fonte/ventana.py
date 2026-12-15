# Textura da ventá do habitáculo do fondo (foto de Maps): marco branco, 3x3 celas grandes e cada cela con
# 3 vidros en ancho e 2 en alto; vidros escuros con un reflexo suave. Saída: tex/out/xer_ventana.png
import numpy as np
from PIL import Image, ImageFilter
W, H = 1120, 600
rng = np.random.default_rng(7)
img = np.zeros((H, W, 3), float)
y = np.linspace(0, 1, H)[:, None]
vidro = np.array([0.045, 0.05, 0.06]) + np.array([0.10, 0.11, 0.12]) * (1 - y) ** 3
img[:] = vidro[:, None, :] if vidro.ndim == 2 else vidro
img = np.broadcast_to(vidro[:, None, :], (H, W, 3)).copy()
# marcos (brancos algo sucios)
marco = np.array([0.80, 0.80, 0.77])
def barra_v(x, g):
    img[:, max(0, int(x - g / 2)):int(x + g / 2), :] = marco
def barra_h(yy, g):
    img[max(0, int(yy - g / 2)):int(yy + g / 2), :, :] = marco
g_ext, g_gr, g_fi = 26, 16, 7
for i in range(4):
    barra_v(i * (W - 1) / 3, g_ext if i in (0, 3) else g_gr)
    barra_h(i * (H - 1) / 3, g_ext if i in (0, 3) else g_gr)
cw, ch = W / 3, H / 3
for i in range(3):
    for k in (1, 2):
        barra_v(i * cw + k * cw / 3, g_fi)
    barra_h(i * ch + ch / 2, g_fi)
# sucidade e gran
img *= (0.9 + 0.1 * rng.random((H, W, 1)))
sombra = (np.linspace(1, 0.85, H)[:, None, None])
img *= sombra
out = Image.fromarray((np.clip(img, 0, 1) * 255).astype('uint8')).filter(ImageFilter.GaussianBlur(0.6))
out.save('/workspace/jeringas/tex/out/xer_ventana.png')
print(out.size)
