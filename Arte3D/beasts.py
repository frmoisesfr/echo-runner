from lib import *
def skin(name,a,b,crack=(.05,.75,1.),ck=0.):
    n=N(name); o=n.n('TexCoord').outputs['Object']; c=n.mix(n.ramp(n.noise(3.2,8,.65),(.34,(0,0,0)),(.66,(1,1,1))),a,b); d=n.ramp(n.ao(.16),(.30,(1,1,1)),(.95,(0,0,0))); c=n.mix(n.math('MULTIPLY',d,.9),c,tuple(x*.12 for x in a))
    g=n.n('NewGeometry'); e=n.ramp(g.outputs['Pointiness'],(.51,(0,0,0)),(.585,(1,1,1))); c=n.mix(n.math('MULTIPLY',e,.75),c,tuple(min(1,x*2.3+.06) for x in b))
    v=n.n('TexVoronoi',feature='DISTANCE_TO_EDGE'); v.inputs['Scale'].default_value=5.5; wa=n.n('MixRGB'); wa.inputs[0].default_value=.16; n.l(o,wa.inputs[1]); nn=n.n('TexNoise'); nn.inputs['Scale'].default_value=5; n.l(o,nn.inputs['Vector']); n.l(nn.outputs[1],wa.inputs[2]); n.l(wa.outputs[0],v.inputs['Vector']); cr=n.ramp(v.outputs[0],(.0,(1,1,1)),(.055,(0,0,0))); gate=n.ramp(n.noise(2.1,2),(.50,(0,0,0)),(.62,(1,1,1))); cg=n.math('MULTIPLY',cr,gate)
    c=n.mix(n.math('MULTIPLY',cr,.7),c,tuple(x*.15 for x in a)); w=n.n('TexNoise',noise_type='RIDGED_MULTIFRACTAL'); w.inputs['Scale'].default_value=5; w.inputs['Detail'].default_value=6; n.l(o,w.inputs['Vector']); h=n.math('SUBTRACT',n.math('MULTIPLY',w.outputs[0],.6),n.math('MULTIPLY',cr,.8))
    return n.bsdf(c,n.math('ADD',n.math('MULTIPLY',n.noise(12,5),.4),.32),0,.05,h,.85,emit=crack,ek=n.math('MULTIPLY',cg,ck))
def mats(k=0.):
    return dict(skin=skin('piel',(.040,.105,.150),(.105,.225,.300),ck=k),crust=skin('costra',(.10,.21,.28),(.25,.42,.50),ck=0),horn=worn('cuerno',(.26,.38,.43),(.03,.06,.08),(.75,.88,.92),.42,0,.15,9,.3),dark=worn('boca',(.004,.010,.016),(0,0,0),(.02,.05,.07),.35,0,.3),eye=glow('ojo',(.10,.80,1.),7.),tooth=worn('diente',(.52,.62,.60),(.08,.12,.12),(.9,.95,.95),.35,0,.2))
class Blob:
    def __init__(s): s.bm=bmesh.new()
    def e(s,p,r,rot=(0,0,0)):
        r=r if hasattr(r,'__len__') else (r,r,r); bmesh.ops.create_icosphere(s.bm,subdivisions=3,radius=1,matrix=M.Translation(p)@Euler(rot).to_matrix().to_4x4()@M.Diagonal((*r,1)))
    def c(s,p,q,a,b,mid=0.,n=7):
        p,q=V(p),V(q)
        for i in range(n): t=i/(n-1); s.e(p.lerp(q,t),(a+(b-a)*t)+mid*math.sin(t*math.pi))
    def done(s,mat,root,voxel,disp=((.30,.075),(.10,.030)),smooth=6):
        o=add('cuerpo',mesh(s.bm),mat,root); r=o.modifiers.new('r','REMESH'); r.mode='VOXEL'; r.voxel_size=voxel; r.use_smooth_shade=True; m=o.modifiers.new('s','SMOOTH'); m.factor=.5; m.iterations=smooth
        for i,(sc,st) in enumerate(disp): t=D.textures.get(f'bt{sc}') or D.textures.new(f'bt{sc}','CLOUDS'); t.noise_scale=sc; t.noise_depth=3; d=o.modifiers.new('d','DISPLACE'); d.texture=t; d.strength=st; d.mid_level=.5; d.texture_coords='LOCAL'
        return o
