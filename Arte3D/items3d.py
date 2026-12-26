from lib import *
import os; out=sys.argv[-1]; os.makedirs(out,exist_ok=True); rng=random.Random(4); G=lambda v:(v,v,v)
def go(name,build,flat=False):
    s=reset(96,(512,512),True); s.view_settings.view_transform='Standard'; s.view_settings.look='None'; P=math.radians(42)
    m=dict(metal=worn('m',G(.42),G(.05),G(.9),.4,.0,.3,8,.1),dark=worn('d',G(.09),G(.01),G(.35),.5,0,.2,8),lite=worn('l',G(.75),G(.2),G(1.),.3,0,.3,8),red=glow('r',(1.,0,0),1.6),redlo=glow('r2',(1.,0,0),.7)); n=N('cristal'); f=n.n('LayerWeight').outputs['Facing']; m['gem']=n.bsdf(G(.55),.08,0,1.,emit=(1.,0,0),ek=n.math('MULTIPLY',n.ramp(f,(.25,(0,0,0)),(.95,(1,1,1))),.8))
    world((0,1,0),.10); area((-3.2,-3.4 if not flat else 2.5,6.2),(0,0,.3),.8,520,(0,1.,0)); area((3.0,4.2,3.6),(0,0,.4),1.2,(60 if flat else 210),(1.,.06,0)); area((-3,2,1.5),(0,0,.3),1,(15 if flat else 60),(1.,0,0))
    if flat: camera((0,0,8),(0,0,0),ortho=1.); C.scene.camera.rotation_euler=(0,0,0)
    else: camera((0,-10*math.cos(P),10*math.sin(P)),(0,0,0),ortho=1.)
    build(m); render(f'{out}/{name}.png')
def shard(m):   # cristal facetado sobre su base
    bm=bmesh.new(); n=6; up=.36; lo=-.30; r=.165; R=[bm.verts.new((r*math.cos(a)*(1.0 if i%2 else .86),r*math.sin(a),.10+.03*(i%2))) for i,a in enumerate([k*2*math.pi/n+.3 for k in range(n)])]; Q=[bm.verts.new((v.co.x*.72,v.co.y*.72,-.16)) for v in R]; t=bm.verts.new((.02,0,up)); b=bm.verts.new((0,0,lo))
    for i in range(n): j=(i+1)%n; bm.faces.new((R[i],R[j],t)); bm.faces.new((Q[i],Q[j],R[j],R[i])); bm.faces.new((b,Q[j],Q[i]))
    bmesh.ops.bevel(bm,geom=bm.edges[:],offset=.008,segments=1,affect='EDGES'); add('c',mesh(bm,smooth=False),m['gem'])
def decoy(m):
    cyl('b',.17,.07,(0,0,.0),m['dark'],bev=.02); cyl('c',.13,.10,(0,0,.06),m['metal'],bev=.02); ball('d',.085,(0,0,.12),m['red']); [cyl('p',.018,.13,(.145*math.cos(a),.145*math.sin(a),.05),m['lite'],bev=.006) for a in(.5,1.55,2.6,3.65,4.7,5.75)]; tube('ant',[(.10,.02,.1),(.13,.02,.22),(.17,.02,.32)],.010,m['metal']); ball('pt',.022,(.17,.02,.33),m['red'])
def glass(m):
    for i in range(30):
        a=rng.uniform(0,6.28); q=rng.uniform(.0,.36)**.9; bm=bmesh.new(); k=rng.choice([3,3,4]); z=rng.uniform(.025,.075); vs=[bm.verts.new((z*rng.uniform(.6,1.4)*math.cos(t*6.283/k),z*rng.uniform(.6,1.5)*math.sin(t*6.283/k),0)) for t in range(k)]; f=bm.faces.new(vs); e=bmesh.ops.extrude_face_region(bm,geom=[f]); bmesh.ops.translate(bm,verts=[v for v in e['geom'] if isinstance(v,bmesh.types.BMVert)],vec=(0,0,.012)); o=add('v',mesh(bm,smooth=False),m['gem']); o.location=(math.cos(a)*q,math.sin(a)*q,.02); o.rotation_euler=(rng.uniform(-.7,.7),rng.uniform(-.7,.7),rng.uniform(0,6))
