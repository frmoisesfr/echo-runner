from lib import *
import hero as H
o=sys.argv[-1]; s=reset(200,(1200,1200),True); s.view_settings.look='AgX - High Contrast'; s.view_settings.exposure=.25; world((.08,.20,.34),.6); m=H.mats(); r=H.hero(m,H.pose(0,0),voxel=.006); r.rotation_euler=(0,0,math.radians(180+24))
area((-2.6,-3.4,4.2),(0,0,1.4),1.0,420,(1.,.95,.84)); area((2.6,2.6,2.8),(0,0,1.4),1.,520,(.10,.75,1.)); area((-3,2.2,1.8),(0,0,1.3),1.,260,(.10,.65,1.)); area((1.5,-4,.6),(0,0,1.3),1.5,60,(.45,.8,1.))
camera((0,-7,2.35),(0,0,1.30),lens=50); C.scene.camera.data.lens=150; render(o+'_busto.png')
def kids(x): q=[x]; [q.extend(kids(c)) for c in x.children]; return q
for k in kids(r):
    if k.type!='EMPTY': k.hide_render=True
for k in kids(next(c for c in r.children if c.name.startswith('casco'))): k.hide_render=False
camera((0,-7,2.2),(0,0,1.565),lens=290); render(o+'_casco.png'); print('OK')