def horn(p,d,r,h,mat,root,curve=(0,0,0),n=8,sides=7):
    """cuerno curvo facetado"""
    bm=bmesh.new(); d=V(d).normalized(); u=d.orthogonal().normalized(); w=d.cross(u); p=V(p); rings=[]
    for i in range(n):
        t=i/n; c=p+d*h*t+V(curve)*t*t*h; q=r*(1-t)**.8*(1+.10*math.sin(t*22)); rings.append([bm.verts.new(c+(u*math.cos(a)+w*math.sin(a))*q) for a in [k*2*math.pi/sides for k in range(sides)]])
    tip=bm.verts.new(p+d*h+V(curve)*h)
    for a,b in zip(rings,rings[1:]):
        for k in range(sides): bm.faces.new((a[k],a[(k+1)%sides],b[(k+1)%sides],b[k]))
    for k in range(sides): bm.faces.new((rings[-1][k],rings[-1][(k+1)%sides],tip))
    bm.faces.new(rings[0][::-1]); return add('cuerno',mesh(bm,smooth=False),mat,root)
def rock(p,nrm,r,mat,root,rng,flat=.45):
    bm=bmesh.new(); bmesh.ops.create_icosphere(bm,subdivisions=2,radius=1); sd=rng.uniform(0,50)
    for v in bm.verts: v.co*=1+.45*noise.noise(v.co*1.1+V((sd,0,0)))
    bmesh.ops.dissolve_limit(bm,angle_limit=.34,verts=bm.verts,edges=bm.edges); q=V(nrm).to_track_quat('Z','Y').to_matrix().to_4x4()@M.Rotation(rng.uniform(0,6),4,'Z'); bmesh.ops.transform(bm,matrix=M.Translation(p)@q@M.Diagonal((r*rng.uniform(.8,1.3),r*rng.uniform(.7,1.1),r*flat,1)),verts=bm.verts); bmesh.ops.bevel(bm,geom=bm.edges[:],offset=r*.05,segments=1,affect='EDGES'); return add('placa',mesh(bm,smooth=False),mat,root)
def leg(b,hip,L1,L2,sw,lift,r,bend=1.,stride=.22,out=0.):
    foot=V((hip.x+out,hip.y+sw*stride,.09+lift*.12)); d=foot-hip; dl=min(d.length,L1+L2-.01); d=d.normalized()*dl; a=math.acos(max(-1,min(1,(L1*L1+dl*dl-L2*L2)/(2*L1*dl)))); kn=hip+M.Rotation(a*bend,3,V((1,0,0)))@d.normalized()*L1; foot=hip+d
    b.c(hip,kn,r*1.25,r*.95,r*.12); b.c(kn,foot,r*.92,r*.80,r*.15); return kn,foot