def rbase(m):
    cyl('b',.36,.10,(0,0,0),m['dark'],bev=.03,n=64); cyl('b2',.29,.10,(0,0,.05),m['metal'],bev=.02,n=64); cyl('hueco',.20,.02,(0,0,.105),m['dark'],bev=.004,n=64); t=tube('a',[(.245*math.cos(a),.245*math.sin(a),.105) for a in(0,math.pi/2,math.pi,1.5*math.pi)],.011,m['red'],cyclic=True)
    for i in range(8): a=i*math.pi/4+.39; box('g',(.09,.05,.10),(.32*math.cos(a),.32*math.sin(a),.05),m['metal'],None,.012,rot=(0,0,a)); cyl('t',.012,.02,(.345*math.cos(a),.345*math.sin(a),.105),m['lite'],bev=.004,n=6)
def rcore(m): ball('n',.10,(0,0,.02),m['lite']); ball('n2',.055,(0,0,.10),m['red']); [tube('a',[(.13*math.cos(a),.13*math.sin(a)*math.cos(t),.02+.13*math.sin(a)*math.sin(t)) for a in(0,math.pi/2,math.pi,1.5*math.pi)],.010,m['metal'],cyclic=True) for t in(.5,-.7)]
def sbase(m):
    box('b',(.86,.86,.08),(0,0,-.04),m['dark'],None,.02); box('m',(.78,.78,.03),(0,0,.0),m['metal'],None,.012)
    for x in(-.24,0,.24):
        for y in(-.24,0,.24): cyl('h',.075,.02,(x,y,.012),m['dark'],bev=.004); tube('a',[(x+.075*math.cos(a),y+.075*math.sin(a),.022) for a in(0,math.pi/2,math.pi,1.5*math.pi)],.008,m['redlo'],cyclic=True)
    for x in(-.39,.39):
        for y in(-.39,.39): cyl('t',.022,.02,(x,y,.015),m['lite'],bev=.006,n=6)
def sblades(m):
    for x in(-.24,0,.24):
        for y in(-.24,0,.24): cyl('p',.050,.18,(x,y*.74,.09),m['lite'],r2=.002,bev=0,n=6)
def door(m):
    box('b',(.94,.22,.20),(0,0,.05),m['dark'],None,.03); box('b2',(.88,.16,.24),(0,0,.05),m['metal'],None,.02)
    for i in range(5): box('f',(.055,.02,.20),(-.30+i*.15,-.085,.05),m['red'] if i%2==0 else m['dark'],None,.006,rot=(0,.45,0))
    for x in(-.44,.44): box('t',(.09,.27,.29),(x,0,.05),m['dark'],None,.02); cyl('l',.022,.02,(x,-.14,.10),m['red'],None,(math.pi/2,0,0),.004)
def portal(m):
    n=12
    for i in range(n): a=i*2*math.pi/n; box('s',(.105,.185,.10),(.405*math.cos(a),.405*math.sin(a),0),m['metal'] if i%2 else m['dark'],None,.018,rot=(0,0,a)); box('l',(.018,.11,.02),(.375*math.cos(a),.375*math.sin(a),.055),m['red'],None,.004,rot=(0,0,a)); cyl('p',.014,.02,(.435*math.cos(a+.17),.435*math.sin(a+.17),.052),m['lite'],bev=.004,n=6)
    tube('in',[(.335*math.cos(a),.335*math.sin(a),.01) for a in(0,math.pi/2,math.pi,1.5*math.pi)],.014,m['red'],cyclic=True)
for n,f,fl in(('Shard',shard,0),('Decoy',decoy,0),('Glass',glass,0),('Resonator_Base',rbase,0),('Resonator_Core',rcore,0),('Spikes_Base',sbase,1),('Spikes_Blades',sblades,0),('Door_Bar',door,0),('Portal_Ring',portal,1)): go(n,f,bool(fl))
print('OK')
