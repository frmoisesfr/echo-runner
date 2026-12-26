from lib import *
import beasts as B
out=sys.argv[-1]; import os; os.makedirs(out,exist_ok=True); rng=random.Random(8)
def start(w=1.125,h=1.125,px=576):
    s=reset(64,(px,round(px*h/w)),False); s.view_settings.view_transform='Standard'; s.view_settings.look='None'; s.cycles.max_bounces=3; world((1,1,1),.16); return s
def mats():
    conc=worn('hormigon',(.30,.31,.32),(.05,.05,.05),(.62,.63,.64),.7,0,0,5,.7,.7,.9); steel=worn('chapa',(.26,.27,.28),(.17,.075,.02),(.70,.71,.72),.5,.0,.1,4,.25,.8,.95); rust=worn('oxido',(.26,.115,.045),(.05,.02,.01),(.45,.25,.12),.75,0,0,8,.5); black=worn('negro',(.030,.031,.033),(.008,.008,.008),(.16,.16,.17),.5,0,.1,6,.2); yel=worn('pintura',(.50,.31,.03),(.07,.045,.02),(.45,.45,.45),.6,0,0,7,.3,.9,1.); return conc,steel,rust,black,yel
def slab(sz,loc,mat,bev=.018,disp=.010,rot=(0,0,0),seed=0):
    o=box('losa',sz,loc,mat,None,bev,rot=rot); o.modifiers.clear(); r=o.modifiers.new('r','REMESH'); r.mode='VOXEL'; r.voxel_size=.007; r.use_smooth_shade=True
    for sc,st in((.16,disp*2.2),(.035,disp)): t=D.textures.new('t','CLOUDS'); t.noise_scale=sc; t.noise_depth=4; d=o.modifiers.new('d','DISPLACE'); d.texture=t; d.strength=st; d.mid_level=.5; d.texture_coords='GLOBAL'
    return o
def top(n,w=1.125,h=1.125): camera((0,0,5),(0,0,0),ortho=max(w,h)); C.scene.camera.rotation_euler=(0,0,0); area((-2.4,2.6,2.3),(0,0,0),.7,170,(1,1,1)); area((2.5,-1.,2.),(0,0,0),2,26,(1,1,1)); render(f'{out}/{n}.png')
def crack(pts,w=.012,z=.0):
    """hendidura: cinta negra quebrada sobre la losa"""
    bm=bmesh.new(); L=[]
    for i,(x,y) in enumerate(pts): t=i/(len(pts)-1); q=w*(.35+math.sin(t*math.pi))*rng.uniform(.6,1.4); L.append((bm.verts.new((x-q*.5,y-q*.5,z)),bm.verts.new((x+q*.5,y+q*.5,z))))
    for a,b in zip(L,L[1:]): bm.faces.new((a[0],a[1],b[1],b[0]))
    return add('grieta',mesh(bm),glow('g',(0,0,0),0))
def wander(a,b,n=16,j=.05): return [(a[0]+(b[0]-a[0])*i/n+(rng.uniform(-j,j) if 0<i<n else 0),a[1]+(b[1]-a[1])*i/n+(rng.uniform(-j,j) if 0<i<n else 0)) for i in range(n+1)]
# suelos
for v in range(4):
    start(); conc,steel,rust,black,yel=mats(); box('fondo',(3,3,.05),(0,0,-.20),black)
    if v==1:
        for a,b,c,d in((0,.44,.985,.105),(0,-.44,.985,.105),(.44,0,.105,.80),(-.44,0,.105,.80)): slab((c,d,.10),(a,b,-.05),steel,.012,.004)
        for i in range(13): box('barra',(.024,.80,.055),(-.36+i*.06,0,-.035),steel,None,.006)
        for y in(-.2,.2): box('trav',(.80,.020,.035),(0,y,-.055),steel,None,.005)
        for x,r,m in((-.18,.07,rust),(.12,.05,steel),(.25,.035,rust)): cyl('tubo',r,1,(x,0,-.13),m,None,(math.pi/2,0,0))
        for x in(-.44,.44):
            for y in(-.44,.44): cyl('perno',.026,.03,(x,y,.008),rust,bev=.008,n=6)
    elif v==2:
        for (x,y,w,h,z,r) in((-.25,.25,.475,.475,0,.004),(.25,.27,.475,.44,-.018,-.03),(-.27,-.25,.44,.475,-.022,.035),(.25,-.25,.475,.475,.0,0)): slab((w,h,.12),(x,y,-.06+z),conc,.016,.012,(rng.uniform(-.03,.03),rng.uniform(-.03,.03),r))
        crack(wander((-.5,.02),(.02,.5)),.022,.006); crack(wander((.02,-.05),(.5,-.38)),.018,.008); crack(wander((-.4,-.45),(-.05,-.1)),.014,.004)
        for i in range(16): B.rock((rng.uniform(-.12,.2),rng.uniform(-.2,.2),.005),(0,0,1),rng.uniform(.010,.032),conc,None,rng,.7)
    elif v==3:
        slab((.985,.985,.12),(0,0,-.06),conc,.016,.012)
        for i in range(26): a=rng.gauss(0,.17); b=rng.gauss(0,.15); B.rock((.12+a,-.08+b,.008),(0,0,1),rng.uniform(.012,.062)*(1-abs(a)),conc,None,rng,.7)
        box('plancha',(.30,.17,.016),(-.25,.22,.014),rust,None,.004,rot=(.03,.03,.5)); tube('cable',[(-.42,-.36,.02),(-.2,-.22,.03),(.0,-.38,.02),(.3,-.30,.03),(.42,-.40,.02)],.013,black); crack(wander((.5,.3),(.05,.12)),.014,.004)
    else:
        slab((.985,.985,.12),(0,0,-.06),conc,.018,.011); crack(wander((-.49,-.2),(-.05,-.42)),.010,.004)
        for x in(-.42,.42):
            for y in(-.42,.42): cyl('perno',.018,.012,(x,y,.004),steel,bev=.004,n=20)
    top(f'suelo{v}')
