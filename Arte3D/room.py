from lib import *
import hero as H, beasts as B
out,size,samples,layers=sys.argv[-4],int(sys.argv[-3]),int(sys.argv[-2]),sys.argv[-1]
s=reset(samples,(size,size),False); s.cycles.volume_bounces=1; s.cycles.max_bounces=5; rng=random.Random(11); s.view_settings.exposure=.32; s.view_settings.look='AgX - High Contrast'
world((.02,.06,.10),.10)
def concrete(name,a,b,wet=False,sc=1.3,panel=None):
    n=N(name); g=n.n('NewGeometry').outputs['Position']; c=n.mix(n.ramp(n.noise(sc,9,.66,g),(.32,(0,0,0)),(.68,(1,1,1))),a,b); st=n.ramp(n.noise(sc*2.7,10,.75,g),(.50,(0,0,0)),(.68,(1,1,1))); c=n.mix(n.math('MULTIPLY',st,.65),c,tuple(x*.25 for x in a)); d=n.ramp(n.ao(.35),(.2,(1,1,1)),(.95,(0,0,0))); c=n.mix(n.math('MULTIPLY',d,.85),c,tuple(x*.12 for x in a))
    e=n.ramp(n.edge(),(.505,(0,0,0)),(.56,(1,1,1))); c=n.mix(n.math('MULTIPLY',e,.5),c,tuple(x*1.9 for x in b))
    v=n.n('TexVoronoi',feature='DISTANCE_TO_EDGE'); v.inputs['Scale'].default_value=.55; wv=n.mix(.12,g,n.n('TexNoise').outputs[1]); n.l(wv,v.inputs['Vector']); cr=n.ramp(v.outputs[0],(0,(1,1,1)),(.012,(0,0,0))); c=n.mix(n.math('MULTIPLY',cr,.7),c,tuple(x*.1 for x in a))
    h=n.math('SUBTRACT',n.math('MULTIPLY',n.noise(9,8,.7,g),.5),n.math('MULTIPLY',cr,.8))
    if wet: p=n.ramp(n.noise(.62,3,.5,g),(.47,(0,0,0)),(.56,(1,1,1))); r=n.math('SUBTRACT',.62,n.math('MULTIPLY',p,.55)); c=n.mix(n.math('MULTIPLY',p,.55),c,tuple(x*.35 for x in a)); h=n.math('MULTIPLY',h,n.math('SUBTRACT',1.,n.math('MULTIPLY',p,.95)))
    else: r=.72
    return n.bsdf(c,r,0,0,h,.5)
wall=concrete('muro',(.055,.105,.135),(.13,.20,.24)); floor=concrete('suelo',(.060,.090,.105),(.14,.19,.21),True); steel=worn('acero',(.055,.085,.105),(.10,.045,.02),(.35,.45,.5),.42,.7,0,3,.2,.7,.7); black=worn('negro',(.018,.026,.034),(.005,.007,.01),(.12,.17,.2),.5,.3,0,4); rust=worn('oxido',(.12,.055,.03),(.02,.012,.01),(.3,.18,.10),.7,.2,0,5,.4); cable=worn('cable',(.010,.013,.018),(.003,.004,.005),(.05,.07,.09),.45)
room=[]; 
def R(o): room.append(o); return o
W,Dp,Hh=6.3,8.2,9.6
# suelo de losas con juntas y ligeros desniveles
for i in range(-4,5):
    for j in range(-4,5):
        z=rng.uniform(-.012,.012); o=R(box('losa',(1.77,1.97,.24),(i*1.8,j*2.0+.6,-.12+z),floor,None,.022,rot=(rng.uniform(-.004,.004),rng.uniform(-.004,.004),0)))
# rejilla en primer plano, como en la referencia
for sx in(-1,1):
    R(box('marco',(2.5,.10,.05),(sx*1.45,-2.55,.02),steel)); R(box('marco',(2.5,.10,.05),(sx*1.45,-3.45,.02),steel)); R(box('foso',(2.5,.85,.02),(sx*1.45,-3.0,.006),black))
    for k in range(34): R(box('barra',(.028,.82,.035),(sx*1.45-1.19+k*.072,-3.0,.025),steel,None,.006,seg=1))
# paredes: paneles de hormigón, pilares, tubos
for k in range(6):
    for r in range(4): R(box('panel',(2.2,.30,2.42),(-5.6+k*2.24,Dp+rng.uniform(-.03,.03),1.2+r*2.46),wall,None,.035))
