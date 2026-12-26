import sys; sys.path.insert(0,'Arte3D'); B3='Arte3D/salida/'; from rm import *
OUT=sys.argv[1]+"/Sprites/World/"; C,P=256,16; T=C+2*P; H=.40; f=np.float32
c=(np.arange(T)+.5-T/2)/C; X,Y=np.meshgrid(c,-c); X=X.astype(f);Y=Y.astype(f)
def pn(n,seed,oct=4):
    """ruido periódico de un tile"""
    r=np.random.default_rng(seed); o=0;a=1;t=0
    for i in range(oct):
        m=n*2**i; g=r.random((m,m)).astype(f); u=((X+.5)%1)*m; v=((Y+.5)%1)*m; i0=np.floor(u).astype(int)%m; j0=np.floor(v).astype(int)%m; fu=ss(0,1,u-np.floor(u)); fv=ss(0,1,v-np.floor(v))
        o=o+a*((g[j0,i0]*(1-fu)+g[j0,(i0+1)%m]*fu)*(1-fv)+(g[(j0+1)%m,i0]*(1-fu)+g[(j0+1)%m,(i0+1)%m]*fu)*fv); t+=a; a*=.55
    return o/t
def bx(x,y,cx,cy,hx,hy): a=np.abs(x-cx)-hx; b=np.abs(y-cy)-hy; return np.hypot(np.maximum(a,0),np.maximum(b,0))+np.minimum(np.maximum(a,b),0)
def aa(d): return np.clip(.5-d*C,0,1)
def ln(d,w): return np.exp(-(d/w)**2)
DIRS=[(0,1),(1,1),(1,0),(1,-1),(0,-1),(-1,-1),(-1,0),(-1,1)]
def red(m):
    for i in(1,3,5,7):
        if not(m>>(i-1)&1 and m>>((i+1)%8)&1): m&=~(1<<i)
    return m
masks=sorted({red(m) for m in range(256)})
def field(mask,x,y,down=0):
    d=np.full(x.shape,9.,f)
    for i,(dx,dy) in enumerate(DIRS):
        if mask>>i&1: continue
        if i%2==1 and not(mask>>(i-1)&1 and mask>>((i+1)%8)&1): continue
        d=smin(d,np.maximum(bx(x,y,dx,dy-(down if dx and not dy else 0),.5,.5+(down if dx and not dy else 0)),0),.06)
    return d
N1,N2,N3=pn(4,1),pn(9,2),pn(3,5); brush=np.floor((N1*.6+N2*.4)*9)/9
TX=B3+"tex/"
def tex(n,h=T):
    """verde = luz y relieve, azul = óxido y pintura (tono cálido)"""
    i=cv2.resize(cv2.imread(TX+n+".png")[...,:3],(T,h),interpolation=cv2.INTER_AREA).astype(f)/255; i=np.clip(i+.6*(i-cv2.GaussianBlur(i,(0,0),1.2)),0,1); w=np.clip((i[...,2]-i[...,0])*2.6,0,1); return i.mean(2)*(1-.55*w),w
TOP,TW=tex("tapa"); CON,CW=tex("consola"); hF=round(H*C); FR,FW=tex("frente",hF); y0=T-P-hF
def full(a): o=np.zeros((T,T),f); o[y0:y0+hF]=a; o[y0+hF:]=a[-1:]; return o
FR,FW=full(FR),full(FW)
def wall(mask):
    d=field(mask,X,Y); dt=field(mask,X,Y-H,.5); inset=.04
    A=ss(inset-.010,inset,d); topm=ss(inset-.005,inset+.005,dt)*A; front=A*(1-topm)
    e=np.maximum(dt-inset,0); eb=np.maximum(d-inset,0)
    # canto biselado iluminado por la onda y resplandor corto hacia dentro
    R=ln(dt-inset-.014,.0095)*(d>inset)*.95+ln(d-inset-.008,.007)*.30*A+.16*np.exp(-e/.045)*topm
    v=np.clip((Y+.5)/H,0,1)
    if mask==0: g,w=CON,CW
    else: g,w=TOP,TW
    G=topm*(g*1.25*(.62+.38*ss(0,.20,e))+.10*np.exp(-e/.02)); Bc=topm*w*.8
    # el frente recibe sombra del voladizo y se oscurece hacia el suelo
    sh=(.30+.70*ss(0,.10,(1-v)))*(.45+.55*ss(0,.55,v)); G=G+front*FR*1.55*sh*(.55+.45*ss(0,.05,eb)); Bc=Bc+front*FW*sh
    if mask==0:
        s1,s2=bx(X,Y,-.18,.265,.15,.10),bx(X,Y,.19,.265,.12,.10); s=np.minimum(s1,s2); w1=.265+.050*np.sin(X*62)*np.exp(-((X+.18)/.08)**2); R=np.maximum(R,(ln(Y-w1,.008)*(s1<-.012)+(ln(Y-(.215+.35*(X-.09)),.007)+.35*ln((Y*24)%1-.5,.2))*(s2<-.012)*.7)*1.1+.18*(s<0)*topm)
    return np.dstack([np.clip(R,0,1),np.clip(G,0,1)*A,np.clip(Bc,0,1)*A,A]).astype(f)
at=np.zeros((T*6,T*8,4),f)
for k,m in enumerate(masks): r,q=divmod(k,8); at[r*T:(r+1)*T,q*T:(q+1)*T]=wall(m)
def save(n,a): cv2.imwrite(OUT+n,(np.clip(a,0,1)[...,[2,1,0,3]]*255+.5).astype('uint8'))
save("T_Walls.png",at)
fl=np.zeros((T,T*4,4),f)
for v in range(4): g,w=tex(f"suelo{v}"); fl[:,v*T:(v+1)*T]=np.dstack([np.zeros_like(g),np.clip(g*1.35,0,1),np.clip(w,0,1),np.ones_like(g)])
save("T_Floor.png",fl)
# ---- maqueta de sala para revisar sin Unity
if len(sys.argv)>2:
    M=["###########","#....#....#","#.##.#.##.#","#..#...#..#","##.#.#.##.#","#..#......#","#.....#...#","###########"]; hh,ww=len(M),len(M[0]); img=np.zeros((hh*C,ww*C,3),f); w=lambda i,j: not(0<=i<hh and 0<=j<ww) or M[i][j]=='#'
    cy=np.array([.3,.92,1.]); 
    for i in range(hh):
        for j in range(ww):
            if M[i][j]=='#': m=red(sum((1<<k) for k,(dx,dy) in enumerate(DIRS) if w(i-dy,j+dx))); k=masks.index(m); r,q=divmod(k,8); t=at[r*T+P:r*T+P+C,q*T+P:q*T+P+C]; b=fl[P:P+C,P:P+C]
            else: v=(i*7+j*3)%4; t=None; b=fl[P:P+C,v*T+P:v*T+P+C]
            F=b[...,1:2]*np.array([.10,.19,.27])*1.2+b[...,2:3]*np.array([.22,.10,.04])
            if t is not None: W=t[...,0:1]*cy*1.1+t[...,1:2]*np.array([.20,.38,.50])+t[...,2:3]*np.array([.42,.20,.07]); F=F*(1-t[...,3:])+W*t[...,3:]
            img[i*C:(i+1)*C,j*C:(j+1)*C]=F
    img=cv2.resize(img,None,fx=.42,fy=.42,interpolation=cv2.INTER_AREA); cv2.imwrite(sys.argv[2],(np.clip(img,0,1)[...,::-1]*255).astype('uint8'))