# tapa de muro: placas de chapa y conductos; periódica (se dibuja con vecinos)
start(); conc,steel,rust,black,yel=mats(); st=rng.getstate()
for i in(-1,0,1):
    for j in(-1,0,1):
        for x,y,w,h,z in((-.25,.25,.485,.485,0),(.25,.25,.485,.485,.010),(0,-.25,.985,.485,-.004)): slab((w,h,.10),(i+x,j+y,-.05+z),steel if (x!=0) else conc,.014,.006)
        for x,y in((-.44,.44),(-.06,.44),(-.44,.06),(-.06,.06),(.44,.44),(.06,.44),(.44,.06),(.06,.06)): cyl('perno',.014,.018,(i+x,j+y,.012),rust,bev=.004,n=6)
        box('trampilla',(.26,.26,.03),(i+.25,j+.25,.020),steel,None,.010); 
        for k in range(5): box('lama',(.20,.022,.02),(i+.25,j+.17+k*.04,.040),black,None,.004,rot=(.4,0,0))
top('tapa')
# consola: pantallas y teclado
start(); conc,steel,rust,black,yel=mats(); slab((.96,.60,.10),(0,.17,-.05),steel,.02,.004)
for x,w in((-.18,.36),(.19,.30)): box('marco',(w,.27,.06),(x,.265,.02),black,None,.016); box('pantalla',(w-.05,.215,.02),(x,.265,.045),black,None,.01)
box('tecl',(.80,.13,.03),(0,.045,.01),black,None,.01)
for i in range(16):
    for j in range(3): box('t',(.036,.028,.02),(-.36+i*.048,.008+j*.037,.032),rng.choice([steel,steel,steel,steel,steel,yel,rust]),None,.006,seg=1)
top('consola')
# frente de muro: chapa con tuberías, rejilla, cuadro y franja de peligro; mide 1 x 0.40
start(1.125,.40,1152); conc,steel,rust,black,yel=mats()
F=lambda x,z,y=0.:(x,z,y)
for i in(-1,0,1):
    for x,w in((-.25,.488),(.25,.488)): slab((w,.392,.08),(i+x,.0,-.04),steel,.012,.005)
    box('zocalo',(.995,.065,.05),(i,-.165,.02),conc,None,.012); 
    for k in range(7): box('franja',(.045,.030,.012),(i-.45+k*.075,.172,.004),yel,None,.002,rot=(0,0,0)) 
    for y,r,m in((.060,.036,rust),(-.030,.024,steel)): cyl('tubo',r,.50,(i-.25,y,.045),m,None,(0,math.pi/2,0)); [cyl('brida',r*1.4,.026,(i-.25+q,y,.045),steel,None,(0,math.pi/2,0),.006) for q in(-.20,.0,.20)]
    box('rejilla',(.25,.20,.03),(i+.17,.035,.012),black,None,.010)
    for k in range(6): box('lama',(.215,.020,.022),(i+.17,-.040+k*.030,.034),steel,None,.004,rot=(.55,0,0))
    box('cuadro',(.105,.15,.06),(i+.40,.04,.03),steel,None,.012); cyl('aguja',.026,.02,(i+.40,.075,.065),black,None,(0,0,0),.004); box('palanca',(.014,.05,.03),(i+.40,.0,.07),yel,None,.004)
    for x in(-.485,.015): 
        for y in(-.10,.17): cyl('perno',.010,.016,(i+x,y,.012),rust,bev=.003,n=6)
top('frente',1.125,.40); print('OK')
