import cv2,numpy as np,sys
D,n,out,cols=sys.argv[1:5]; cols=[int(x) for x in cols.split(',')]; dirs=[int(x) for x in sys.argv[5].split(',')]; rows=[]
for d in dirs:
    r=[]
    for i in cols:
        a=cv2.imread(f'{D}/{n}_{d}_{i}.png',-1).astype('f4')/255; al=a[...,3:]; p=np.dstack([a[...,:3]*al,al]); p=cv2.resize(p,(256,256),interpolation=cv2.INTER_AREA)
        # nitidez suave: el detalle debe leerse a tamaño de móvil
        b=cv2.GaussianBlur(p,(0,0),1.1); q=p.copy(); q[...,:3]=np.clip(p[...,:3]+.55*(p[...,:3]-b[...,:3]),0,p[...,3:]); al=q[...,3:]; c=q[...,:3]/np.maximum(al,1e-3); w=al[...,0].copy(); acc=q[...,:3].copy()
        for k in(3,9): bb=cv2.blur(acc,(k,k)); bw=cv2.blur(w,(k,k))[...,None]; c=np.where(al>.03,c,np.where(bw>1e-3,bb/np.maximum(bw,1e-3),c))
        if n!='hero': g,rd=c[...,1]**.95*1.1,c[...,2]**.85; c=np.dstack([np.zeros_like(g),g,rd])
        r.append(np.dstack([np.clip(c,0,1),al]))
    rows.append(np.hstack(r))
cv2.imwrite(out,(np.vstack(rows)*255+.5).astype('uint8'))
