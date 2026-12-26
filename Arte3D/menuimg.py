import cv2,numpy as np
B='Arte3D/salida/'; O='Assets/EchoRunner/Art/Sprites/Menu/'
def ss(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
r=cv2.imread(B+'r4_sala.png').astype('f4')/255; n=r.shape[0]; y,x=np.mgrid[0:n,0:n]/(n-1.); y=1-y
e=ss(0,.10,y)*ss(0,.07,1-y)*ss(0,.08,x)*ss(0,.08,1-x); r=r*(.50+.62*r); r=np.dstack([r*np.array([1.04,1.,.96]),e]); cv2.imwrite(O+'Menu_Sala.png',(np.clip(r,0,1)*255+.5).astype('uint8'))
for n_,o,fog in(('criatura','Menu_Criatura',.16),('explorador','Menu_Explorador',0)):
    a=cv2.imread(B+'r3_'+n_+'.png',-1).astype('f4'); a/=65535 if a.max()>300 else 255; al=a[...,3:]; c=a[...,:3]
    if fog: l=ss(.75,.95,c.min(2))[...,None]; q=c*(.80+.42*c); c=(q*(1-fog*.6)+np.array([.24,.15,.03])*fog*.6)*(1-l)+c*l; c=np.clip(c*1.12,0,1)
    acc=c*al; w=al[...,0].copy(); 
    for k in(5,15): c=np.where(al>.03,c,cv2.blur(acc,(k,k))/np.maximum(cv2.blur(w,(k,k)),1e-3)[...,None])
    h=a.shape[0]//4*4; w_=a.shape[1]//4*4; q=(np.clip(np.dstack([c,al]),0,1)*255+.5).astype('uint8'); 
    if (h,w_)!=a.shape[:2]: q=cv2.resize(q,(w_,h),interpolation=cv2.INTER_AREA)
    cv2.imwrite(O+o+'.png',q); print(o,q.shape)
