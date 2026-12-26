import bpy,bmesh,math,random,sys
from mathutils import Vector as V,Matrix as M,Euler,noise
D=bpy.data; C=bpy.context
def reset(samples=96,res=(800,800),transparent=True):
    bpy.ops.wm.read_factory_settings(use_empty=True); p=C.preferences.addons['cycles'].preferences if 'cycles' in C.preferences.addons else None
    if p is None: bpy.ops.preferences.addon_enable(module='cycles'); p=C.preferences.addons['cycles'].preferences
    p.compute_device_type='METAL'; p.get_devices()
    for d in p.devices: d.use=d.type=='METAL'
    s=C.scene; s.render.engine='CYCLES'; s.cycles.device='GPU'; s.cycles.samples=samples; s.cycles.use_denoising=True; s.cycles.denoiser='OPENIMAGEDENOISE'; s.cycles.max_bounces=6; s.cycles.use_adaptive_sampling=True
    s.render.resolution_x,s.render.resolution_y=res; s.render.film_transparent=transparent; s.render.image_settings.file_format='PNG'; s.render.image_settings.color_mode='RGBA' if transparent else 'RGB'; s.render.use_persistent_data=True
    s.view_settings.view_transform='AgX'; 
    try: s.view_settings.look='AgX - Medium High Contrast'
    except Exception: pass
    w=D.worlds.new('w'); s.world=w; w.use_nodes=True; return s
def world(c,k): b=C.scene.world.node_tree.nodes['Background'] if 'Background' in C.scene.world.node_tree.nodes else C.scene.world.node_tree.nodes.new('ShaderNodeBackground'); b.inputs[0].default_value=(*c,1); b.inputs[1].default_value=k; o=next((n for n in C.scene.world.node_tree.nodes if n.type=='OUTPUT_WORLD'),None) or C.scene.world.node_tree.nodes.new('ShaderNodeOutputWorld'); C.scene.world.node_tree.links.new(b.outputs[0],o.inputs[0])
def add(name,me,mat=None,parent=None):
    o=D.objects.new(name,me); C.scene.collection.objects.link(o)
    if mat: o.data.materials.append(mat)
    if parent: o.parent=parent
    return o
def area(loc,at,size,power,col,parent=None,shape='DISK'):
    l=D.lights.new('l','AREA'); l.shape=shape; l.size=size; l.energy=power; l.color=col; o=add('luz',l,parent=parent); o.location=loc; o.rotation_euler=(V(at)-V(loc)).to_track_quat('-Z','Y').to_euler(); return o
def camera(loc,at,ortho=None,lens=50):
    c=D.cameras.new('c'); o=add('cam',c); o.location=loc; o.rotation_euler=(V(at)-V(loc)).to_track_quat('-Z','Y').to_euler()
    if ortho: c.type='ORTHO'; c.ortho_scale=ortho
    else: c.lens=lens
    C.scene.camera=o; return o
def render(path): C.scene.render.filepath=path; bpy.ops.render.render(write_still=True)
# ---------- mallas
def box_bm(size0,size1,h,bev=.03,seg=3):
    """tronco de caja de z=0 a z=h con cantos redondeados"""
    bm=bmesh.new(); a,b=size0,size1; vs=[bm.verts.new((x*s[0]/2,y*s[1]/2,z)) for z,s in((0,a),(h,b)) for x,y in((-1,-1),(1,-1),(1,1),(-1,1))]
    for f in((3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)): bm.faces.new([vs[i] for i in f])
    if bev>0: bmesh.ops.bevel(bm,geom=bm.edges[:]+bm.verts[:],offset=bev,segments=seg,profile=.6,affect='EDGES',clamp_overlap=True)
    return bm
def mesh(bm,name='m',smooth=True):
    me=D.meshes.new(name); bm.normal_update(); bm.to_mesh(me); bm.free()
    if smooth: me.polygons.foreach_set('use_smooth',[True]*len(me.polygons))
    return me
def box(name,size,loc,mat,parent=None,bev=.02,top=None,rot=(0,0,0),seg=3):
    bm=box_bm(size[:2],top or size[:2],size[2],bev,seg); bmesh.ops.translate(bm,verts=bm.verts,vec=(0,0,-size[2]/2)); o=add(name,mesh(bm,name),mat,parent); o.location=loc; o.rotation_euler=rot; m=o.modifiers.new('n','WEIGHTED_NORMAL'); return o
def cyl(name,r,h,loc,mat,parent=None,rot=(0,0,0),bev=.012,r2=None,n=40):
    bm=bmesh.new(); bmesh.ops.create_cone(bm,cap_ends=True,segments=n,radius1=r,radius2=r if r2 is None else r2,depth=h)
    if bev: bmesh.ops.bevel(bm,geom=[e for e in bm.edges if len(e.link_faces)==2 and e.calc_face_angle(0)>.6],offset=bev,segments=4,profile=.6,affect='EDGES')
    o=add(name,mesh(bm,name),mat,parent); o.location=loc; o.rotation_euler=rot; o.modifiers.new('n','WEIGHTED_NORMAL'); return o
