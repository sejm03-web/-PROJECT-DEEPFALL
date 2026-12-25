"""The game's mark, the dagger and briar (0.20.2): its icon, the start-up scene, the mouse pointer and the name on the main menu.

  F:/Blender/blender.exe --background --factory-startup --python Game/ArtSource/mark.py -- icon
  ... -- pointer
  ... -- title                  (the main menu's name, Resources/UI/Title.png)
  ... -- film ground -30 152    (frames of the hall; then "film fall 0 72" for the fall; ranges can run side by side)
  ... -- through 0 254          (lays the fire you fall through over both, so that one becomes the other)
  ... -- join                   (makes the film of the frames, once all are there)

Pictures go straight into the game; the film's frames wait in Builds/Mark, which stays out of Git."""
import bpy,sys,os,math,random,time,glob
import numpy as np
sys.dont_write_bytecode=True
HERE=os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0,HERE)
import uiframes as u
from mathutils import Matrix,Vector,noise
FONTS=u.OUT
GAME=os.path.join(HERE,'..','Assets','_Project'); WORK=os.path.join(HERE,'..','..','Builds','Mark')
silver_=(.80,.79,.77); golds=(.80,.50,.15)

# ---------------------------------------------------------------- Scene, light and metal
def wipe():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s=bpy.context.scene; s.render.engine='CYCLES'; c=s.cycles; c.samples=110; c.use_denoising=True; c.max_bounces=6
    try:
        p=bpy.context.preferences.addons['cycles'].preferences
        for kind in ('OPTIX','CUDA'):
            try: p.compute_device_type=kind; p.get_devices(); break
            except Exception: pass
        for d in p.devices: d.use=d.type!='CPU'
        if any(d.use for d in p.devices): c.device='GPU'
    except Exception as e: print('no gpu',e)
    s.render.resolution_x=s.render.resolution_y=768; s.view_settings.view_transform='AgX'; s.view_settings.look='AgX - Medium High Contrast'
    w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; n=w.node_tree; bg=n.nodes['Background']; bg.inputs[1].default_value=.22; bg.inputs[0].default_value=(.35,.42,.6,1)
    cam=bpy.data.cameras.new('c'); o=bpy.data.objects.new('c',cam); s.collection.objects.link(o); o.location=(0,-7.4,0); o.rotation_euler=(math.pi/2,0,0); cam.lens=85; cam.sensor_width=36; s.camera=o
    return s
def lamp(at,look,size,power,col,kind='AREA'):
    l=bpy.data.lights.new('l',kind); l.energy=power; l.color=col
    if kind=='AREA': l.size=size
    else: l.shadow_soft_size=size
    o=bpy.data.objects.new('l',l); o.location=at; o.rotation_euler=(Vector(look)-Vector(at)).to_track_quat('-Z','Y').to_euler(); bpy.context.scene.collection.objects.link(o); return o
def lights(fire=260,key=170,rim=90):
    lamp((-3.2,-4.2,3.6),(0,0,.2),1.6,key,(1,.95,.88)); lamp((.6,-2.6,-3.2),(0,0,-.3),1.2,fire,(1,.42,.12)); lamp((3.6,-1.2,2.4),(0,0,0),1.0,rim,(.5,.68,1))
def metal(name,col,rough=.34,wear=.5,dark=(.02,.018,.016),bump=.35,scale=5):
    m=bpy.data.materials.new(name); m.use_nodes=True; t=m.node_tree; N=t.nodes; L=t.links; b=N['Principled BSDF']; b.inputs['Metallic'].default_value=1
    no=N.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value=scale; no.inputs['Detail'].default_value=6; co=N.new('ShaderNodeTexCoord'); L.new(co.outputs['Object'],no.inputs['Vector'])
    g=N.new('ShaderNodeNewGeometry'); r=N.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].position=.40; r.color_ramp.elements[1].position=.53; L.new(g.outputs['Pointiness'],r.inputs[0])
    r2=N.new('ShaderNodeValToRGB'); r2.color_ramp.elements[0].position=.36; r2.color_ramp.elements[1].position=.62; L.new(no.outputs[0],r2.inputs[0])
    mul=N.new('ShaderNodeMath'); mul.operation='MULTIPLY'; L.new(r.outputs[0],mul.inputs[0]); L.new(r2.outputs[0],mul.inputs[1])
    mp=N.new('ShaderNodeMapRange'); mp.inputs['To Min'].default_value=1-wear; L.new(mul.outputs[0],mp.inputs[0])
    mix=N.new('ShaderNodeMix'); mix.data_type='RGBA'; mix.inputs[6].default_value=(*dark,1); mix.inputs[7].default_value=(*col,1); L.new(mp.outputs[0],mix.inputs[0]); L.new(mix.outputs[2],b.inputs['Base Color'])
    rr=N.new('ShaderNodeMapRange'); rr.inputs['To Min'].default_value=rough+.28; rr.inputs['To Max'].default_value=rough; L.new(r2.outputs[0],rr.inputs[0]); L.new(rr.outputs[0],b.inputs['Roughness'])
    bu=N.new('ShaderNodeBump'); bu.inputs['Strength'].default_value=bump; bu.inputs['Distance'].default_value=.06; L.new(no.outputs[0],bu.inputs['Height']); L.new(bu.outputs[0],b.inputs['Normal']); return m
def stone(name,col,rough=.85,scale=3.2,bump=.7):
    m=metal(name,col,rough-.2,.65,tuple(c*.25 for c in col),bump,scale); m.node_tree.nodes['Principled BSDF'].inputs['Metallic'].default_value=0; return m
def glow(name,col,power):
    m=bpy.data.materials.new(name); m.use_nodes=True; t=m.node_tree; b=t.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(0,0,0,1); b.inputs['Emission Color'].default_value=(*col,1); b.inputs['Emission Strength'].default_value=power; return m
def tube(points,radii,mat,sides=10):
    P=[Vector(p) for p in points]; vs=[]; fs=[]; up=Vector((0,-1,0))
    for i,p in enumerate(P):
        t=(P[min(i+1,len(P)-1)]-P[max(i-1,0)]).normalized(); a=t.cross(up).normalized(); b=a.cross(t)
        for j in range(sides):
            an=2*math.pi*j/sides; w=radii[i]*(1+.16*noise.noise(p*6+Vector((j,0,0)))); vs.append(p+a*math.cos(an)*w+b*math.sin(an)*w)
    for i in range(len(P)-1):
        for j in range(sides): fs.append((i*sides+j,i*sides+(j+1)%sides,(i+1)*sides+(j+1)%sides,(i+1)*sides+j))
    fs+= [tuple(range(sides))[::-1],tuple((len(P)-1)*sides+j for j in range(sides))]
    me=bpy.data.meshes.new('t'); me.from_pydata(vs,[],fs); me.materials.append(mat); me.update(); o=bpy.data.objects.new('t',me); bpy.context.scene.collection.objects.link(o)
    for q in me.polygons: q.use_smooth=True
    return o
def smooth(ctrl,n=90):
    C=[Vector(c) for c in ctrl]; C=[C[0]*2-C[1]]+C+[C[-1]*2-C[-2]]; out=[]; seg=len(C)-3
    for i in range(n+1):
        t=i/n*seg; k=min(int(t),seg-1); t-=k; a,b,c,d=C[k:k+4]; out.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    return out
def slab(mat,y=.42,size=6):
    bpy.ops.mesh.primitive_plane_add(size=size,location=(0,y,0),rotation=(math.pi/2,0,0)); o=bpy.context.object; o.data.materials.append(mat); return o

# ---------------------------------------------------------------- Fire, heat and the dagger-and-briar D
_t=np.random.default_rng(7).random((257,257))
def vn(x,y):
    xi,yi=np.floor(x).astype(int),np.floor(y).astype(int); f,g=x-xi,y-yi; f=f*f*(3-2*f); g=g*g*(3-2*g); T=lambda a,b:_t[b%256,a%256]
    return (T(xi,yi)*(1-f)+T(xi+1,yi)*f)*(1-g)+(T(xi,yi+1)*(1-f)+T(xi+1,yi+1)*f)*g
def fbm(x,y,o=5):
    s=0;w=.5
    for i in range(o): s=s+w*vn(x+17.3*i,y+9.1*i); x,y=x*2.03,y*2.03; w*=.5
    return s/(1-.5**o)