for sx in(-1,1):
    for k in range(7):
        for r in range(4): R(box('panel',(.30,2.3,2.42),(sx*(W+rng.uniform(-.03,.03)),-6.4+k*2.34,1.2+r*2.46),wall,None,.035))
    for y in(6.9,2.6,-1.6): R(box('pilar',(.75,.85,Hh),(sx*(W-.35),y,Hh/2),wall,None,.06)); R(box('zocalo',(.95,1.05,.5),(sx*(W-.35),y,.25),wall,None,.06)); R(box('viga',(.35,.5,Hh),(sx*(W-.95),y+.1,Hh/2),steel,None,.03))
for y in(7.2,2.6,-1.6): R(box('viga techo',(13,.55,.75),(0,y,Hh-.55),steel,None,.03))
R(box('techo',(14,20,.3),(0,0,Hh+.2),wall))
# portón al fondo tras la criatura
R(box('porton',(5.4,.25,6.3),(0,Dp-.22,3.1),steel,None,.03)); 
for k in range(7): R(box('nervio',(.13,.16,6.1),(-2.4+k*.8,Dp-.40,3.05),steel,None,.02))
for z in(.35,2.2,4.1,6.0): R(box('traviesa',(5.5,.20,.20),(0,Dp-.43,z),steel,None,.02))
for sx in(-1,1): R(box('marco porton',(.55,.6,6.9),(sx*3.0,Dp-.3,3.4),wall,None,.05))
R(box('dintel',(6.6,.7,.7),(0,Dp-.35,6.75),wall,None,.05))
for z,r in((7.7,.16),(8.15,.10),(7.3,.08)): o=R(cyl('tubo',r,13,(0,Dp-.55,z),steel,None,(0,math.pi/2,0)));  [R(cyl('brida',r*1.35,.12,(-5+q*2.5,Dp-.55,z),rust,None,(0,math.pi/2,0))) for q in range(5)]
for sx,y,r in((-1,4.4,.15),(-1,4.8,.09),(1,4.6,.17),(1,.6,.10),(-1,.5,.12)): R(cyl('bajante',r,Hh,(sx*(W-.35),y,Hh/2),steel)); [R(cyl('brida',r*1.35,.10,(sx*(W-.35),y,.8+q*2.1),rust)) for q in range(4)]
# cables colgando
for pts in ([(-6,3,8.6),(-4.6,2.5,5.9),(-3.4,2.2,6.4),(-2.6,2.6,9)],[(-6,1,7.4),(-5,.6,4.9),(-4.0,.8,5.2),(-3.7,1.6,8.9)],[(-6,3.4,6.2),(-5.2,3,3.9),(-4.4,3.2,4.4),(-3.6,2.6,9)],[(6,2,8.8),(4.9,1.6,5.6),(4.0,2.0,6.2),(3.2,2.6,9)],[(6,0,7.2),(5.3,-.2,4.0),(5.0,.4,1.9)],[(-2.2,7.2,8.8),(-.3,6.6,7.5),(1.8,7.2,8.8)],[(6,3.,7.8),(5.0,2.7,4.5),(4.5,2.5,5.4),(4.2,2.6,9)]): R(tube('cable',pts,rng.uniform(.030,.055),cable))
def screen(name,col,k):
    n=N(name); uv=n.n('TexCoord').outputs['Object']; sep=n.n('SeparateXYZ'); n.l(uv,sep.inputs[0]); w=n.noise(9,4,.7); y=n.math('SUBTRACT',sep.outputs[2],n.math('MULTIPLY',n.math('SUBTRACT',w,.5),.38)); ln=n.ramp(n.math('ABSOLUTE',y),(.0,(1,1,1)),(.022,(0,0,0))); sc=n.ramp(n.math('FRACT',n.math('MULTIPLY',sep.outputs[2],26.)),(.42,(.35,.35,.35)),(.55,(1,1,1))); 
    return n.bsdf((.01,.02,.025),.15,0,1.,emit=col,ek=n.math('MULTIPLY',n.math('ADD',n.math('MULTIPLY',ln,2.6),.16),n.math('MULTIPLY',sc,k)))
scr=screen('pantalla',(.10,.85,.85),.42); led=glow('led',(1.,.03,.02),7); led2=glow('led2',(.1,.9,1.),2.2); ledy=glow('led3',(1.,.5,.05),2.2)
# consola de la izquierda
K=add('consola',None); K.location=(-3.75,.55,0); K.rotation_euler=(0,0,.52); parts=[box('mueble',(2.3,1.0,.95),(0,0,.475),black,K,.03),box('pupitre',(2.42,1.05,.10),(0,-.05,1.02),steel,K,.02,rot=(.16,0,0)),box('teclado',(1.0,.42,.05),(-.45,-.22,1.075),black,K,.012,rot=(.16,0,0)),box('teclado',(.75,.42,.05),(.62,-.22,1.075),black,K,.012,rot=(.16,0,0))]
for i in range(11):
    for j in range(4): parts.append(box('tecla',(.066,.07,.03),(-.87+i*.084,-.36+j*.092,1.092+j*.0148),steel,K,.008,rot=(.16,0,0),seg=1))
