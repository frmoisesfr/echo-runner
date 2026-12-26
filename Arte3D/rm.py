"""Trazador de rayos SDF mínimo: volúmenes facetados con acabado pictórico."""
import numpy as np, cv2
f=np.float32
def ss(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def rx(p,a,o=(0,0,0)):
    c,s=np.cos(a),np.sin(a); y=p[1]-o[1]; z=p[2]-o[2]; return (p[0],c*y+s*z+o[1],-s*y+c*z+o[2])
def ry(p,a,o=(0,0,0)):
    c,s=np.cos(a),np.sin(a); x=p[0]-o[0]; z=p[2]-o[2]; return (c*x-s*z+o[0],p[1],s*x+c*z+o[2])
def rz(p,a,o=(0,0,0)):
    c,s=np.cos(a),np.sin(a); x=p[0]-o[0]; y=p[1]-o[1]; return (c*x+s*y+o[0],-s*x+c*y+o[1],p[2])
def box(p,c,h,ch=.04):
    """caja con aristas achaflanadas (aspecto de pocos polígonos)"""
    x,y,z=np.abs(p[0]-c[0])-h[0],np.abs(p[1]-c[1])-h[1],np.abs(p[2]-c[2])-h[2]
    b=np.maximum(np.maximum(x,y),z); r=.7071
    e=np.maximum(np.maximum((x+y+ch)*r,(y+z+ch)*r),(x+z+ch)*r)
    return np.maximum(b,e)
def taper(p,c,h,k,ch=.04):
    """caja que se estrecha con la altura: k = escala arriba"""
    t=np.clip((p[1]-c[1])/h[1]*.5+.5,0,1); s=1+(k-1)*t; return box(((p[0]-c[0])/s,p[1]-c[1],(p[2]-c[2])/s),(0,0,0),h,ch)*min(1,k)*.8
def sph(p,c,r): return np.sqrt((p[0]-c[0])**2+(p[1]-c[1])**2+(p[2]-c[2])**2)-r
def ell(p,c,r):
    q=((p[0]-c[0])/r[0],(p[1]-c[1])/r[1],(p[2]-c[2])/r[2]); return (np.sqrt(q[0]**2+q[1]**2+q[2]**2)-1)*min(r)*.8
def cap(p,a,b,r0,r1=None):
    r1=r0 if r1 is None else r1; d=[b[i]-a[i] for i in range(3)]; q=[p[i]-a[i] for i in range(3)]
    t=np.clip(sum(q[i]*d[i] for i in range(3))/sum(v*v for v in d),0,1)
    return np.sqrt(sum((q[i]-d[i]*t)**2 for i in range(3)))-(r0+(r1-r0)*t)
def limb(p,a,b,r0,r1,facet=1):
    """extremidad facetada de sección octogonal"""
    d=np.array([b[i]-a[i] for i in range(3)],f); L=np.linalg.norm(d); d/=L; u=np.cross(d,[0,0,1] if abs(d[2])<.9 else [1,0,0]); u/=np.linalg.norm(u); v=np.cross(d,u)
    q=[p[i]-a[i] for i in range(3)]; h=sum(q[i]*float(d[i]) for i in range(3)); x=np.abs(sum(q[i]*float(u[i]) for i in range(3))); y=np.abs(sum(q[i]*float(v[i]) for i in range(3)))
    t=np.clip(h/L,0,1); r=r0+(r1-r0)*t; s=np.maximum(np.maximum(x,y),(x+y)*.7071)-r; e=np.maximum(-h-r0*.4,h-L-r1*.4); return np.maximum(s,e)*.85
def cyl(p,c,r,h,ch=.03):
    x=np.sqrt((p[0]-c[0])**2+(p[2]-c[2])**2)-r; y=np.abs(p[1]-c[1])-h; return np.maximum(np.maximum(x,y),(x+y+ch)*.7071)
def smin(a,b,k): h=np.clip(.5+.5*(b-a)/k,0,1); return b*(1-h)+a*h-k*h*(1-h)
def rings(shape,oct=4,seed=0,base=8):
    """ruido de valor en imagen"""
    r=np.random.default_rng(seed); H,W=shape; o=np.zeros(shape,f); a=1.; t=0
    for i in range(oct):
        n=base*2**i; o+=a*cv2.resize(r.random((max(2,n*H//max(H,W)+1),max(2,n*W//max(H,W)+1))).astype(f),(W,H),interpolation=cv2.INTER_CUBIC); t+=a; a*=.55
    return o/t
def vnoise(P,scale,seed=0):
    """ruido 3D barato por celdas suavizadas"""
    q=[P[i]*scale+seed*7.3 for i in range(3)]; i=[np.floor(v).astype(np.int64) for v in q]; w=[ss(0,1,v-j) for v,j in zip(q,i)]
    def h(a,b,c): n=(a*73856093)^(b*19349663)^(c*83492791); n=(n^(n>>13))*1274126177; return ((n&0xffff)/65535.).astype(f)
    o=0
    for dx in(0,1):
        for dy in(0,1):
            for dz in(0,1): o=o+h(i[0]+dx,i[1]+dy,i[2]+dz)*(w[0] if dx else 1-w[0])*(w[1] if dy else 1-w[1])*(w[2] if dz else 1-w[2])
    return o
def march(scene,ro,rd,tmax=20,steps=90,eps=.0012,k=.9):
    """scene(p)->lista [(dist,material)]. Devuelve t, golpe, material, normal, posición, oclusión"""
    sh=rd[0].shape; n=rd[0].size; ro=[np.broadcast_to(o,sh).ravel().astype(f) for o in ro]; rd=[d.ravel().astype(f) for d in rd]
    t=np.zeros(n,f); act=np.arange(n); hit=np.zeros(n,bool)
    D=lambda p: np.minimum.reduce([d for d,_ in scene(p)])
    for _ in range(steps):
        p=[ro[i][act]+rd[i][act]*t[act] for i in range(3)]; d=D(p); t[act]+=d*k; h=d<eps; hit[act[h]]=True; act=act[~h&(t[act]<tmax)]
        if not len(act): break
    I=np.flatnonzero(hit); p=[ro[i][I]+rd[i][I]*t[I] for i in range(3)]; parts=scene(p); ds=np.stack([d for d,_ in parts]); m=np.array([k for _,k in parts])[ds.argmin(0)]
    e=.003; N=[]
    for a in range(3):
        q=list(p); q[a]=p[a]+e; r=list(p); r[a]=p[a]-e; N.append(D(q)-D(r))
    l=np.sqrt(sum(v*v for v in N))+1e-9; N=[v/l for v in N]
    ao=np.ones(len(I),f)
    for s,w in((.05,.9),(.13,.6),(.28,.35)): ao-=w*np.clip(s-D([p[i]+N[i]*s for i in range(3)]),0,1)/s*.45
    def up(v,fill=0): o=np.full((n,)+v.shape[1:],fill,v.dtype); o[I]=v; return o.reshape(sh+v.shape[1:])
    return dict(t=t.reshape(sh),hit=hit.reshape(sh),mat=up(m,-1),N=np.dstack([up(v) for v in N]),P=np.dstack([up(v) for v in p]),ao=np.clip(up(ao),0,1),D=D,I=I)
def shadow(g,L,dist=3,k=7,steps=24):
    I=g['I']; P=g['P'].reshape(-1,3)[I]; N=g['N'].reshape(-1,3)[I]; p=[P[:,i]+N[:,i]*.02 for i in range(3)]; t=np.full(len(I),.03,f); r=np.ones(len(I),f)
    if L.__class__ is tuple: L=[np.full(len(I),v,f) for v in L]
    for _ in range(steps):
        d=g['D']([p[i]+L[i]*t for i in range(3)]); r=np.minimum(r,np.clip(k*d/t,0,1)); t+=np.clip(d,.02,.4)
    o=np.ones(g['hit'].size,f); o[I]=r; return o.reshape(g['hit'].shape)
def kuwahara(img,r=3):
    """pinceladas: cada píxel toma la media del cuadrante más uniforme"""
    img=img.astype(f); k=r+1; m=cv2.blur(img,(k,k),borderType=cv2.BORDER_REPLICATE); s=cv2.blur((img*img),(k,k),borderType=cv2.BORDER_REPLICATE)-m*m; v=s.sum(2); H,W=v.shape; o=r//2+r%2
    best=None
    for dy in(-o,o):
        for dx in(-o,o):
            M=np.float32([[1,0,dx],[0,1,dy]]); mm=cv2.warpAffine(m,M,(W,H),borderMode=cv2.BORDER_REPLICATE); vv=cv2.warpAffine(v,M,(W,H),borderMode=cv2.BORDER_REPLICATE)
            if best is None: best,out=vv,mm
            else: q=vv<best; best=np.where(q,vv,best); out=np.where(q[...,None],mm,out)
    return out