def brute(m,ph=0.,k=0.,eyes=True,voxel=.020,parent=None):
    root=add('acechador',None,parent=parent); rng=random.Random(4); b=Blob(); s=math.sin; c=math.cos; bob=k*.035*abs(c(ph)); up=V((0,0,bob)); tw=k*.10*s(ph)
    b.e(V((0,.02,.78))+up,(.33,.27,.30)); b.e(V((0,.11,1.10))+up,(.45,.30,.31)); b.e(V((0,-.08,1.34))+up,(.43,.29,.25)); b.e(V((0,-.02,1.0))+up,(.37,.29,.34))
    for sd in(-1,1):
        f=ph+(0 if sd<0 else math.pi); sw=s(f)*k; lift=max(0,c(f))*k; kn,ft=leg(b,V((sd*.20,0,.64))+up,.30,.30,sw,lift,.145,out=sd*.05); b.e(ft+V((0,.07,-.02)),(.135,.20,.085)); 
        for i in(-1,0,1): horn(ft+V((i*.075,.24,-.035)),(i*.1,1,-.1),.035,.09,m['horn'],root)
        b.e(V((sd*.155,.30,1.10))+up,(.19,.10,.15)); b.e(V((sd*.30,-.02,1.40))+up,(.22,.19,.16))   # pectoral y trapecio
        sh=V((sd*.50,.04+sd*tw,1.26))+up; el=sh+V((sd*.20,-.06-sw*.12,-.40)); wr=el+V((sd*.02,.20-sw*.20,-.36)); b.e(sh,(.215,.215,.21)); b.c(sh,el,.170,.140,.030); b.c(el,wr,.150,.140,.045); fi=wr+V((0,.03,-.08)); b.e(fi,(.140,.150,.130))
        for i in(-1,0,1): q=fi+V((i*.080,.075,-.07)); b.c(q,q+V((i*.012,.045,-.10)),.050,.040,n=3); horn(q+V((i*.012,.05,-.115)),(i*.1,.25,-1),.034,.12,m['horn'],root,(0,.25,0))
        b.c(fi+V((-sd*.11,.05,-.02)),fi+V((-sd*.13,.13,-.10)),.048,.036,n=3)
        for i,(p,d,r,h) in enumerate(((V((sd*.42,-.06,1.50)),(sd*.5,-.2,1),.070,.30),(V((sd*.60,-.03,1.42)),(sd*.9,-.2,.8),.062,.25),(V((sd*.24,-.16,1.55)),(sd*.25,-.35,1),.062,.25),(V((sd*.12,-.27,1.42)),(sd*.1,-1,.6),.055,.20))): horn(p+up,d,r,h,m['horn'],root,(sd*.1,-.25,.15))
        horn(el+V((sd*.05,-.10,.0)),(sd*.4,-1,.25),.050,.17,m['horn'],root)
        for i in range(8): a=rng.uniform(-1.9,1.2); q=sh+V((sd*abs(c(a))*.17,s(a)*.17,rng.uniform(-.10,.17))); rock(q,q-sh+V((0,0,.02)),rng.uniform(.06,.11),m['crust'],root,rng)
        for i in range(6): t=rng.uniform(.15,.85); q=el.lerp(wr,t); a=rng.uniform(-.8,1.2); dv=V((sd*c(a),s(a)*.9,.1)); rock(q+dv*.165,dv,rng.uniform(.05,.085),m['crust'],root,rng)
    for i in range(20):
        a=rng.uniform(-2.9,-.25); h=rng.uniform(1.0,1.56); r=1-max(0,(h-1.25))*1.6; q=V((c(a)*.40*r,s(a)*.31*r-.06,h)); rock(q+up,V((c(a),s(a),(h-1.2)*2.4)),rng.uniform(.06,.115),m['crust'],root,rng)
    hd=V((0,.40,1.30))+up; b.c((0,.12,1.30+bob),hd,.20,.165,n=4); b.e(hd+V((0,.02,.02)),(.165,.175,.165)); b.e(hd+V((0,.145,.085)),(.150,.060,.036)); b.e(hd+V((0,.12,-.115)),(.150,.125,.070)); b.e(hd+V((0,.170,-.005)),(.040,.045,.040))
    for sd in(-1,1):
        ball('cuenca',.046,hd+V((sd*.070,.168,.038)),m['dark'],root,(1.1,.6,.8)); horn(hd+V((sd*.095,.205,-.105)),(sd*.12,.12,1),.026,.13,m['tooth'],root,(0,-.1,0)); horn(hd+V((sd*.13,-.02,.12)),(sd*1,-.25,.5),.045,.17,m['horn'],root,(0,.1,.5))
        if eyes: ball('ojo',.021,hd+V((sd*.070,.197,.037)),m['eye'],root,(1.25,.6,.72))
        for i in(1,2): horn(hd+V((sd*.030*i,.232-.01*i,-.098)),(0,.08,1),.013,.045,m['tooth'],root)
    box('boca',(.20,.05,.035),hd+V((0,.200,-.062)),m['dark'],root,.012)
    b.done(m['skin'],root,voxel); root['ojos']=(.070,1.337,.60); return root