for i in range(6):
    for j in range(3): parts.append(cyl('mando',.030,.05,(.36+i*.105,-.35+j*.12,1.10+j*.02),rng.choice([steel,steel,led2,ledy,led]),K,(.16,0,0),.006,n=14))
for x in(-.60,.60): parts+=[box('monitor',(1.10,.16,.86),(x,.34,1.58),black,K,.03,rot=(-.14,0,0)),box('pantalla',(.95,.02,.70),(x,.255,1.59),scr,K,.01,rot=(-.14,0,0))]
for x in(-.8,-.1,.6): parts.append(box('rejilla',(.5,.03,.5),(x,-.50,.45),steel,K,.01))
room+=parts
# generador y cajas a la derecha
G=add('generador',None); G.location=(3.95,.9,0); G.rotation_euler=(0,0,-.48); parts=[box('cuerpo',(2.0,1.5,1.55),(0,0,.80),black,G,.04),box('tapa',(2.1,1.6,.12),(0,0,1.62),steel,G,.02),box('panel',(.8,.04,.7),(-.45,-.77,1.0),steel,G,.015)]+[box('lama',(.72,.05,.045),(.55,-.77,.45+i*.11),steel,G,.01,rot=(.5,0,0)) for i in range(9)]+[cyl('led',.030,.03,(-.65+i*.16,-.80,1.22),[led,ledy,led2][i],G,(math.pi/2,0,0),.004) for i in range(3)]+[cyl('aguja',.10,.04,(-.6+i*.27,-.80,.93),steel,G,(math.pi/2,0,0),.01) for i in range(2)]
room+=parts; crate=worn('caja',(.075,.105,.12),(.02,.02,.022),(.32,.42,.46),.65,.2,0,3,.25,.6)
for (x,y,z,sx,sy,sz,a) in((3.3,3.9,.45,1.1,1.0,.9,.3),(4.4,3.6,.6,1.2,1.1,1.2,-.2),(3.7,3.8,1.2,.8,.7,.6,.7),(-4.3,3.9,.55,1.3,1.1,1.1,.25),(-3.2,4.4,.35,.9,.8,.7,-.4),(-4.9,-2.0,.45,1.3,1.2,.9,.35),(4.9,-1.9,.40,1.3,1.1,.8,-.3),(4.75,-1.9,1.08,.8,.8,.55,.2),(-5.0,-1.9,1.2,.85,.7,.6,-.2)):
    C0=add('caja',None); C0.location=(x,y,z); C0.rotation_euler=(0,0,a); room.append(box('caja',(sx,sy,sz),(0,0,0),crate,C0,.03)); room+= [box('fleje',(.09,sy+.03,sz+.03),(q*sx*.32,0,0),steel,C0,.01) for q in(-1,1)]
for i in range(90):
    a=rng.uniform(0,6.28); r=rng.uniform(2.3,6); x,y=math.cos(a)*r,math.sin(a)*r+1; 
    if abs(x)<5.5 and y<7.2: q=rng.uniform(.03,.14); R(B.rock((x,y,q*.2),(0,0,1),q,crate,None,rng,.6))
