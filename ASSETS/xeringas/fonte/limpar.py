import cv2, numpy as np
im=cv2.imread('/workspace/jeringas/A10.jpg')
g=cv2.cvtColor(im,cv2.COLOR_BGR2GRAY).astype(np.float32)
med=cv2.medianBlur(g.astype(np.uint8),31).astype(np.float32)
b,gg,r=[im[...,i].astype(np.float32) for i in range(3)]
diff=g-med
mask=np.zeros(g.shape,np.uint8)
rects=[(255,0,308,412),(543,0,592,368),(726,0,775,325),(922,0,975,372)]
for x0,y0,x1,y1 in rects:
    sub=(diff[y0:y1,x0:x1]>12)|((b-r)[y0:y1,x0:x1]>25)
    mask[y0:y1,x0:x1]=sub.astype(np.uint8)*255
mask=cv2.dilate(mask,np.ones((5,5),np.uint8),iterations=2)
out=cv2.inpaint(im,mask,7,cv2.INPAINT_TELEA)
cv2.imwrite('A10_limpa.png',out); cv2.imwrite('A10_mask.png',mask)