def sentinel(m,ph=0.,k=0.,eyes=True,voxel=.020,parent=None):
    """vigía: tronco de roca, cuernos en forma de antena y garganta abierta que grita"""
    root=add('centinela',None,parent=parent); rng=random.Random(9); b=Blob(); s=math.sin; c=math.cos; bob=.015*s(ph)*k; up=V((0,0,bob))
    b.e((0,0,.30),(.36,.32,.28)); b.e(V((0,0,.72))+up,(.33,.28,.38)); b.e(V((0,.02,1.06))+up,(.40,.27,.24)); b.c(V((0,.04,1.20))+up,V((0,.12,1.46))+up,.17,.15,n=4); hd=V((0,.14,1.50))+up; b.e(hd,(.165,.165,.17)); b.e(hd+V((0,.14,.055)),(.145,.05,.03))
    for i in range(9): a=i*2*math.pi/9+.2; q=V((c(a)*.30,s(a)*.27,.14)); b.c(q,V((c(a)*.46,s(a)*.42,.05)),.10,.05,n=4)
    for sd in(-1,1):
        sh=V((sd*.42,.02,1.14))+up; el=V((sd*.52,.10,.74))+up; wr=V((sd*.24,.33,.70))+up; b.e(sh,(.17,.17,.17)); b.c(sh,el,.125,.11,.02); b.c(el,wr,.115,.10,.02); b.e(wr+V((-sd*.05,.02,0)),(.11,.09,.10))
        horn(hd+V((sd*.10,-.02,.10)),(sd*1,-.1,.55),.070,.48,m['horn'],root,(-sd*.15,0,.75),12); horn(hd+V((sd*.13,-.04,.0)),(sd*1,-.2,.05),.050,.27,m['horn'],root,(0,0,.6)); horn(sh+V((sd*.05,-.03,.10)),(sd*.6,-.2,1),.07,.26,m['horn'],root)
        for i in range(8): a=rng.uniform(0,6.28); q=sh+V((sd*abs(c(a))*.14,s(a)*.14,rng.uniform(-.08,.14))); rock(q,q-sh,rng.uniform(.06,.10),m['crust'],root,rng)
        ball('cuenca',.045,hd+V((sd*.068,.142,.010)),m['dark'],root,(1.1,.6,.9)); 
        if eyes: ball('ojo',.021,hd+V((sd*.068,.170,.010)),m['eye'],root,(1.2,.6,.8))
        for i in range(3): horn(hd+V((sd*(.022+.034*i),.150-.012*i,-.055)),(0,.15,-1),.014,.06,m['tooth'],root); horn(hd+V((sd*(.022+.034*i),.135-.012*i,-.165)),(0,.15,1),.014,.05,m['tooth'],root)
    ball('garganta',.085,hd+V((0,.105,-.105)),m['dark'],root,(1.15,.6,.75)); b.e(hd+V((0,.08,-.185)),(.13,.11,.04))
    for i in range(26): a=rng.uniform(0,6.28); h=rng.uniform(.18,1.0); r=.34; q=V((c(a)*r,s(a)*r*.86,h)); (s(a)<.4) and rock(q+up,V((c(a),s(a),.1)),rng.uniform(.07,.13),m['crust'],root,rng)
    b.done(m['skin'],root,voxel); root['ojos']=(.068,1.51,.31); return root
