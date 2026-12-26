from lib import *
import hero as H, beasts as B, os
which,out=sys.argv[-2],sys.argv[-1]; test=os.environ.get('TEST'); os.makedirs(out,exist_ok=True)
hero=which=='hero'; s=reset(40,(512,512),True); s.cycles.max_bounces=4; P=math.radians(42)
c=camera((0,-10*math.cos(P),10*math.sin(P)),(0,0,0),ortho=2.6); c.data.shift_y=.20
if hero:
    s.view_settings.look='AgX - High Contrast'; s.view_settings.exposure=-.12; m=H.mats(); world((.08,.20,.34),.55)
    area((-3.2,-3.4,6.2),(0,0,.9),1.0,760,(1.,.95,.84)); area((3.0,4.2,3.4),(0,0,1.),1.2,620,(.12,.75,1.)); area((-4.2,2.2,1.6),(0,0,.9),1.2,170,(.10,.60,1.)); area((2.,-5,1.),(0,0,.9),2,70,(.45,.75,1.))
else:
    s.view_settings.view_transform='Standard'; s.view_settings.look='None'
    # verde = luz general, rojo = contraluz y grietas: el shader del eco los usa como capas
    m=B.mats(0); G=lambda v:(v,v,v)
    m=dict(skin=B.skin('piel',G(.20),G(.46),(1.,0,0),.85),crust=B.skin('costra',G(.38),G(.72)),horn=worn('cuerno',G(.62),G(.10),G(.95),.42,0,.15,9,.3),dark=worn('boca',G(.01),G(0),G(.04),.4),eye=m['eye'],tooth=worn('diente',G(.85),G(.15),G(1.),.35))
    world((0,1,0),.055); area((-3.2,-3.4,6.2),(0,0,.9),.8,620,(0,1.,0)); area((2.5,-4,1.5),(0,0,.8),2,45,(0,1.,0)); area((3.0,4.2,3.6),(0,0,1.),1.2,700,(1.,.12,0)); area((-4.0,3.,2.2),(0,0,.9),1.2,380,(1.,.10,0))
fn=dict(brute=B.brute,sentinel=B.sentinel,hunter=B.hunter)
def wipe():
    for o in [o for o in D.objects if o.type not in('LIGHT','CAMERA')]: D.objects.remove(o)
    for q in list(D.meshes): 
        if not q.users: D.meshes.remove(q)
    for q in list(D.curves):
        if not q.users: D.curves.remove(q)
for i in ((0,3) if test else range(9)):
    ph=(i-1)*2*math.pi/8; k=1. if i else 0.
    r=H.hero(m,H.pose(ph if i else 0,k),voxel=.012) if hero else fn[which.split('_')[0]](m,ph if i else 0,k,eyes=False,voxel=.018)
    for d in ((0,1,3,4) if test else range(8)): r.rotation_euler=(0,0,d*math.pi/4); render(f'{out}/{which}_{d}_{i}.png')
    if i==0 and not hero: print('OK ojos',which,list(r['ojos']))
    wipe()
print('OK fin')