for i in range(7): a=rng.uniform(0,6.28); r=rng.uniform(2.6,4.5); R(box('plancha',(rng.uniform(.3,.8),rng.uniform(.2,.5),.025),(math.cos(a)*r,math.sin(a)*r+1.2,.03),rng.choice([steel,rust]),None,.006,rot=(rng.uniform(-.05,.05),.03,a)))
# niebla
v=N('niebla'); v.t.nodes.remove(v.out); v.out=v.n('OutputMaterial'); vs=v.n('VolumePrincipled'); vs.inputs['Color'].default_value=(.35,.72,.92,1); vs.inputs['Density'].default_value=.020; vs.inputs['Anisotropy'].default_value=.35; v.l(vs.outputs[0],v.out.inputs['Volume'])
nz=v.math('ADD',v.math('MULTIPLY',v.noise(.35,4,.6,v.n('NewGeometry').outputs['Position']),.030),.003); v.l(nz,vs.inputs['Density']); fog=add('niebla',mesh(box_bm((12.4,15),(12.4,15),9.5,0)),v.m); fog.location=(0,1.,.02); room.append(fog)
# personajes
hm=H.mats(); he=H.hero(hm,H.pose(0,0),voxel=.0075); bm=B.mats(.30); be=B.brute(bm,0,0,True,.012); be.scale=(2.75,)*3; be.location=(0,3.5,0); be.rotation_euler=(0,0,math.pi)
def kids(o): r=[o]; [r.extend(kids(c)) for c in o.children]; return r
hk,bk=kids(he),kids(be)
# luces
area((.0,6.2,9.2),(0,3.2,0),1.1,330,(.40,.80,1.)); warm=area((-3.8,-3.6,6.4),(0,0,1.1),.55,430,(1.,.88,.70)); area((4.8,3.6,5.2),(0,2.2,2.4),.9,120,(.14,.66,1.)); area((-5.,4.2,4.8),(0,3.,2.6),.9,75,(.12,.55,1.))
f1=area((0,.15,.10),(0,.15,3),1.9,48,(.08,.80,1.)); f2=area((0,1.5,1.2),(0,3.6,3.4),.7,9,(.12,.80,1.)); area((0,-7,6),(0,2,1),5,34,(.16,.42,.7))
for r_ in(1.0,1.7,2.5): 
    t=tube('anillo',[(r_*math.cos(a),r_*math.sin(a),.05) for a in(0,math.pi/2,math.pi,1.5*math.pi)],.012,glow('an',(.12,.85,1.),3.2/r_),cyclic=True); t.visible_camera=False; t.visible_glossy=False; room.append(t)
lc=D.collections.new('lc'); [lc.objects.link(o) for o in hk if o.type!='EMPTY']; warm.light_linking.receiver_collection=lc; warm2=area((3.0,-4.6,2.4),(0,0,1.),1.2,60,(.55,.85,1.)); warm2.light_linking.receiver_collection=lc
rm=D.collections.new("rm"); [rm.objects.link(o) for o in room+bk if o.type!="EMPTY"]; f1.light_linking.receiver_collection=rm
CAM=(0,-8.4,2.65); camera(CAM,(0,0,1.44),lens=34.5); C.scene.camera.data.sensor_width=36
from bpy_extras.object_utils import world_to_camera_view as w2c
C.view_layer.update(); ey=[be.matrix_world@V((x,1.337,0)) for x in(0,)]
for nm,p in(('pies',V((0,0,0))),('pecho',V((0,0,1.0))),('coronilla',V((0,0,1.85))),('ojoI',None),('ojoD',None),('puas',V((0,3.5,4.9)))):
    if p is None: o=[k for k in bk if k.name.startswith('ojo')]; p=o[0 if nm=='ojoI' else 1].matrix_world.translation
    q=w2c(C.scene,C.scene.camera,p); print('OK',nm,round(q.x,4),round(q.y,4))
for l in C.scene.objects:
    if l.type=='LIGHT': l.visible_glossy=False; l.visible_camera=False
hl=area((0,.4,2.3),(0,3.9,3.75),.6,26,(.35,.85,1.)); hl.visible_glossy=False; lb=D.collections.new('lb'); [lb.objects.link(o) for o in bk if o.type!='EMPTY']; hl.light_linking.receiver_collection=lb
def vis(objs,on): 
    for o in objs: o.visible_camera=on
if 'c' in layers: render(out+'_comp.png')
if 's' in layers: vis(hk+bk,False); C.scene.camera.data.lens=34.5/1.4; render(out+'_sala.png'); C.scene.camera.data.lens=34.5; vis(hk+bk,True)
if 'p' in layers:
    s.render.film_transparent=True; s.render.image_settings.color_mode='RGBA'; vis(room,False); s.render.use_border=True; s.render.use_crop_to_border=True
    for nm,on,off,f,(x0,y0,x1,y1) in(('criatura',bk,hk,1.6,(.27,.40,.73,.86)),('explorador',hk,bk,2.6,(.42,.315,.58,.565))):
        n=int(size*f/8)*8; s.render.resolution_x=s.render.resolution_y=n; w=round((x1-x0)*n/4)*4; h=round((y1-y0)*n/4)*4; px=round(x0*n); py=round(y0*n); s.render.border_min_x=px/n; s.render.border_min_y=py/n; s.render.border_max_x=(px+w)/n; s.render.border_max_y=(py+h)/n
        vis(on,True); vis(off,False); render(out+'_'+nm+'.png'); print('OK',nm,px/n,py/n,(px+w)/n,(py+h)/n)