def flames(n=768,seed=0,tall=.95,wide=1.05,t=0.,deep=.80,foot=0.):
    """A sheet of fire: colour and cover, foot at the bottom."""
    Y,X=np.mgrid[0:n,0:n]; X=X/n*2-1; Y=1-Y/n; k=seed*13.7
    xw=X+.34*(fbm(X*2.2+k,Y*2.1-t)-.5)*(.25+Y*1.3)+.10*(fbm(X*7+k,Y*5-t*2)-.5)
    H=np.clip(tall*(.50+.95*(fbm(xw*3.1+k,np.full_like(X,3.3)+t*.25,3)-.22))*np.clip(1-(np.abs(X)/wide)**2.6,0,1),.02,None)
    lick=1-np.abs(2*fbm(xw*3.6+k+5,Y*1.15-t*1.4,4)-1)
    v=1.18*(1-Y/H)+(lick-.66)*2.1*(.22+Y)+(fbm(xw*9+k,Y*4-t*2.4,3)-.5)*.55*(.2+Y)
    v=np.clip(v*deep,0,1.25); st=[(0,(.12,.004,0)),(.16,(.42,.022,.002)),(.38,(.95,.14,.008)),(.66,(1,.40,.035)),(.95,(1,.72,.20)),(1.25,(1,.93,.62))]
    rgb_=np.dstack([np.interp(v,[a for a,_ in st],[c[i] for _,c in st]) for i in range(3)]); a=np.clip(v/.22,0,1)**1.3
    if foot: q=np.clip((Y-foot*(.35+1.1*np.abs(X/wide)**2)+(fbm(X*5+k,Y*6,3)-.5)*foot)/foot,0,1); a=a*q*q*(3-2*q)
    return rgb_,a
def picture(rgb_,a,name):
    n=a.shape[0]; im=bpy.data.images.new(name,a.shape[1],n,alpha=True,float_buffer=True); im.colorspace_settings.name='Non-Color'; im.pixels.foreach_set(np.dstack([rgb_,a])[::-1].astype(np.float32).ravel()); im.pack(); return im
def firewall(y,size,at,power=1.0,**k):
    im=picture(*flames(**k),'fire'); m=bpy.data.materials.new('fire'); m.use_nodes=True; t=m.node_tree; N,L=t.nodes,t.links; N.clear(); o=N.new('ShaderNodeOutputMaterial'); i=N.new('ShaderNodeTexImage'); i.image=im; i.extension='CLIP'; e=N.new('ShaderNodeEmission'); e.inputs[1].default_value=power; tr=N.new('ShaderNodeBsdfTransparent'); mx=N.new('ShaderNodeMixShader'); L.new(i.outputs[0],e.inputs[0]); L.new(i.outputs[1],mx.inputs[0]); L.new(tr.outputs[0],mx.inputs[1]); L.new(e.outputs[0],mx.inputs[2]); L.new(mx.outputs[0],o.inputs[0])
    me=bpy.data.meshes.new('f'); w=size/2; me.from_pydata([(at[0]-w,y,at[1]-w),(at[0]+w,y,at[1]-w),(at[0]+w,y,at[1]+w),(at[0]-w,y,at[1]+w)],[],[(0,1,2,3)]); uv=me.uv_layers.new(); [setattr(uv.data[j],'uv',q) for j,q in enumerate(((0,0),(1,0),(1,1),(0,1)))]; me.materials.append(m); ob=bpy.data.objects.new('f',me); ob.visible_shadow=False; bpy.context.scene.collection.objects.link(ob); return ob
