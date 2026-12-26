from lib import *
def suitmat():
    n=N('traje'); o=n.n('TexCoord').outputs['Object']; a=n.noise(4.5,6,.62); c=n.mix(n.ramp(a,(.36,(0,0,0)),(.66,(1,1,1))),(.70,.33,.012),(.93,.52,.03))
    # manchas de grasa, suciedad en pliegues y bajos, rozaduras claras en aristas
    st=n.ramp(n.noise(7.5,9,.72),(.52,(0,0,0)),(.66,(1,1,1))); c=n.mix(n.math('MULTIPLY',st,.42),c,(.24,.11,.02))
    d=n.ramp(n.ao(.13),(.35,(1,1,1)),(.92,(0,0,0))); c=n.mix(n.math('MULTIPLY',d,.85),c,(.13,.055,.010))
    z=n.n('SeparateXYZ'); g=n.n('NewGeometry'); n.l(g.outputs['Position'],z.inputs[0]); lo=n.ramp(z.outputs[2],(.10,(1,1,1)),(.62,(0,0,0))); c=n.mix(n.math('MULTIPLY',n.math('MULTIPLY',lo,n.noise(9,7,.7)),1.05),c,(.10,.060,.028))
    e=n.ramp(g.outputs['Pointiness'],(.515,(0,0,0)),(.575,(1,1,1))); c=n.mix(n.math('MULTIPLY',e,.6),c,(1.,.72,.20))
    # arrugas: bandas deformadas, finas y de cresta marcada
    m1=n.n('Mapping'); n.l(o,m1.inputs[0]); m1.inputs['Scale'].default_value=(1.,1.,2.6); w=n.n('TexNoise',noise_type='RIDGED_MULTIFRACTAL'); w.inputs['Scale'].default_value=3.4; w.inputs['Detail'].default_value=3.; w.inputs['Distortion'].default_value=.5; n.l(m1.outputs[0],w.inputs['Vector'])
    h=n.math('ADD',n.math('MULTIPLY',w.outputs[0],.55),n.math('MULTIPLY',n.noise(60,3),.05)); r=n.math('ADD',n.math('MULTIPLY',n.noise(14,6),.40),.24)
    return n.bsdf(c,r,0.,.10,h,.75,sheen=.05)
def mats():
    m={}
    m['suit']=suitmat()
    m['band']=worn('banda',(.42,.085,.02),(.06,.02,.01),(.7,.25,.08),.5,0,.1,8)
    m['dark']=worn('goma',(.030,.038,.055),(.008,.01,.014),(.12,.15,.20),.55,0,0,9)
    m['strap']=worn('cinta',(.022,.027,.040),(.006,.008,.01),(.09,.11,.15),.75,0,0,30,.3)
    m['red']=worn('bombona',(.62,.018,.020),(.09,.006,.008),(.95,.16,.10),.27,0,.6,5,.03,.4,.6)
    m['metal']=worn('metal',(.42,.46,.52),(.05,.05,.06),(.9,.92,.95),.33,.9,0,12,.05)
    m['tape']=N('reflectante').bsdf((.62,.72,.74),.32,.35,emit=(.55,.85,.95),ek=.10)
    n=N('visor'); m['glass']=n.bsdf((.006,.045,.065),.06,0.,1.,emit=(.02,.55,.75),ek=n.math('MULTIPLY',n.ramp(n.noise(3.2,1,.4),(.44,(.02,.02,.02)),(.60,(1,1,1))),.42))
    m['cyan']=glow('luz cian',(.12,.85,1.),9.); m['label']=worn('etiqueta',(.75,.72,.62),(.2,.18,.12),(.9,.9,.85),.6); return m
def seg_mats(p0,p1,front=V((0,1,0))):
    z=(p1-p0).normalized(); y=(front-z*front.dot(z)).normalized(); x=y.cross(z); return M((( x.x,y.x,z.x,p0.x),(x.y,y.y,z.y,p0.y),(x.z,y.z,z.z,p0.z),(0,0,0,1)))