def ball(name,r,loc,mat,parent=None,scale=(1,1,1)):
    bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=32,v_segments=18,radius=r); o=add(name,mesh(bm,name),mat,parent); o.location=loc; o.scale=scale; return o
def tube(name,pts,r,mat,parent=None,cyclic=False):
    c=D.curves.new(name,'CURVE'); c.dimensions='3D'; c.bevel_depth=r; c.bevel_resolution=6; c.resolution_u=14; s=c.splines.new('BEZIER'); s.bezier_points.add(len(pts)-1); s.use_cyclic_u=cyclic
    for b,p in zip(s.bezier_points,pts): b.co=p; b.handle_left_type=b.handle_right_type='AUTO'
    return add(name,c,mat,parent)
# ---------- materiales
class N:
    def __init__(s,name):
        s.m=D.materials.new(name); s.m.use_nodes=True; s.t=s.m.node_tree; s.t.nodes.clear(); s.out=s.n('OutputMaterial')
    def n(s,k,**kw):
        n=s.t.nodes.new('ShaderNode'+k); 
        for a,v in kw.items(): setattr(n,a,v)
        return n
    def l(s,a,b): s.t.links.new(a,b)
    def noise(s,scale,detail=5,rough=.55,vec=None,coord='Object'):
        n=s.n('TexNoise'); n.inputs['Scale'].default_value=scale; n.inputs['Detail'].default_value=detail; n.inputs['Roughness'].default_value=rough
        if vec is None: vec=s.n('TexCoord').outputs[coord]
        s.l(vec,n.inputs['Vector']); return n.outputs[0]
    def ramp(s,f,*st):
        r=s.n('ValToRGB'); e=r.color_ramp.elements
        while len(e)<len(st): e.new(.5)
        for q,(p,c) in zip(e,st): q.position=p; q.color=(*c,1) if len(c)==3 else c
        s.l(f,r.inputs[0]); return r.outputs[0]
    def mix(s,f,a,b,mode='MIX'):
        m=s.n('MixRGB',blend_type=mode)
        for i,v in enumerate((f,a,b)):
            if hasattr(v,'links') or hasattr(v,'is_output'): s.l(v,m.inputs[i])
            elif i==0: m.inputs[0].default_value=v
            else: m.inputs[i].default_value=(*v,1)
        return m.outputs[0]
    def math(s,op,a,b=0.):
        m=s.n('Math',operation=op); 
        for i,v in enumerate((a,b)):
            if hasattr(v,'is_output'): s.l(v,m.inputs[i])
            else: m.inputs[i].default_value=v
        return m.outputs[0]
    def ao(s,dist=.12): a=s.n('AmbientOcclusion'); a.inputs['Distance'].default_value=dist; a.samples=8; return a.outputs['AO']
    def edge(s): return s.n('NewGeometry').outputs['Pointiness']
    def bsdf(s,col,rough=.5,metal=0.,coat=0.,bump=None,bumpk=.3,emit=None,ek=0.,sheen=0.,sub=0.,subr=(.2,.5,1.)):
        b=s.n('BsdfPrincipled')
        def put(k,v):
            if hasattr(v,'is_output'): s.l(v,b.inputs[k])
            else: b.inputs[k].default_value=(*v,1) if isinstance(v,tuple) else v
        put('Base Color',col); put('Roughness',rough); put('Metallic',metal); put('Coat Weight',coat); b.inputs['Coat Roughness'].default_value=.18; put('Sheen Weight',sheen)
        if sub: put('Subsurface Weight',sub); b.inputs['Subsurface Radius'].default_value=subr; b.inputs['Subsurface Scale'].default_value=.05
        if emit is not None: put('Emission Color',emit); put('Emission Strength',ek)
        if bump is not None: bm=s.n('Bump'); bm.inputs['Strength'].default_value=bumpk; bm.inputs['Distance'].default_value=.02; s.l(bump,bm.inputs['Height']); s.l(bm.outputs[0],b.inputs['Normal'])
        s.l(b.outputs[0],s.out.inputs[0]); s.b=b; return s.m
def worn(name,base,dark,light,rough=.5,metal=0.,coat=0.,scale=6,bumpk=.15,edge=.55,dirt=.75,sheen=0.):
    n=N(name); a=n.noise(scale,6,.6); c=n.mix(n.ramp(a,(.35,(0,0,0)),(.68,(1,1,1))),tuple(x*.86 for x in base),base)
    d=n.ramp(n.ao(.10),(.25,(1,1,1)),(.85,(0,0,0))); g=n.ramp(n.noise(scale*2.3,8,.7),(.35,(.35,.35,.35)),(.65,(1,1,1))); c=n.mix(n.math('MULTIPLY',n.math('MULTIPLY',d,g),dirt),c,dark)
    e=n.ramp(n.edge(),(.52,(0,0,0)),(.60,(1,1,1))); c=n.mix(n.math('MULTIPLY',e,edge),c,light)
    r=n.math('ADD',n.math('MULTIPLY',n.noise(scale*3,5),.35),rough-.17); return n.bsdf(c,r,metal,coat,n.noise(scale*7,6,.65),bumpk,sheen=sheen)
def glow(name,col,k): return N(name).bsdf((0.,0.,0.),.4,emit=col,ek=k)