def heat(m,low,high,power=1.0,noise_=.5):
    """Lets a metal glow: hottest at height low, cold at height high."""
    t=m.node_tree; N,L=t.nodes,t.links; b=N['Principled BSDF']; co=N.new('ShaderNodeNewGeometry'); sx=N.new('ShaderNodeSeparateXYZ'); L.new(co.outputs['Position'],sx.inputs[0]); no=N.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value=3.2; no.inputs['Detail'].default_value=7; L.new(co.outputs['Position'],no.inputs['Vector'])
    mr=N.new('ShaderNodeMapRange'); mr.inputs['From Min'].default_value=high; mr.inputs['From Max'].default_value=low; mr.clamp=False; L.new(sx.outputs[2],mr.inputs[0]); a=N.new('ShaderNodeMath'); a.operation='MULTIPLY_ADD'; a.inputs[1].default_value=noise_*2; a.inputs[2].default_value=-noise_; L.new(no.outputs[0],a.inputs[0]); s=N.new('ShaderNodeMath'); L.new(mr.outputs[0],s.inputs[0]); L.new(a.outputs[0],s.inputs[1])
    r=N.new('ShaderNodeValToRGB'); e=r.color_ramp.elements; e[0].position=0; e[0].color=(0,0,0,1); e[1].position=1; e[1].color=(1,.68,.17,1)
    for p,c in ((.22,(.20,.006,0,1)),(.48,(.85,.07,.004,1)),(.74,(1,.27,.02,1))): q=e.new(p); q.color=c
    L.new(s.outputs[0],r.inputs[0])
    old=b.inputs['Base Color'].links[0].from_socket; mm=N.new('ShaderNodeMix'); mm.data_type='RGBA'; mm.inputs[7].default_value=(.02,.004,.001,1); c2=N.new('ShaderNodeMapRange'); c2.inputs['From Min'].default_value=.12; c2.inputs['From Max'].default_value=.5; L.new(s.outputs[0],c2.inputs[0]); L.new(c2.outputs[0],mm.inputs[0]); L.new(old,mm.inputs[6]); L.new(mm.outputs[2],b.inputs['Base Color'])
    L.new(r.outputs[0],b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value=power; return m
def emblem(si,go,le,br,grow=90,X=-.62,fat=1.0,drop=0.,only=None):
    z0=drop
    st=[(.72,.20),(.5,.215),(.1,.205),(-.45,.19),(-.95,.15),(-1.2,.09),(-1.46,.0)]; r=.10; vs=[];fs=[]; m_=9
    for z,a in st:
        a*=fat; f=np.clip((z+.75)/.35,0,1); d=r*min(1,a/.12)
        for x,y in ((-1,0),(-.42,-d),(-.26,-d),(0,-d*(1-.62*f)-(0 if f else 0)),(.26,-d),(.42,-d),(1,0),(.3,d),(-.3,d)): vs.append((X+x*a,-.05+y,z+z0))
    for i in range(len(st)-1):
        for j in range(m_): fs.append((i*m_+j,(i+1)*m_+j,(i+1)*m_+(j+1)%m_,i*m_+(j+1)%m_))
    me=bpy.data.meshes.new('b'); me.from_pydata(vs,[],fs); me.materials.append(si); me.update(); bpy.context.scene.collection.objects.link(bpy.data.objects.new('b',me))
    n=30; g=smooth([(X-.56,-.10,.50+z0),(X-.50,-.10,.66+z0),(X-.28,-.11,.77+z0),(X,-.11,.79+z0),(X+.28,-.11,.79+z0),(X+.52,-.08,.88+z0)],n); tube(g,[(.055+.045*math.sin(math.pi*i/n)+(.022 if i<2 else 0))*fat for i in range(n+1)],go,10)
    tube([(X,-.08,.84+z0+.5*i/16) for i in range(17)],[(.082+.013*(i%2))*fat for i in range(17)],le,12); bpy.ops.mesh.primitive_ico_sphere_add(radius=.135*fat,subdivisions=2,location=(X,-.08,1.42+z0)); bpy.context.object.data.materials.append(go)
    if not grow: return   # the briar, as far as it has grown
    P=smooth([(X+.02,.1,.74),(X+.55,.0,.86),(X+1.15,-.1,.66),(X+1.55,-.14,.1),(X+1.42,-.1,-.55),(X+.95,-.02,-1.02),(X+.42,.08,-1.18),(X-.02,.14,-1.1)],90); W=[(.055+.11*math.sin(math.pi*i/90)**1.3)*fat for i in range(91)]; G=min(90,int(grow))
    tube(P[:G+1],[w*(1 if G>=90 else min(1,(G-i)/14+.05)) for i,w in enumerate(W[:G+1])],br,12)
    for i in range(8,min(86,G-6) if G<90 else 86,9):
        gg=min(1,(G-6-i)/14) if G<90 else 1; t=(P[i+1]-P[i-1]).normalized(); a=t.cross(Vector((0,-1,0))).normalized(); sg=-1 if (i//9)%2 else 1; l=.27*(.6+.4*W[i]/.16)*gg; tube([P[i]+a*sg*l*v+t*l*.6*v*v+Vector((0,-.05*v,0)) for v in np.linspace(0,1,7)],[W[i]*.8*(1-v)**1.15+.002 for v in np.linspace(0,1,7)],br,8)
def embers(n,seed,x,z,sx,sz,power=1.5,near=-.8):
    e=glow('em',(1,.40,.06),power); rnd=random.Random(seed)
    for _ in range(n): bpy.ops.mesh.primitive_ico_sphere_add(radius=rnd.uniform(.006,.016),subdivisions=1,location=(rnd.gauss(x,sx),rnd.uniform(near,.2),z+abs(rnd.gauss(0,sz)))); bpy.context.object.data.materials.append(e)

# ---------------------------------------------------------------- The icon
def start(fire,key,rim):
    s=wipe(); s.cycles.samples=80; s.view_settings.view_transform='Standard'; s.view_settings.look='None'; lights(fire,key,rim); s.camera.location=(.13,-8.1,-.03); return s
SI=lambda:metal('s',(.97,.96,.94),.20,.18,bump=.05)
GO=lambda:metal('g',(.95,.60,.17),.26,.6,(.12,.045,.012))
LE=lambda:stone('l',(.16,.06,.03),.7,9,.5)
BR=lambda c=(.93,.92,.90):metal('br',c,.28,.55)
IR=lambda c=(.10,.095,.095):metal('ir',c,.40,.5)
WALL=lambda:slab(stone('b',(.018,.017,.021)),.5)
def cam(s,d=9.2,x=-.04,z=.055): s.camera.location=(x,-d,z)
def back(x=.12,**k): size=5.2; firewall(.42,size,(x,size/2-2.12),k.pop('power',1.0),**k)
def M(): s=start(50,230,120); WALL(); back(seed=1,tall=.50,wide=1.15,deep=.54,power=.85); emblem(heat(SI(),-1.6,.62,1.0,.40),GO(),LE(),heat(BR(),-1.6,-.75),fat=1.14); embers(40,6,-.3,-1.3,.6,1.1); cam(s)
def small(f,blade,br,**k): s=start(30,300,170); WALL(); back(seed=1,tall=.30,wide=1.3,deep=.46,power=.7); emblem(blade(),GO(),LE(),br(),fat=1.55); cam(s,8.5,-.02,.05)
def Ms(): small(0,lambda:heat(SI(),-1.6,.62,1.0,.2),lambda:BR())
def fit(a,n):
    a=a.copy(); a[...,:3]*=a[...,3:]
    for ax in (0,1):
        m=a.shape[ax]; c=np.concatenate([np.zeros_like(np.take(a,[0],ax)),np.cumsum(a,ax)],ax); e=np.linspace(0,m,n+1); lo=np.floor(e).astype(int); hi=np.minimum(lo+1,m); f=(e-lo).reshape([-1 if i==ax else 1 for i in range(3)]); v=np.take(c,lo,ax)*(1-f)+np.take(c,hi,ax)*f; a=np.diff(v,axis=ax)*n/m
    return a
def load(p):
    im=bpy.data.images.load(p); im.colorspace_settings.name='Non-Color'; w,h=im.size; a=np.empty(w*h*4,np.float32); im.pixels.foreach_get(a); return a.reshape(h,w,4)[::-1].astype(float)
def keep(a,path):
    """Saves a picture whose colour is weighted by its cover."""
    al=np.maximum(a[...,3:],1e-6); a=np.dstack([a[...,:3]/al,a[...,3]]); h,w=a.shape[:2]; os.makedirs(os.path.dirname(path),exist_ok=True); im=bpy.data.images.new('k',w,h,alpha=True); im.colorspace_settings.name='Non-Color'; im.pixels.foreach_set(np.clip(a,0,1)[::-1].astype(np.float32).ravel()); im.filepath_raw=path; im.file_format='PNG'; im.save()
def icon():
    """Half-cooled: the blade burns at the tip and is silver by the guard. Below 48 pixels a plainer drawing, without the frame."""
    shots=[]
    for make in (M,Ms):
        make(); s=bpy.context.scene; s.render.filepath=os.path.join(WORK,make.__name__+'.png'); s.render.image_settings.file_format='PNG'; s.render.image_settings.color_mode='RGBA'; bpy.ops.render.render(write_still=True); shots.append(load(s.render.filepath))
    big,small_=shots; small_=np.dstack([np.clip((small_[...,:3]-.5)*1.12+.53,0,1),small_[...,3]]); frame=load(os.path.join(HERE,'Mark_Frame.png'))
    for n in (16,24,32,48,64,128,256,512):
        p=fit(big if n>=48 else small_,n)
        if n>=48: q=fit(frame,n); p=p*(1-q[...,3:])+q
        keep(p,os.path.join(GAME,'Made','Icon',f'Icon_{n}.png'))

# ---------------------------------------------------------------- The pointer
c=u.curve
q=2**-.5
def diag(p): return [((f+s)*q,(f-s)*q) for f,s in p]
def flip(p): return [(f,-s) for f,s in p]
COOL=dict(hi='#fbf8f3',li='#dcd8d3',mid='#a7a3a2',lo='#6f6b6d',dk='#3b383b',gh='#ffdf8a',gl='#d9a840',gm='#9a6a1f',gd='#5c3a0f',wl='#8a5535',wd='#4a2917',bone='#efe3c6',boned='#b59f74',red='#ff6a2a',redh='#ffd08a')
WARM=dict(COOL,hi='#fff3c4',li='#ffdc83',mid='#d79a34',lo='#94601a',dk='#5a360d',gh='#ffe9a8',gl='#eab64a',gm='#b27a24',gd='#6e4611',bone='#ffe7ac',boned='#cf9a45')
def draw(parts,P,hot):
    base=u.Sheet(27,27,5)
    for p,_ in parts: base.add([diag(p)])
    A=base.alpha(); out=np.zeros(A.shape+(4,))
    if hot: out=u.over(out,u.rgb('#e88a20'),u.blur(A,3.2)*.75)
    out=u.over(out,np.zeros(3),np.roll(u.blur(A,1.6),(8,5),(0,1))*.75); out=u.over(out,u.rgb('#08070a'),np.clip(u.blur(A,.55)*2.4,0,1))
    for p,k in parts:
        s=u.Sheet(27,27,5); s.add([diag(p)]); out=u.over(out,u.rgb(P[k]),s.alpha())
    rng=np.random.default_rng(3); g=u.grain(*A.shape,(26,26),rng)[...,None]; out[...,:3]*=.90+.2*g; return np.clip(out,0,1)
def blade(edge,end,fuller=None,ridge=.28):
    """edge: points from the tip back along one side."""
    r=[([(0,0)]+edge+[(end,0)],'li'),([(0,0)]+flip(edge)+[(end,0)],'mid')]
    n=[(f,s*.72) for f,s in edge]; r+=[([(2.2,0)]+n+[(end,0)],'mid'),([(2.2,0)]+flip(n)+[(end,0)],'lo')] if False else []
    r.append(([(1.2,0),(end,ridge),(end,-ridge)],'hi'))
    if fuller: a,b,w=fuller; r+=[([(a,0),(a+2,w),(b,w),(b,-w),(a+2,-w)],'lo'),([(a+.8,0),(a+2,-w*.25),(b,-w*.25),(b,-w),(a+2,-w)],'dk')]
    return r
def grip(a,b,w,n=4,l='wl',d='wd'):
    r=[([(a,w),(b,w*.85),(b,-w*.85),(a,-w)],d)]; step=(b-a)/n
    for i in range(n): f=a+i*step; r.append(([(f+.15*step,w),(f+.75*step,w*.95),(f+.95*step,-w*.9),(f+.35*step,-w)],l))
    return r
def ball(f,r,hi='gh',li='gl',lo='gm'):
    t=np.linspace(0,2*np.pi,28,endpoint=False); p=[(f+r*np.cos(a),r*np.sin(a)) for a in t]; return [(p,lo),([(f-.15*r+r*.74*np.cos(a),.18*r+r*.74*np.sin(a)) for a in t],li),([(f-.35*r+r*.3*np.cos(a),.38*r+r*.3*np.sin(a)) for a in t],hi)]
def two(up,k1,k2): return [(up,k1),(flip(up),k2)]
def swept(f,reach,drop,t=1.8):
    o=[(f,0),(f,reach*.42),(f-drop*.55,reach*.8),(f-drop,reach),(f-drop+1.1,reach+.75),(f+t*.35,reach*.72),(f+t,reach*.36),(f+t,0)]
    return two(o,'gl','gm')+two([(f+.2,0),(f+.2,reach*.42),(f-drop*.5,reach*.8),(f-drop+.5,reach),(f-drop*.2+.4,reach*.76),(f+.95,reach*.4),(f+1,0)],'gh','gl')
def ringed(f,r):
    t=np.linspace(0,2*np.pi,30,endpoint=False); return [([(f+r*np.cos(a),r*np.sin(a)) for a in t],'gl'),([(f+.2+r*.55*np.cos(a),r*.5*np.sin(a)) for a in t],'dk')]
def pointer():
    """The waisted blade, silver and gold. Its point is 40 of 296 in from the top left: DaggerPointer.Tip."""
    u.S=8; COOL.update(st='#c9c5c2',sd='#77727a'); WARM.update(st='#ffd982',sd='#a8701f')
    parts=grip(24.6,31.6,1.15,4)+blade([(4,1.5),(15,2.9),(20,2.5),(22.6,3.2)],22.6,(9,22.6,.6))+swept(22.4,7.8,3.4)+ringed(33.4,2.3)
    for hot,name in ((0,'Silver'),(1,'Gold')):
        pic=draw(parts,WARM if hot else COOL,hot)
        for n in (40,52,70,104): keep(fit(np.dstack([pic[...,:3]/np.maximum(pic[...,3:],1e-4)*(pic[...,3:]>1e-4),pic[...,3:]]).clip(0,1),n),os.path.join(GAME,'Resources','UI','Pointer',f'{name}_{n}.png'))

# ---------------------------------------------------------------- The start-up scene
W_,H_=1180,500
CX,FL,HI=3.45,-1.36,1.62
FR,SIZE,FALL,SETTLE,HIT,LAST=30,(1920,810),72,30,18,152
def scene(at=(0,-7.4,0),look=(0,0,0),lens=50,samples=72):
    s=wipe(); s.render.resolution_x,s.render.resolution_y=W_,H_; s.cycles.samples=samples; s.camera.data.lens=lens; s.camera.location=at; s.camera.rotation_euler=(Vector(look)-Vector(at)).to_track_quat('-Z','Y').to_euler(); s.world.node_tree.nodes['Background'].inputs[1].default_value=.05; return s
def words(text,mat,high,at,deep=.12,wider=1.1,align='CENTER'):
    f=bpy.data.fonts.load(os.path.join(FONTS,'..','Fonts','Cinzel.ttf'),check_existing=True); c=bpy.data.curves.new('w','FONT'); c.body=text; c.font=f; c.size=high/.7; c.space_character=wider; c.align_x=align; c.extrude=deep; c.bevel_depth=.018*high; c.offset=.004*high; c.materials.append(mat); o=bpy.data.objects.new('w',c); o.location=at; o.rotation_euler=(math.pi/2,0,0); bpy.context.scene.collection.objects.link(o); return o
def block(x0,x1,y0,y1,z0,z1,m):
    me=bpy.data.meshes.new('b'); me.from_pydata([(x,y,z) for x in(x0,x1) for y in(y0,y1) for z in(z0,z1)],[],[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]); me.materials.append(m); o=bpy.data.objects.new('b',me); bpy.context.scene.collection.objects.link(o); b=o.modifiers.new('b','BEVEL'); b.width=.03; return o
def shaft(z=0):
    """Down the shaft: ring after ring of arches, to a fire on the floor."""
    s=scene((0,0,z),(0.0,.001,z-10),24); st=stone('s',(.16,.14,.135),.85,1.4,.8); rnd=random.Random(2); n=12
    for r in range(15):
        zz=-2.2*r-1.2; tw=r*.13
        for i in range(n):
            a=2*math.pi*(i+.5)/n+tw; R=3.4
            if rnd.random()<.06: continue
            for (w,h,d,off) in ((.34,1.9,.5,0),):   # pillars
                o=block(-w/2,w/2,-d/2,d/2,-h/2,h/2,st); o.location=(math.cos(a)*R,math.sin(a)*R,zz-.95); o.rotation_euler=(0,0,a+math.pi/2)
            b_=2*math.pi*i/n+tw+2*math.pi/n; o=block(-.95,.95,-.42-rnd.random()*.14,.5,-.17,.17,st); o.location=(math.cos(b_)*R,math.sin(b_)*R,zz+.1); o.rotation_euler=(rnd.uniform(-.03,.03),0,b_+math.pi/2)
    bpy.ops.mesh.primitive_cylinder_add(vertices=24,radius=4.3,depth=36,end_fill_type='NOTHING',location=(0,0,-17)); bpy.context.object.data.materials.append(stone('w',(.07,.06,.06),.9,.8))
    bpy.ops.mesh.primitive_circle_add(vertices=24,radius=4.4,fill_type='NGON',location=(0,0,-34)); bpy.context.object.data.materials.append(stone('f',(.11,.09,.08),.9,1))
    lamp((0,0,-32.6),(0,0,0),.5,3600,(1,.40,.10),'POINT'); e=glow('e',(1,.36,.05),14); bpy.ops.mesh.primitive_ico_sphere_add(radius=.35,subdivisions=2,location=(0,0,-33.7)); bpy.context.object.data.materials.append(e)
    e2=glow('e2',(1,.40,.07),9)
    for _ in range(60):
        a=rnd.uniform(0,6.28); q=rnd.uniform(0,1.9); bpy.ops.mesh.primitive_ico_sphere_add(radius=rnd.uniform(.012,.035),subdivisions=1,location=(math.cos(a)*q,math.sin(a)*q,z-rnd.uniform(2.5,9))); bpy.context.object.data.materials.append(e2)
    lamp((0,0,z+1),(0,0,z-9),1.5,60,(.5,.65,1))
    return s
def metals(): return metal('s',(.97,.96,.94),.20,.18,bump=.05),metal('g',(.95,.60,.17),.26,.6,(.12,.045,.012)),stone('l',(.16,.06,.03),.7,9,.5),metal('br',(.93,.92,.90),.28,.55)
# The hall behind the title, built as the game builds its places: the same blocks, the same painted sheet.
BAND={n:i for i,n in enumerate('Stone DarkStone Trim Flag Timber DarkTimber Iron Brass Banner Linen Leather Bone Mortar Moss Clay'.split())}
DEN,WIDE_,TALL_=230.,2048,2048
class Built:
    """Pieces cut from painted stone, as PlaceShape.cs makes them; +z is up here, and -y faces the camera."""
    def __init__(s,seed=1,scale=1.0): s.v=[]; s.f=[]; s.uv=[]; s.r=random.Random(seed); s.k=scale; s.shift=0
    def lay(s,of,ring,out,along,edge=False):
        n=sum(((ring[i]-ring[0]).cross(ring[i+1]-ring[0]) for i in range(1,len(ring)-1)),Vector())
        if n.length<1e-9: return
        if n.dot(out)<0: ring=ring[::-1]; n=-n
        n.normalize(); u=along-n*along.dot(n)
        if u.length<.05: u=Vector((0,0,1)) if abs(n.z)<.9 else Vector((1,0,0)); u=u-n*u.dot(n)
        u.normalize(); w=n.cross(u); q=[p.dot(w) for p in ring]; lo,hi=min(q),max(q); k=s.k; span=max(hi-lo,.001) if edge else max(hi-lo,96/DEN*k); slack=0 if edge else (1-(hi-lo)/span)*((s.shift*3.7)%1); b=BAND[of]*128
        base=len(s.v); s.v+=[tuple(p) for p in ring]; s.f.append(tuple(range(base,base+len(ring))))
        for p,c in zip(ring,q):
            a=slack+(c-lo)/span; s.uv.append(((p.dot(u)/k+s.shift)*DEN/WIDE_,(b+(107+16*a*.6 if edge else 5+96*a))/TALL_))
    def another(s): s.shift=s.r.uniform(0,9)
    def block(s,of,mid,size,worn=.035,wob=0.,turn=None,top=1.0):
        s.another(); h=Vector(size)/2; worn=min(worn,min(h)*.7); T=turn or Matrix.Identity(3); mid=Vector(mid); off=[Vector([s.r.uniform(-wob,wob) for _ in range(3)]) for _ in range(8)]
        def P(c,ax):
            p=Vector([((1 if c>>i&1 else -1)*(h[i]-(0 if i==ax else worn))) for i in range(3)])
            if c&4: p.x*=top; p.y*=top
            return mid+T@(p+off[c])
        al=T@Vector([1. if i==max(range(3),key=lambda j:size[j]) else 0. for i in range(3)])
        for ax in range(3):
            a,b,d=1<<ax,1<<(ax+1)%3,1<<(ax+2)%3
            for plus in (0,1):
                o=a if plus else 0; way=Vector((0,0,0)); way[ax]=1 if plus else -1; s.lay(of,[P(o,ax),P(o|b,ax),P(o|b|d,ax),P(o|d,ax)],T@way,al)
                for other in (0,1):
                    nx=(ax+1)%3; o=(a if plus else 0)|(b if other else 0); way=Vector((0,0,0)); way[ax]=1 if plus else -1; way[nx]=1 if other else -1; run=Vector((0,0,0)); run[(ax+2)%3]=1; s.lay(of,[P(o,ax),P(o,nx),P(o|d,nx),P(o|d,ax)],T@way,T@run,True)
        for c in range(8): s.lay(of,[P(c,0),P(c,1),P(c,2)],T@Vector([(1 if c>>i&1 else -1) for i in range(3)]),Vector((1,0,0)),True)
    def turned(s,of,x,y,run,sides=8):
        s.another(); A=[2*math.pi*(i+.5)/sides for i in range(sides)]
        for (r0,z0),(r1,z1) in zip(run,run[1:]):
            for i in range(sides):
                a,b=A[i],A[i-1]; m=(a+b)/2 if i else A[0]-math.pi/sides; ring=[Vector((x+math.cos(q)*r,y+math.sin(q)*r,z)) for q,r,z in ((a,r0,z0),(b,r0,z0),(b,r1,z1),(a,r1,z1))]; s.shift+=.37
                s.lay(of,ring,Vector((math.cos(m),math.sin(m),(r0-r1)*2)),Vector((0,0,1)),abs(z1-z0)<.05)
    def wedge(s,of,ring,y0,y1,worn=.035):
        """A flat stone of an arch: its ring in x and z, from y0 in front to y1 behind."""
        s.another(); mid=sum((Vector((p[0],0,p[1])) for p in ring),Vector())/len(ring); O=[Vector((p[0],0,p[1])) for p in ring]; I=[p+(mid-p).normalized()*worn*1.3 for p in O]; f=Vector((0,y0,0)); g=Vector((0,y0+worn,0)); b=Vector((0,y1,0)); al=O[1]-O[2]; s.lay(of,[p+f for p in I],Vector((0,-1,0)),al)
        for i in range(len(O)):
            p,q=O[i],O[(i+1)%len(O)]; e=(p+q)/2-mid; s.lay(of,[I[i]+f,I[(i+1)%len(O)]+f,q+g,p+g],e.normalized()+Vector((0,-1,0)),q-p,True); s.lay(of,[p+g,q+g,q+b,p+b],e,q-p)
    def made(s,name,rough=.86):
        me=bpy.data.meshes.new(name); me.from_pydata(s.v,[],s.f); l=me.uv_layers.new(name='u'); l.data.foreach_set('uv',[c for f in s.f for i in f for c in s.uv[i]]); me.materials.append(paint_(rough)); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); return o
def paint_(rough):
    m=bpy.data.materials.new('paint'); m.use_nodes=True; t=m.node_tree; b=t.nodes['Principled BSDF']; i=t.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(os.path.join(GAME,"Materials","Painted","Place_Dungeon.jpg"),check_existing=True); t.links.new(i.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=rough; b.inputs['Specular IOR Level'].default_value=.35; return m
def glowing(rgb_,a,wide,high,at,power,lean=0.):
    """A soft picture of light standing in the air, as the game's own shafts are."""
    me=bpy.data.meshes.new('ray'); me.from_pydata([(-wide/2,0,-high/2),(wide/2,0,-high/2),(wide/2+lean,0,high/2),(-wide/2+lean,0,high/2)],[],[(0,1,2,3)]); l=me.uv_layers.new(name='u'); l.data.foreach_set('uv',[0,0,1,0,1,1,0,1]); m=bpy.data.materials.new('ray'); m.use_nodes=True; t=m.node_tree; t.nodes.clear(); N=t.nodes.new; i=N('ShaderNodeTexImage'); i.image=picture(rgb_,a,'ray'); e=N('ShaderNodeEmission'); e.inputs[1].default_value=power; tr=N('ShaderNodeBsdfTransparent'); add=N('ShaderNodeAddShader'); o=N('ShaderNodeOutputMaterial'); mul=N('ShaderNodeMixRGB'); mul.blend_type='MULTIPLY'; mul.inputs[0].default_value=1; t.links.new(i.outputs[0],mul.inputs[1]); t.links.new(i.outputs[1],mul.inputs[2]); t.links.new(mul.outputs[0],e.inputs[0]); t.links.new(e.outputs[0],add.inputs[0]); t.links.new(tr.outputs[0],add.inputs[1]); t.links.new(add.outputs[0],o.inputs[0]); me.materials.append(m); ob=bpy.data.objects.new('ray',me); ob.location=at; bpy.context.scene.collection.objects.link(ob); ob.visible_shadow=False; ob.visible_glossy=False; ob.visible_diffuse=False; return ob
ARCH,STEP,SPRING,WALL_Y,BACK_Y=1.27,3.45,FL+2.0,3.3,4.9
def courses(b,x0,x1,y,z0,z1,arches=(),dark=False,k=1.12):
    z,row=z0,0
    while z<z1:
        high=(.40,.31,.35,.33,.38)[row%5]*k; band=arches and row==7
        cut=[]
        for c in arches:
            t=z+.12-SPRING; r=ARCH+.2; w=r if t<=0 else math.sqrt(r*r-t*t) if t<r else 0
            if w: cut.append((c-w,c+w))
        runs=[]; at=x0
        for p,q in sorted(cut): runs.append((at,p)); at=q
        runs.append((at,x1))
        for p,q in runs:
            x=p; first=True
            while x<q-.001:
                w=b.r.uniform(.46,1.05)*k*(1.3 if band else 1)*(.6 if first and row&1 else 1); n=x+w; n=q if q-n<.3 else n; roll=b.r.random(); st=.05 if band else -.05 if roll<.05 else b.r.uniform(-.004,.03); of='Trim' if band else 'DarkStone' if roll>(.45 if dark else .82) else 'Stone'
                b.block(of,((x+n)/2,y+.15-st,z+high/2),(n-x,.3,high),.036,.008); x=n; first=False
        z+=high; row+=1
def pillar(b,x,y,half,z0,z1):
    b.block('Trim',(x,y,z0+.13),(half*2.5,half*2.5,.26),.045,.006); b.block('Trim',(x,y,z0+.34),(half*2.15,half*2.15,.17),.04); sh=half*.92; a=z0+.42; e=z1-.62; n=max(1,round((e-a)/.72))
    for i in range(n):
        lo,hi=a+(e-a)*i/n,a+(e-a)*(i+1)/n; r=sh/math.cos(math.pi/8)*b.r.uniform(.985,1.012); b.turned('Stone' if i%3==1 else 'Trim',x,y,[(r-.03,lo),(r,lo+.028),(r,hi-.028),(r-.03,hi)])
    b.turned('Iron',x,y,[(sh*1.10,e-.2),(sh*1.17,e-.19),(sh*1.17,e-.09),(sh*1.10,e-.08)]); b.block('Trim',(x,y,e+.15),(half*1.8,half*1.8,.30),.04,0,None,1.28); b.block('Stone',(x,y,e+.46),(half*2.6,half*2.6,.32),.045,.006)
def arch(b,c,y0,y1):
    n=11
    for i in range(n):
        A=[math.pi*(i+j)/n for j in (0,1)]; key=i==n//2; out=ARCH+(.58 if key else .42+(i%2)*.05); b.wedge('Trim',[(c+math.cos(a)*r,SPRING+math.sin(a)*r) for a,r in ((A[0],ARCH),(A[0],out),(A[1],out),(A[1],ARCH))],y0-(.06 if key else 0),y1)
    for side in (-1,1):
        z=FL; i=0
        while z<SPRING-.01:
            h=min(.46+(i%2)*.08,SPRING-z); h=SPRING-z if SPRING-z-h<.2 else h; w=.42+(.08 if i%2==0 else -.02); b.block('Trim',(c+side*(ARCH+w/2),(y0+y1)/2,z+h/2),(w,y1-y0,h),.036); z+=h; i+=1
def banner(b,x,y,z,k=.74):
    V=lambda u,h,d=0.:Vector((x+u*k,y-d*k,z+h*k)); b.block('DarkTimber',V(0,0,.16),(2.1*k,.08*k,.08*k),.012)
    for q in(-1,1): b.block('Brass',V(q*1.05,0,.16),(.13*k,.13*k,.13*k),.03)
    A,R=8,9; cl=[[V((i/A-.5)*1.7*(1-.05*r/R),-.02+(r/R)*(-3.05-.55*(1-abs(i/A-.5)*2)+.02+(b.r.uniform(-.16,.1) if r==R else 0)),.16+math.sin(i/A*14+2*r/R)*.035*(.3+r/R)) for i in range(A+1)] for r in range(R+1)]; b.another()
    for r in range(R):
        for i in range(A): b.lay('Banner',[cl[r][i],cl[r][i+1],cl[r+1][i+1],cl[r+1][i]],Vector((0,-1,0)),Vector((0,0,1)))
    def on(u,t): fi=min(max(u*A,0),A-.001); fr=min(max(t*R,0),R-.001); i,r=int(fi),int(fr); return cl[r][i].lerp(cl[r][i+1],fi-i).lerp(cl[r+1][i].lerp(cl[r+1][i+1],fi-i),fr-r)+Vector((0,-.014*k,0))
    def sewn(u0,t0,u1,t1,w,steps=9):
        d=Vector(((u1-u0)*1.7,(t1-t0)*3.3)).normalized(); sx,sy=-d.y/1.7*w/2,d.x/3.3*w/2
        for j in range(steps): P=lambda f,g:on(u0+(u1-u0)*f+sx*g,t0+(t1-t0)*f+sy*g); b.lay('Brass',[P(j/steps,-1),P((j+1)/steps,-1),P((j+1)/steps,1),P(j/steps,1)],Vector((0,-1,0)),Vector((0,0,1)))
    sewn(.07,.03,.07,.88,.05); sewn(.93,.03,.93,.88,.05); sewn(.07,.045,.93,.045,.05); sewn(.5,.22,.5,.72,.10); sewn(.32,.34,.68,.34,.08)
    ring=[(.5+.27*math.sin(a),.31-.135*math.cos(a)) for a in [(-2.0+4.0*j/10) for j in range(11)]]
    for p,q in zip(ring,ring[1:]): sewn(*p,*q,.06,1)
def flags(b,x0,x1,y0,y1):
    y=y0
    while y<y1:
        d=b.r.uniform(.8,1.25); x=x0+b.r.uniform(-.8,0)
        while x<x1: w=b.r.uniform(.8,1.75); b.block('Flag' if b.r.random()>.16 else 'DarkStone',(x+w/2,y+d/2,FL-.1+b.r.uniform(-.012,.012)),(w-.006,d-.006,.2),.016,.005); x+=w
        y+=d
def hall(samples=44):
    s=scene((CX,-14.2,.55),(CX,0,.12),46,samples); s.view_settings.view_transform='Standard'; s.view_settings.look='None'; s.render.resolution_x,s.render.resolution_y=SIZE
    mids=[CX+STEP*i for i in range(-3,4)]; b=Built(4); courses(b,CX-12,CX+12,WALL_Y,FL,FL+6.4,mids)
    for c in mids: arch(b,c,WALL_Y-.09,WALL_Y+.55)
    for i in range(-4,4): pillar(b,CX+STEP*(i+.5),WALL_Y-.62,.40,FL,FL+4.15)
    d=Built(9); courses(d,CX-12,CX+12,BACK_Y,FL,FL+4,(),True)
    for i in HANG: banner(d,CX+STEP*i,BACK_Y-.12,FL+3.05)
    b.block('Mortar',(CX,WALL_Y+.42,FL+5.2),(24,.2,3.0)); f=Built(6,1.0); flags(f,CX-10,CX+10,-11,3.2); k=Built(8)
    for y in (.98,2.12):                                                 # the trench the fire burns in
        x=CX-10
        while x<CX+10: w=k.r.uniform(.9,1.5); k.block('Trim',(x+w/2,y,FL+.075),(w-.008,.3,.19),.035,.006); x+=w
    walls=[b.made('wall'),d.made('back')]; ground=f.made('floor',.50); k.made('kerb')
    block(CX-10,CX+10,1.1,2.0,FL-.05,FL+.03,glow('coal',(1,.20,.02),.8))
    # What lights the name leaves the walls alone, so that they stay as dark as the game's.
    away=bpy.data.collections.new('walls'); [away.objects.link(o) for o in walls+[ground]]
    for o in away.collection_objects: o.light_linking.link_state='EXCLUDE'
    for o in (lamp((CX-2.5,-6.5,4.2),(CX,0,-.4),2.6,900,(1,.95,.9)),lamp((CX+7,-3,4),(CX,0,0),2,260,(.5,.68,1)),lamp((CX,-3.6,FL+.35),(CX,0,-.2),3,33,(1,.42,.12))): o.light_linking.receiver_collection=away
    for x in (-3.6,-.0,3.45,6.9,10.5): lamp((x,1.75,FL+.35),(x,3.8,FL+1.5),1.3,34,(1,.36,.08)).name='warm'
    lamp((CX,-3.2,5.2),(CX,-3.4,FL),5,95,(.62,.72,1)).name='cool'
    lamp((CX,-5,5.5),(CX,3.5,FL+2.4),6,210,(.50,.64,1)).name='cool'                                    # so that stone stays readable between the flames
    for x,p in ((.55,300),(7.4,380)): lamp((x+1.1,.9,6.6),(x,3.6,FL+1.9),.8,p,(.40,.62,1)).name='cool'
    for x in mids: lamp((x,3.9,FL+3.1),(x,4.9,FL+1.2),.5,5,(.35,.55,1)).name='cool'
    n=128; Y,X=np.mgrid[0:n,0:n]/(n-1.)
    for x,p,w in ((.5,.62,2.3),(1.9,.34,1.0),(7.2,.66,2.6),(8.9,.32,1.1)): a=np.clip(np.sin(X*math.pi),0,1)**1.5*np.clip((1-Y)*1.1,0,1)**1.2*(.72+.28*np.sin(X*21+x)); glowing(np.dstack([np.full((n,n),c) for c in (.20,.42,.95)]),a[::1],w,5.4,(x,2.2,FL+3.0),p*.5,1.5)
    for o in bpy.data.objects:
        if o.type=='LIGHT': o.visible_glossy=o.name.startswith('l')
    return s
HANG=(-2,0,2)
def places(high=HI,x0=1.12,wider=1.05):
    """Where each letter after the D goes, by measuring the word as it grows."""
    f=bpy.data.fonts.load(os.path.join(FONTS,'..','Fonts','Cinzel.ttf'),check_existing=True); out=[]
    def w(t):
        c=bpy.data.curves.new('q','FONT'); c.body=t; c.font=f; c.size=high/.7; c.space_character=wider; o=bpy.data.objects.new('q',c); bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.update(); xs=[v[0] for v in o.bound_box]; r=(min(xs),max(xs)); bpy.data.objects.remove(o); return r
    t='EEPFALL'
    for i in range(7): lo,_=w(t[i]); _,hi=w(t[:i+1]); own=w(t[i]); out.append((t[i],x0+hi-(own[1]-own[0])-lo-0.0))
    return out
def put(ch,x,m,z=0.,rot=(0,0,0),y=0.): o=words(ch,m,HI,(x,y,FL+z),.11,1.0,'LEFT'); o.rotation_euler=(math.pi/2+rot[0],rot[1],rot[2]); return o
def streak(x,z): 
    m=glow('sk',(.75,.80,.95),.5)
    for i in range(5): tube([(x-.14+.07*i,.05,z+k*.5) for k in range(6)],[.013,.012,.009,.006,.003,.001],m,6)
def ease(t): t=max(0,min(1,t)); return t*t*(3-2*t)
def save(s,n):
    t=time.time(); s.render.image_settings.file_format='PNG'; s.render.image_settings.color_mode='RGB'; s.render.image_settings.compression=30; s.render.filepath=f'{WORK}/frames/{n:04d}.png'; bpy.ops.render.render(write_still=True); print('made',n,round(time.time()-t,1),flush=True)
def bed(n,t):
    """Looking down into a fire."""
    Y,X=np.mgrid[0:n,0:n]; X=X/n*2-1; Y=Y/n*2-1; r=np.hypot(X,Y); w=.5*(fbm(X*3+9,Y*3-t,4)-.5); v=fbm(X*4.2+w*4+3,Y*4.2+w*4+t*1.6,5); l=1-np.abs(2*fbm(X*3.1+w*3-t*.7,Y*3.1+31+t*.5,4)-1)
    v=np.clip(.30+(v-.45)*2.2+(l-.7)*1.6+(.75-r)*.75,0,1.1); st=[(0,(.10,.006,0)),(.2,(.42,.03,.002)),(.45,(.93,.17,.012)),(.72,(1,.42,.05)),(1.1,(1,.74,.24))]; return np.dstack([np.interp(v,[q for q,_ in st],[c[i] for _,c in st]) for i in range(3)]),np.clip((1-r)/.12,0,1)
def soft(c,a): x=np.abs(np.linspace(-1,1,a.shape[1])); q=np.clip((1-x)/.34,0,1); return c,a*(q*q*(3-2*q))[None]
def swap(node,rgb_,a):
    old=node.image; node.image=picture(rgb_,a,'now'); bpy.data.images.remove(old)
def film(part,lo,hi,step=1):
    """Frames lo to hi of the fall, or of the forging at the bottom."""
    os.makedirs(WORK+'/frames',exist_ok=True)
    if part=='fall':
        s=shaft(); s.view_settings.view_transform='Standard'; s.view_settings.look='None'; s.render.resolution_x,s.render.resolution_y=SIZE; s.cycles.samples=40; s.render.use_persistent_data=True; cam=s.camera; cam.data.lens=22; rnd=random.Random(6)
        for o in list(bpy.data.objects):
            if o.type=='LIGHT' and o.data.type=='AREA': o.parent=cam; o.location=(0,0,1); o.rotation_euler=(0,0,0); o.data.energy=40
            if o.type=='LIGHT' and o.data.type=='POINT': fire=o; o.data.energy=2600; o.data.color=(1,.36,.08)
            if o.type=='MESH' and any(m and m.name.startswith(('e','e2')) for m in o.data.materials): bpy.data.objects.remove(o)
        e=glow('e3',(1,.36,.05),1.5)
        for _ in range(150): a=rnd.uniform(0,6.28); q=rnd.uniform(.5,2.7); bpy.ops.mesh.primitive_ico_sphere_add(radius=rnd.uniform(.006,.019),subdivisions=1,location=(math.cos(a)*q,math.sin(a)*q,-rnd.uniform(3,33))); bpy.context.object.data.materials.append(e)
        w=firewall(0,7.6,(0,0),1.0,n=32,seed=1); w.rotation_euler=(-math.pi/2,0,0); w.location=(0,0,-33.55); node=next(n for n in w.data.materials[0].node_tree.nodes if n.type=='TEX_IMAGE')
        N=FALL
        for f in range(N+1): t=f/N; cam.location=(.25*math.sin(t*5),.18*math.cos(t*4),-31.6*(.10*t+.90*t**2.7)); cam.rotation_euler=(.05*math.sin(t*6),.04*math.cos(t*7),.75*t); cam.keyframe_insert('location',frame=f); cam.keyframe_insert('rotation_euler',frame=f)
        s.render.use_motion_blur=True; s.render.motion_blur_shutter=.5
        for f in range(lo,hi,step): swap(node,*bed(640,f/FR*1.4)); fire.data.energy=2600*(1+.12*math.sin(f*1.1)+.08*math.sin(f*2.7)); s.frame_set(f); s.view_settings.exposure=max(0,f-N+8)*.05-max(0,1-f/14)*5; save(s,f)
    else:
        s=hall(44); si,go,le,br=metals(); P=places(); s.camera.location.y=-15.5; s.camera.location.x=CX+.17
        def range_(m): return next(n for n in m.node_tree.nodes if n.type=='MAP_RANGE' and not n.clamp)
        def temper(r,low,high): r.inputs['From Max'].default_value=low; r.inputs['From Min'].default_value=high
        blade=heat(metal('bl',(.97,.96,.94),.20,.18,bump=.05),0,1,1.0,.40); vine=heat(metal('vi',(.93,.92,.90),.28,.55),0,1,1.0,.40); rb,rv=range_(blade),range_(vine)
        for x in(-1,3.4,8): lamp((x,1.1,FL+.7),(x,-4,FL+.5),1.6,1,(1,.42,.12)).name='fire'
        lamp((-.6,-1.2,FL+.35),(0,0,0),.3,0,(1,.5,.15),'POINT').name='strike'
        fires=[o for o in bpy.data.objects if o.name.startswith('fire')]; strike=next(o for o in bpy.data.objects if o.name.startswith('strike')); walls=[]
        for i,x in enumerate((-3.2,.3,3.8,7.3,10.4)): w=firewall(1.5+.12*(i%2),4.6,(x,FL+2.25),1.0,n=32,seed=1); walls.append(next(n for n in w.data.materials[0].node_tree.nodes if n.type=='TEX_IMAGE'))
        letters=[]
        for i,(ch,x) in enumerate(P): m=heat(metal('h%d'%i,(.95,.94,.92),.22,.25,bump=.05),0,1,1.0,.30); letters.append((put(ch,x,m),range_(m)))
        rnd=random.Random(3); air=[]; em=glow('air',(1,.38,.06),1.5)
        for _ in range(70): bpy.ops.mesh.primitive_ico_sphere_add(radius=rnd.uniform(.008,.02),subdivisions=1); o=bpy.context.object; o.data.materials.append(em); air.append((o,rnd.uniform(CX-7,CX+7),rnd.uniform(-1.6,1.2),rnd.uniform(0,4.6),rnd.uniform(.5,1.2),rnd.uniform(0,6)))
        fly=[(rnd.gauss(0,1.7),-abs(rnd.gauss(.4,.6)),abs(rnd.gauss(3.6,1.7)),rnd.uniform(.007,.014)) for _ in range(150)]; hot=glow('fl',(1,.42,.07),2.0); fixed=set(bpy.data.objects); home=s.camera.location.copy(); level=s.camera.rotation_euler.to_quaternion(); down=(Vector((CX,-3.2,FL))-(home+Vector((0,4.2,7.2)))).to_track_quat('-Z','Y')
        for f in range(lo,hi,step):
            for o in [o for o in bpy.data.objects if o not in fixed]: me=o.data; bpy.data.objects.remove(o); bpy.data.meshes.remove(me)
            T=(f-HIT)/FR; d=9.0*max(0,(HIT-f)/8) if f<HIT else 0
            k=ease((T-.15)/2.6); temper(rb,-1.35-.25*k,5.4-4.78*k); k=ease((T-.5)/2.4); temper(rv,-1.3-.3*k,5.0-5.75*k)
            if f>=HIT-8: emblem(blade,go,le,vine,0 if f<HIT+4 else 90*ease((f-HIT-4)/38),drop=d)
            if HIT-8<=f<HIT: streak(-.62,1.5+d)
            if 0<=T<1.2:
                for vx,vy,vz,r in fly:
                    z=FL+vz*T-4.9*T*T
                    if z>FL: v=Vector((vx,vy,vz-9.8*T))*.024; p=Vector((-.62+vx*T,-.1+vy*T,z)); tube([p-v,p],[.003,r*(1.25-T)],hot,5)
            for i,(o,r) in enumerate(letters): t=T-.45-i*.15; o.location.z=FL-2.2*(1-ease(t/.34)); c=ease((t-.25)/1.5); temper(r,FL-.1-3.3*c,FL+6-7.8*c)
            sink=1-ease((f+SETTLE)/56)
            for i,n in enumerate(walls): swap(n,*soft(*flames(n=400,seed=1+i,tall=.40+1.05*sink,wide=1.25+.4*sink,t=(f+i*37)/FR*1.15,deep=.52+.12*sink)))
            fl=(.9+.18*math.sin(f*.7)+.1*math.sin(f*1.9))*(1+1.2*sink)
            for o in fires: o.data.energy=150*fl
            strike.data.energy=260*max(0,1-T/.4) if T>=0 else 0
            for o,x,y,z,v,ph in air: q=(z+v*(f+40)/FR)%4.6; o.location=(x+.22*math.sin(q*2.2+ph),y,FL+q); o.scale=[max(.01,min(1,q*3)*(1-q/4.6))]*3
            q=max(0,1-(f-HIT)/11)*.09 if f>=HIT else 0; w=(1-min(1,max(0,(f+SETTLE)/46)))**3; s.camera.location=home+Vector((q*math.sin(f*2.3),.007*f+4.2*w,q*math.cos(f*3.1)+7.2*w)); s.camera.rotation_euler=level.slerp(down,w).to_euler(); s.view_settings.exposure=0; save(s,FALL+SETTLE+f)
FROM,TO=38,116                                      # the fire is seen between these
def speed(g): return 3.6-2.5*ease((g-66)/36)        # how fast it rushes past, slowing to the pace of the hall's own flames
def gone(g):
    n=math.floor(g); return (sum(speed(k) for k in range(50,n))-sum(speed(k) for k in range(n,50)))/30+speed(g)/30*(g-n)
HOT=[(0,(.10,.004,0)),(.16,(.38,.02,.002)),(.38,(.86,.12,.008)),(.66,(1,.36,.03)),(.95,(1,.62,.14)),(1.25,(1,.86,.45))]
def rush(g):
    """The fire as you fall through it: its colours, and how much of the view it covers."""
    W,H=SIZE; Y,X=np.mgrid[0:H//2,0:W//2]; X=(X+.5)/(H//2)-W/H/2; Y=.5-(Y+.5)/(H//2)
    vy=-7*ease((g-59)/42)**1.25                      # what you fall towards: the middle of the view, then far below it as the view tilts up
    d=.55+abs(vy); r=np.hypot(X,Y-vy)+.02; v=np.log(r/d)*d; dens=0
    def streaks(u,S): w=u+.30*(fbm(u*2.1+3,v*1.1-S*.9,3)-.5); n=fbm(w*4.2+11,v*1.25-S*1.5,4); l=1-np.abs(2*fbm(w*3.4+40,v*.95-S*1.35,4)-1); return .42+(n-.47)*1.9+(l-.68)*1.5
    up,dn=np.arctan2(X,Y-vy),np.arctan2(X,vy-Y); side=np.clip((np.abs(up)-1.5)/.9,0,1); side=side*side*(3-2*side); round_=vy>-.75   # no seam straight below the middle
    for k in range(5):
        S=gone(g+(k-2)*.14); m=streaks(up*d,S); dens=dens+((m*(1-side)+streaks(dn*d+77,S)*side) if round_ else m)/5
    far=np.clip(r/.50,0,1); far=far*far*(3-2*far); dens=.80+(dens-.80)*far      # what you fall towards is one glow, not a point
    shut,open_=ease((g-FROM)/38),ease((g-76)/(TO-76)); near=np.hypot(X*.75,Y)
    lift=(near-.55)*1.5*(1-shut)-(Y+.5)*1.1*open_-(1-shut)*1.55-open_*1.75+.62*min(shut,1-open_)
    e=dens+lift; a=np.clip(e/.42,0,1); a=a*a*(3-2*a); a=np.maximum(a,min(ease((g-60)/6),1-ease((g-79)/9))); q=np.clip(np.minimum(.12+dens*.95,e*1.05),0,1.12); return np.dstack([np.interp(q,[z for z,_ in HOT],[c[i] for _,c in HOT])**(1/2.2) for i in range(3)]),a
def big(a):
    W,H=SIZE
    a=np.pad(a,((1,1),(1,1))+((0,0),)*(a.ndim-2),'edge'); y=np.clip((np.arange(H)+.5)/2-.5+1,0,None); x=(np.arange(W)+.5)/2-.5+1; yi,xi=np.floor(y).astype(int),np.floor(x).astype(int); fy=(y-yi).reshape(-1,1,*[1]*(a.ndim-2)); fx=(x-xi).reshape(1,-1,*[1]*(a.ndim-2)); t=a[yi][:,xi]*(1-fx)+a[yi][:,xi+1]*fx; b=a[yi+1][:,xi]*(1-fx)+a[yi+1][:,xi+1]*fx; return t*(1-fy)+b*fy
def through(lo,hi):
    """Lays the fire you fall through over the end of the fall and the start of the hall."""
    for g in range(lo,hi):
        c=load(f'{WORK}/frames/{g:04d}.png')[...,:3]
        if FROM<=g<TO: f,a=rush(g); a=big(a)[...,None]; c=c*(1-a)+big(f)*a
        keep(np.dstack([c,np.ones(c.shape[:2])]),f'{WORK}/film/{g:04d}.png'); print('made',g,flush=True)
def join():
    files=sorted(glob.glob(WORK+'/film/*.png')); assert len(files)==FALL+SETTLE+LAST,len(files); bpy.ops.wm.read_factory_settings(use_empty=True); s=bpy.context.scene; s.render.fps=FR; s.render.resolution_x,s.render.resolution_y=SIZE; s.render.resolution_percentage=100; s.view_settings.view_transform='Standard'; s.frame_start=1; s.frame_end=len(files); s.sequencer_colorspace_settings.name='sRGB'
    strip=s.sequence_editor_create().strips.new_image('f',files[0],1,1)
    for f in files[1:]: strip.elements.append(os.path.basename(f))
    strip.frame_final_duration=len(files); s.render.image_settings.media_type='VIDEO'; s.render.image_settings.file_format='FFMPEG'; f=s.render.ffmpeg; f.format='MPEG4'; f.codec='H264'; f.constant_rate_factor='PERC_LOSSLESS'; f.ffmpeg_preset='BEST'; f.gopsize=15; f.audio_codec='NONE'; out=os.path.join(GAME,'Resources','UI','Opening','Opening.mp4'); os.makedirs(os.path.dirname(out),exist_ok=True); s.render.filepath=out; bpy.ops.render.render(animation=True); print('made',out,os.path.getsize(out))

# ---------------------------------------------------------------- The name on the main menu
def solid(o,fatter=.026,grain_=.010):
    """A letter as one lump of metal: a little fatter all round and its edges worn soft, with no corner folding over itself."""
    c=o.data; c.offset=0; c.bevel_depth=0; c.resolution_u=24; bpy.context.view_layer.update()
    me=bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); n=bpy.data.objects.new('letter',me); n.location=o.location; n.rotation_euler=o.rotation_euler; bpy.context.scene.collection.objects.link(n); bpy.data.objects.remove(o)
    r=n.modifiers.new('r','REMESH'); r.mode='VOXEL'; r.voxel_size=grain_; r.use_smooth_shade=True
    d=n.modifiers.new('d','DISPLACE'); d.strength=fatter; d.mid_level=0
    k=n.modifiers.new('k','SMOOTH'); k.factor=.5; k.iterations=6
TITLE=(850,380)                                     # its size on a 1080p screen; MainMenu puts its corner at (30, 0)
def title():
    """The name as the start-up forges it, its feet still warm, lit by the same hall but with the hall itself left out (0.20.6)."""
    w,h=758,278; s=hall(64); si,go,le,br=metals(); P=places()
    def temper(q,low,high): r=next(n for n in q.node_tree.nodes if n.type=='MAP_RANGE' and not n.clamp); r.inputs['From Max'].default_value=low; r.inputs['From Min'].default_value=high; return q
    blade=temper(heat(metal('bl',(.97,.96,.94),.20,.18,bump=.05),0,1,1.0,.40),-1.6,1.0); vine=temper(heat(metal('vi',(.93,.92,.90),.28,.55),0,1,1.0,.40),-1.6,-.35)
    for x in(-1,3.4,8): lamp((x,1.1,FL+.7),(x,-4,FL+.5),1.6,150,(1,.42,.12))
    for i,x in enumerate((-3.2,.3,3.8,7.3,10.4)): firewall(1.5+.12*(i%2),4.6,(x,FL+2.25),1.0,n=256,seed=1+i,tall=.40,wide=1.25,deep=.52)
    for o in bpy.data.objects:
        if o.type=='MESH': o.visible_camera=False
    emblem(blade,go,le,vine); ball_=next(o for o in bpy.data.objects if o.name.startswith('Icosphere') and abs(o.location.z-1.42)<.01); k=ball_.modifiers.new('k','SUBSURF'); k.levels=k.render_levels=2
    for p in ball_.data.polygons: p.use_smooth=True
    for i,(ch,x) in enumerate(P): solid(put(ch,x,temper(heat(metal('h%d'%i,(.95,.94,.92),.22,.25,bump=.05),0,1,1.0,.30),FL-.75,FL+.55)))
    s.camera.location=(CX+.10,-15.5,.35); s.camera.rotation_euler=(Vector((CX+.10,0,.06))-s.camera.location).to_track_quat('-Z','Y').to_euler(); s.camera.data.lens=36*15.5/(2*5.15)
    s.render.film_transparent=True; s.render.resolution_x,s.render.resolution_y=w*2,h*2; s.render.image_settings.file_format='PNG'; s.render.image_settings.color_mode='RGBA'; s.render.filepath=WORK+'/name.png'; bpy.ops.render.render(write_still=True)
    i=bpy.data.images.load(WORK+'/name.png'); i.colorspace_settings.name='Non-Color'; q=np.empty(w*h*16,np.float32); i.pixels.foreach_get(q); q=q.reshape(h*2,w*2,4)[::-1]
    W,H=TITLE; name=np.zeros((H*2,W*2,4)); name[68:68+h*2,140:140+w*2]=q; Y,X=np.mgrid[0:H*2,0:W*2]/2.
    # Laid together as light adds up, because that is how the game mixes: a faint glow mixed as a picture editor does comes out far too bright there.
    lin=lambda c: np.where(c<=.04045,c/12.92,((np.maximum(c,.04045)+.055)/1.055)**2.4); back_=lambda c: np.where(c<=.0031308,c*12.92,1.055*np.maximum(c,.0031308)**(1/2.4)-.055); dark=lambda a: 1-(1-np.clip(a,0,1))**2.2
    r=np.clip(np.hypot((X-165)/165,(Y-282)/95),0,1); glow_=.20*(1-r*r*(3-2*r))**1.5; P=lin(glow_[...,None]*np.array((1,.40,.08))); A=dark(glow_)                # what the hot foot throws on the dark
    word=u.Sheet(W,H,0,0); u.engrave(word,[[(x+295,y+161.6) for x,y in l] for l in u.lettering('PROJECT',19.,1.75)],.3)
    for c,a in ((np.zeros(3),dark(np.roll(u.blur(name[...,3],3.5),6,0)*.8)),(lin(name[...,:3]),name[...,3]),(lin(u.rgb('#c9bfb2')),word.alpha())): P=P*(1-a[...,None])+c*a[...,None]; A=A*(1-a)+a
    u.save('Title.png',np.dstack([np.where(A[...,None]>1e-4,back_(np.clip(P/np.maximum(A[...,None],1e-4),0,1)),0),A]))
if __name__=='__main__':
    a=sys.argv[sys.argv.index('--')+1:]; os.makedirs(WORK,exist_ok=True)
    if a[0]=='film': film(a[1],int(a[2]),int(a[3]),int(a[4]) if len(a)>4 else 1)
    elif a[0]=='through': through(int(a[1]),int(a[2]))
    else: dict(icon=icon,pointer=pointer,join=join,title=title)[a[0]]()