def limb(bms,p0,p1,s0,s1,folds,rng,amp=.012,bev=.35):
    """tela: rodajas de caja con tamaños e inclinaciones algo distintos, que al fundirse hacen pliegues"""
    Mx=seg_mats(p0,p1); L=(p1-p0).length; n=folds
    for i in range(n):
        t=i/n; h=L/n*1.45; a=[s0[k]+(s1[k]-s0[k])*t for k in(0,1)]; b=[s0[k]+(s1[k]-s0[k])*min(1,t+1/n) for k in(0,1)]; e=amp*(1 if i%2 else -.6)+rng.uniform(-.3,.3)*amp
        bm=box_bm((a[0]+e,a[1]+e),(b[0]+e*.6,b[1]+e*.6),h,min(a)*bev*.5,3); T=Mx@M.Translation((0,0,L*t-h*.12))@Euler((rng.uniform(-.12,.12),rng.uniform(-.12,.12),0)).to_matrix().to_4x4(); bmesh.ops.transform(bm,matrix=T,verts=bm.verts); bms.append(bm)
def pose(ph=0.,k=0.,breath=0.):
    """articulaciones; ph=fase del paso, k=1 andando"""
    s=math.sin; c=math.cos; P={}; bob=k*.028*abs(c(ph))-k*.012+breath*.006; lean=k*.045; P['bob']=bob; P['lean']=lean; P['tw']=k*.10*s(ph)
    for sd in(-1,1):
        f=ph+(0 if sd<0 else math.pi); sw=s(f)*k; lift=max(0.,c(f))*k      # sw>0: pie delante
        hip=V((sd*.125,0,.80+bob)); foot=V((sd*(.135-.01*k),sw*.235,.115+lift*.13)); d=foot-hip; L1,L2=.335,.350; dl=min(d.length,L1+L2-.004); d=d.normalized()*dl; foot=hip+d; a=math.acos(max(-1,min(1,(L1*L1+dl*dl-L2*L2)/(2*L1*dl)))); ax=V((1,0,0)); kn=hip+(M.Rotation(a,3,ax)@d.normalized())*L1
        P[sd]=dict(hip=hip,knee=kn,foot=foot,toe=lift*-.35+max(0,-sw)*-.45*k+(max(0,sw)*.25*k if lift<.3 else 0))
        sh=V((sd*.285,lean*.6,1.205+bob)); swa=-s(f)*k*.55; el=sh+M.Rotation(swa,3,ax)@V((sd*.085,-.015+.03*k,-.235)); wr=el+M.Rotation(swa*1.15+.30+.30*k,3,ax)@V((sd*.015,0,-.215)); P[sd].update(sh=sh,el=el,wr=wr)
    return P