def hunter(m,ph=0.,k=0.,eyes=True,voxel=.017,parent=None):
    root=add('cazador',None,parent=parent); rng=random.Random(2); b=Blob(); s=math.sin; c=math.cos; bob=.03*s(2*ph)*k; up=V((0,0,bob)); sp=[V((0,-.42,.70)),V((0,-.22,.76)),V((0,.0,.79)),V((0,.22,.85)),V((0,.38,.92))]
    for p,r in zip(sp,(.150,.140,.165,.200,.175)): b.e(p+up,(r,r*1.15,r*1.12))
    b.e(V((0,.20,.72))+up,(.15,.22,.17)); hd=V((0,.66,1.00))+up; b.c(sp[4]+up,hd,.13,.105,n=5); b.e(hd,(.115,.15,.105)); b.c(hd+V((0,.05,-.01)),hd+V((0,.25,-.045)),.085,.050,n=4); b.c(hd+V((0,.02,-.075)),hd+V((0,.20,-.125)),.055,.032,n=4)
    p=sp[0]; 
    for i in range(9): t=i/8; b.e(V((s(ph*1+t*3)*.10*t*(.4+k),-.50-.62*t,.68-.20*t+.28*t*t))+up,.095*(1-t)**.8+.018)
    for sd in(-1,1):
        for fr in(0,1):
            f=ph+(0 if (sd<0)==(fr==1) else math.pi); sw=s(f)*k; lift=max(0,c(f))*k; hip=V((sd*.155,.28 if fr else -.38,.74))+up; b.e(hip,(.115,.15,.17)); kn,ft=leg(b,hip,.36,.36,sw,lift,.066,1. if not fr else -1.,.27,sd*.06); b.e(ft+V((0,.05,-.02)),(.07,.11,.05))
            for i in(-1,0,1): horn(ft+V((i*.042,.13,-.03)),(i*.15,1,-.25),.022,.09,m['horn'],root)
        ball('cuenca',.036,hd+V((sd*.078,.095,.030)),m['dark'],root,(.7,1.,.8)); 
        if eyes: ball('ojo',.018,hd+V((sd*.092,.110,.032)),m['eye'],root)
        horn(hd+V((sd*.07,-.04,.07)),(sd*.5,-1,.6),.038,.26,m['horn'],root,(0,-.1,.3))
        for i in range(4): horn(hd+V((sd*(.055-.007*i),.10+.042*i,-.070)),(0,0,-1),.011,.048,m['tooth'],root)
        for i in range(7): q=V((sd*rng.uniform(.10,.17),rng.uniform(-.4,.35),rng.uniform(.76,.95))); rock(q+up,V((sd,0,.7)),rng.uniform(.045,.075),m['crust'],root,rng)
    for i in range(9): t=i/8; y=.42-.95*t; z=1.06-.30*t if i<5 else .93-.12*(t-.5); horn(V((0,y,z-.05))+up,(0,-.55,1),.040,.22-.12*abs(t-.3),m['horn'],root,(0,-.25,0))
    b.done(m['skin'],root,voxel,((.22,.045),(.08,.018)),4); root['ojos']=(.085,1.03,.775); return root
if __name__=='__main__':
    out=sys.argv[-1]; s=reset(96,(1700,760),False); m=mats(1.6); world((.03,.07,.12),.4)
    n=N('suelo').bsdf((.03,.05,.07),.45); add('s',mesh(box_bm((30,30),(30,30),.1,0)),n).location=(0,0,-.1)
    for i,(fn,yaw,ph,k) in enumerate(((brute,3.14,0,0),(brute,2.2,1.,1),(sentinel,3.4,0,0),(hunter,2.1,1.,1),(hunter,3.5,0,0))): r=fn(m,ph,k); r.location=(-3.3+i*1.65,0,0); r.rotation_euler=(0,0,yaw)
    area((-3,-4,6),(0,0,.8),1.5,600,(.75,.92,1.)); area((3.5,3.5,3.2),(0,0,1.),2.,620,(.15,.75,1.)); area((-4,3,2.2),(0,0,1.),1.5,360,(.12,.6,1.))
    camera((0,-9.6,2.8),(0,0,.85),lens=58); render(out)