def hero(m,P,parent=None,voxel=.011,seed=3):
    root=add('explorador',None,parent=parent); rng=random.Random(seed); bms=[]; bob=P['bob']; ly=P['lean']; vz=lambda z:V((0,0,z+bob))
    def bx(p,s0,s1,h,bev,rot=(0,0,0)): bm=box_bm(s0,s1,h,bev,4); bmesh.ops.transform(bm,matrix=M.Translation(p)@Euler(rot).to_matrix().to_4x4(),verts=bm.verts); bms.append(bm)
    # torso con cintura marcada y faldón
    bx(vz(.70),(.40,.27),(.43,.29),.13,.06); bx(vz(.79),(.43,.29),(.40,.27),.12,.05); bx(vz(.89)+V((0,ly*.3,0)),(.42,.28),(.50,.32),.20,.06,(-ly,0,0)); bx(vz(1.04)+V((0,ly*.5,0)),(.505,.325),(.47,.30),.21,.075,(-ly,0,P['tw']*.4))
    for sd in(-1,1):
        q=P[sd]; limb(bms,q['hip']+V((0,0,.05)),q['knee'],(.225,.245),(.185,.195),4,rng,.007); limb(bms,q['knee']+V((0,0,.025)),q['foot']+V((0,0,.035)),(.185,.195),(.212,.226),4,rng,.010)
        limb(bms,q['sh']+V((-sd*.05,0,.02)),q['el'],(.185,.200),(.150,.160),4,rng,.007); limb(bms,q['el']+(q['el']-q['wr'])*.10,q['wr'],(.150,.160),(.158,.165),4,rng,.008)
    bm=bmesh.new()
    for b in bms: me=mesh(b,'t'); bm.from_mesh(me); D.meshes.remove(me)
    suit=add('traje',mesh(bm,'traje'),m['suit'],root); r=suit.modifiers.new('r','REMESH'); r.mode='VOXEL'; r.voxel_size=voxel; r.use_smooth_shade=True; s=suit.modifiers.new('s','SMOOTH'); s.factor=.5; s.iterations=3
    for nm,sc,st in(('a',.20,.040),('b',.085,.012)): t=D.textures.get('tx'+nm) or D.textures.new('tx'+nm,'CLOUDS'); t.noise_scale=sc; t.noise_depth=2; d=suit.modifiers.new(nm,'DISPLACE'); d.texture=t; d.strength=st; d.mid_level=.5; d.texture_coords='LOCAL'
    # casco: caja alta de cantos blandos
    H=add('casco',None,parent=root); H.location=(0,ly*1.2,1.265+bob); H.rotation_euler=(-ly*.5,0,P['tw']*-.5)
    hb=box_bm((.475,.455),(.445,.425),.525,.075,5); hs=add('capucha',mesh(hb,'capucha'),m['suit'],H); hs.location=(0,0,.03); sb=hs.modifiers.new('s','SUBSURF'); sb.levels=sb.render_levels=3
    t=D.textures['txa']; d=hs.modifiers.new('d','DISPLACE'); d.texture=t; d.strength=.016; d.texture_coords='LOCAL'; d.mid_level=.5
    box('faldon',(.515,.415,.085),(0,-.005,.030),m['suit'],H,.034,(.485,.395)); box('banda',(.488,.468,.060),(0,0,.110),m['band'],H,.022)
    for sd in(-1,1): box('costura',(.016,.40,.36),(sd*.150,-.004,.375),m['suit'],H,.007,rot=(0,0,0)) if False else None
    box('visera',(.375,.05,.255),(0,.212,.330),m['dark'],H,.030); box('cristal',(.315,.05,.195),(0,.226,.330),m['glass'],H,.026)
    for sd in(-1,1): cyl('filtro',.050,.045,(sd*.120,.235,.135),m['dark'],H,(math.pi/2,0,0)); cyl('rejilla',.034,.05,(sd*.120,.242,.135),m['metal'],H,(math.pi/2,0,0),.006)
    for sd in(-1,1): cyl('oido',.062,.040,(sd*.238,0,.335),m['dark'],H,(0,math.pi/2,0)); cyl('oido luz',.030,.048,(sd*.240,0,.335),m['cyan'] if sd>0 else m['metal'],H,(0,math.pi/2,0),.006)
    # remate y costura superior
    box('refuerzo',(.10,.30,.018),(0,0,.556),m['suit'],H,.008)
    # pecho y espalda
    B=add('arnes',None,parent=root); B.location=(0,ly*.7,1.03+bob); B.rotation_euler=(-ly,0,P['tw']*.4)
    for sd in(-1,1):
        tube('tirante',[(sd*.115,-.172,-.17),(sd*.135,-.182,.05),(sd*.150,-.135,.205),(sd*.150,.02,.240),(sd*.145,.140,.195),(sd*.125,.180,.03),(sd*.115,.165,-.16)],.021,m['strap'],B)
    be=add('cinturon',mesh(box_bm((.462,.318),(.455,.312),.058,.022,4)),m['strap'],root); be.location=(0,ly*.2,.835+bob); box('hebilla',(.085,.025,.052),(0,.168+ly*.2,.864+bob),m['metal'],root,.010)
    for sd in(-1,1): box('bolsa',(.070,.105,.115),(sd*.232,.03,.835+bob),m['dark'],root,.020); box('solapa',(.076,.112,.035),(sd*.234,.03,.885+bob),m['strap'],root,.014)
    box('emisor',(.15,.045,.105),(0,.178,.015),m['dark'],B,.016); cyl('emisor luz',.031,.03,(-.028,.202,.015),m['cyan'],B,(math.pi/2,0,0),.008); box('rejilla2',(.030,.01,.060),(.036,.202,.015),m['metal'],B,.004)
    # bombona: hombros redondeados, funda, válvula, manómetro y manguera
    T=add('bombona',None,parent=B); T.location=(0,-.262,-.035); T.rotation_euler=(.03,0,0); box('placa',(.235,.045,.36),(0,.085,.02),m['dark'],T,.020)
    cyl('cuerpo',.108,.36,(0,0,.02),m['red'],T,bev=.020,n=56); ball('hombro',.108,(0,0,.195),m['red'],T,(1,1,.62)); cyl('funda',.1145,.200,(0,0,-.075),m['dark'],T,bev=.016,n=56); cyl('aro',.1165,.022,(0,0,.034),m['strap'],T,bev=.008,n=56); cyl('aro2',.1165,.024,(0,0,-.165),m['metal'],T,bev=.008,n=56)
    box('marca',(.075,.02,.070),(0,-.1005,.100),m['label'],T,.008); cyl('cuello',.036,.070,(0,0,.285),m['metal'],T,bev=.008); box('valvula',(.085,.060,.050),(0,0,.330),m['dark'],T,.014); box('palanca',(.045,.165,.020),(0,-.030,.372),m['dark'],T,.008,rot=(-.22,0,0)); cyl('manometro',.030,.022,(-.052,-.026,.322),m['metal'],T,(math.pi/2,0,-.5),.005)
    tube('manguera',[(.035,0,.332),(.120,-.030,.350),(.195,-.030,.250),(.215,.030,.090),(.232,.125,-.030),(.235,.230,-.125)],.0175,m['dark'],T)
    # botas, guantes, rodilleras y cintas reflectantes
    for sd in(-1,1):
        q=P[sd]; F=add('pie',None,parent=root); F.location=q['foot']; F.rotation_euler=(q['toe'],0,-sd*.07); box('bota',(.185,.315,.125),(0,.040,-.040),m['dark'],F,.045,(.165,.235)); box('suela',(.198,.332,.040),(0,.040,-.096),m['strap'],F,.014); box('puntera',(.172,.100,.075),(0,.150,-.055),m['dark'],F,.036); box('cana',(.176,.192,.12),(0,-.004,.030),m['dark'],F,.045)
        def on(p0,p1,t,size,mt,off=V((0,0,0)),nm='cinta',bev=.012): X=seg_mats(p0,p1); o=box(nm,size,(0,0,0),mt,root,bev); o.matrix_local=X@M.Translation(V((0,0,(p1-p0).length*t))+off); return o
        on(q['knee'],q['foot'],.44,(.218,.232,.040),m['tape']); on(q['sh'],q['el'],.60,(.183,.193,.036),m['tape']); on(q['knee']+(q['hip']-q['knee'])*.18,q['foot'],.10,(.150,.060,.150),m['dark'],V((0,.098,0)),'rodillera',.028)
        on(q['el'],q['wr'],.93,(.176,.183,.060),m['dark'],nm='puno',bev=.022); on(q['el'],q['wr'],.62,(.115,.05,.10),m['dark'],V((0,-.085,0)),'pulsera',.014) if sd<0 else None
        if sd<0: on(q['el'],q['wr'],.62,(.075,.05,.055),m['cyan'],V((0,-.094,0)),'pantalla',.008)
        G=add('mano',None,parent=root); G.matrix_local=seg_mats(q['el'],q['wr'])@M.Translation((0,0,(q['wr']-q['el']).length+.045)); box('palma',(.112,.130,.110),(0,0,0),m['dark'],G,.036); box('dedos',(.100,.100,.090),(0,.022,.068),m['dark'],G,.034,rot=(-.45,0,0)); box('pulgar',(.045,.050,.085),(-sd*.052,.045,.010),m['dark'],G,.020,rot=(-.6,0,0))
    return root
if __name__=='__main__':
    out=sys.argv[sys.argv.index('--')+1]; s=reset(96,(1500,760),False); m=mats(); world((.03,.07,.12),.45)
    n=N('suelo').bsdf((.03,.05,.07),.45); add('s',mesh(box_bm((30,30),(30,30),.1,0)),n).location=(0,0,-.1)
    for i,(yaw,ph,k) in enumerate(((0,0,0),(2.55,0,0),(3.6,1.1,1.),(.75,2.0,1.))): r=hero(m,pose(ph,k)); r.location=(-1.95+i*1.3,0,0); r.rotation_euler=(0,0,yaw)
    area((-3,-4,6),(0,0,.8),1.3,560,(1.,.93,.82)); area((3.5,3.5,3.2),(0,0,1.),2.,520,(.15,.75,1.)); area((-4,3,2.2),(0,0,1.),1.5,260,(.12,.6,1.))
    camera((0,-7.6,2.7),(0,0,.93),lens=58); render(out)
