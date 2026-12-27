"""Star River. python render.py 0.5 3.3 5 7 10 L3 to check, python render.py 1.5 final to encode both silent plates, or journey for just the flight. Needs Python 3, numpy, moderngl, opencv-python, FFmpeg."""
from valley import camera,terrain,current,lamps,bed,halfwidth
from pathlib import Path
import os,sys,subprocess,time,math,cv2,moderngl as gl,numpy as np
root=Path(__file__).resolve().parent
artdir=Path(os.environ.get('RIVER_ART',root))
artdir.mkdir(parents=True,exist_ok=True)
ff=os.environ.get('RAM_FF','ffmpeg')
scale=float(sys.argv[1])
W,H=int(1920*scale),int(1080*scale)
def load(f):return (root/f).read_text(encoding='utf-8')
ctx=gl.create_standalone_context(require=330)
print('Rendering via',ctx.info['GL_RENDERER'],W,H,flush=True)
common=load("base.glsl")+load('journey.glsl')
flat='in vec2 vertex;out vec2 uv;void main(){uv=vertex*.5+.5;gl_Position=vec4(vertex,0.,1.);}'
quad=ctx.buffer(np.array([[-1,-1],[1,-1],[-1,1],[1,1]],'f').tobytes())
def program(vs,fs):
    return ctx.program(vertex_shader=common+vs,fragment_shader=common+fs)
def rect(program):return ctx.vertex_array(program,[(quad,"2f","vertex")])
bg=program(flat,load('sky.frag'))
b=rect(bg)
lake=program(flat,load('lake.frag'))
bank=rect(lake)
final=program(flat,load('post.frag'))
post=rect(final)
def geometry(name,model,layout):
    p=program(load(name+'.vert'),load(name+'.frag'))
    v,i=model()
    vao=ctx.vertex_array(p,[(ctx.buffer(v.tobytes()),*layout)],index_buffer=ctx.buffer(i.tobytes()))
    return p,vao
cliff,rocks=geometry('cliff',terrain,('3f 3f 3f','pos','norm','strata'))
water,channel=geometry('current',current,('3f 2f','xzu','sw'))
spots=lamps()
suture=program(load('silk.vert'),load('silk.frag'))
z=np.linspace(-51,160,1480,dtype='f');x,d=bed(z)
s=np.cumsum(np.sqrt(1.+d*d)*np.diff(z,prepend=z[0]))
guide=np.stack((x,z,halfwidth(z,d),s),axis=1).astype('f')
rows=np.c_[np.repeat(guide,2,axis=0),np.tile([-1,1],z.size)].astype('f')
silk=ctx.vertex_array(suture,[(ctx.buffer(rows.tobytes()),'4f 1f','section','along')])
reach=ctx.texture((z.size,1),4,guide.tobytes(),dtype='f4')
reach.repeat_x=False
dust=program(load('motes.vert'),load('motes.frag'))
sparks=rect(dust)
dust["reach"]=1
lamp=program(load('lamp.vert'),load('lamp.frag'))
candles=rect(lamp)
# The same straight-alpha silk artwork continues into Unity's live result page.
rgba=cv2.cvtColor(cv2.imread(str(root.parents[1]/'Assets/Resources/RiverLantern.png'),
                              cv2.IMREAD_UNCHANGED),cv2.COLOR_BGRA2RGBA)
paper=ctx.texture((rgba.shape[1],rgba.shape[0]),4,rgba.tobytes())
paper.build_mipmaps()
paper.repeat_x=paper.repeat_y=False
lamp['silkLamp']=2
flight=program(load('flight.vert'),load('flight.frag'))
grid=np.stack([np.repeat(np.linspace(0,1,132),2),np.tile([-1,1],132)],1).astype('f')
trails=ctx.vertex_array(flight,[(ctx.buffer(grid.tobytes()),'2f','grid')])
tex=ctx.texture((W,H),4,dtype='f2')
tex.repeat_x=tex.repeat_y=False
fb=ctx.framebuffer([tex],ctx.depth_renderbuffer((W,H)))
out=ctx.simple_framebuffer((W,H),components=3)
# Integrate a short exposure during the two fast bends. No temporal filtering of names.
acc=ctx.framebuffer([ctx.texture((W,H),4,dtype="f2")])
copy=program(flat,"uniform sampler2D src;in vec2 uv;out vec4 frag;void main(){frag=texture(src,uv);}")
resolve=rect(copy)
# Approved pace, in 30 Hz frames from the host click. Sample the camera,
# water, lights and trails in scene time, never interpolate finished images.
playhead=np.array([0,67,75,102,268,294,375,390,437,448,467,477,542],float)
scene=np.array([0,67,75,96,226,246,302,312,329,338,353,361,408],float)
speeds=np.diff(scene)/np.diff(playhead)
slopes=np.r_[speeds[0],2/(1/speeds[:-1]+1/speeds[1:]),speeds[-1]]
def scene_time(seconds):
    n=seconds*30
    i=max(0,min(len(speeds)-1,np.searchsorted(playhead,n,side='right')-1))
    length=playhead[i+1]-playhead[i]
    x=(n-playhead[i])/length
    return (scene[i]+(3-2*x)*x*x*(scene[i+1]-scene[i])
            +length*x*(1-x)*((1-x)*slopes[i]-x*slopes[i+1]))/30

def exposure(clock,loop,weight):
    elapsed=scene_time(clock) if not loop else 15.
    cam=camera(elapsed)
    for p in [bg,cliff,water,suture,dust,lamp,flight,lake,final]:
        if 't' in p:p['t']=elapsed
        if 'hold' in p:p['hold']=int(loop)
        # The live result loop starts at focus, 1.9 s before the handoff.
        if 'clockS' in p:p['clockS']=(clock if loop else clock-419/30)*math.tau/10.
        if 'eye' in p:p['eye']=tuple(cam[:3])
        if 'lens' in p:p['lens']=tuple(cam[3:])
        if 'buoy' in p:p['buoy'].write(spots.tobytes())
    fb.use()
    ctx.disable(gl.DEPTH_TEST|gl.BLEND)
    fb.clear()
    if not loop:
        b.render(gl.TRIANGLE_STRIP)
        ctx.enable(gl.DEPTH_TEST)
        rocks.render(gl.TRIANGLES)
        channel.render(gl.TRIANGLES)
    ctx.enable(gl.BLEND)
    ctx.blend_func=gl.ONE,gl.ONE
    fb.depth_mask=False
    reach.use(1)
    if not loop:silk.render(gl.TRIANGLE_STRIP,instances=209)
    ctx.disable(gl.DEPTH_TEST)
    if elapsed>10.92:
        ctx.blend_func=gl.SRC_ALPHA,gl.ONE_MINUS_SRC_ALPHA
        bank.render(gl.TRIANGLE_STRIP)
        ctx.blend_func=gl.ONE,gl.ONE
    sparks.render(gl.TRIANGLE_STRIP,instances=1200 if loop else 7300)
    if not loop and elapsed>8.12:
        if elapsed>10.85:trails.render(gl.TRIANGLE_STRIP,instances=40)
        # Leave the landscape's depth in alpha for post-process ridge lighting.
        ctx.blend_func=gl.ONE,gl.ONE_MINUS_SRC_ALPHA,gl.ZERO,gl.ONE
        paper.use(2)
        candles.render(gl.TRIANGLE_STRIP,instances=8)
    fb.depth_mask=True
    ctx.disable(gl.BLEND)
    tex.build_mipmaps(0,6)
    acc.use()
    ctx.enable(gl.BLEND)
    ctx.blend_func=gl.ONE,gl.ONE
    final['exposure']=weight
    tex.use()
    post.render(gl.TRIANGLE_STRIP)
    ctx.disable(gl.BLEND)
def frame(clock,loop=False):
    acc.use()
    acc.clear()
    if not loop and 3.09<scene_time(clock)<8.36 and sys.argv[2] in ('final','journey'):
        for n in range(4):exposure(clock+(n-1.5)*.0044,loop,.25)
    else:exposure(clock,loop,1.)
    out.use()
    acc.color_attachments[0].use()
    resolve.render(gl.TRIANGLE_STRIP)
    return out.read(components=3,alignment=1)
def args():
    return [ff,'-y','-loglevel','error','-f','rawvideo','-s',f'{W}x{H}','-pixel_format','rgb24','-framerate','30','-i','-']
if sys.argv[2] in ('final','journey'):
    for loop,stem,frames in [(False,'RiverJourney',476),(True,'RiverLanterns',300)]:
        if loop and sys.argv[2]=='journey':continue
        cmd=args()+['-vf','scale=1920:1080:flags=lanczos:out_color_matrix=bt709,format=yuv420p','-c:v','libx264','-crf','15','-preset','fast','-profile:v','baseline','-bf','0','-level:v','4.1','-g','30','-maxrate','24M','-bufsize','32M','-colorspace','bt709','-color_trc','bt709','-color_primaries','bt709','-movflags','+faststart','-an',str(artdir/(stem+'.mp4'))]
        start=time.time()
        with subprocess.Popen(cmd,stdin=subprocess.PIPE) as enc:
            for i in range(frames):
                enc.stdin.write(frame(i/30.,loop))
                if i%60==0:print(stem,i,round(time.time()-start,1),flush=True)
        assert enc.returncode==0
else:
    for clock in sys.argv[2:]:
        subprocess.run(args()+['-q:v','1','-frames:v','1',str(artdir/('shot'+clock+'.jpg'))],input=frame(float(clock.lstrip('L')),clock.startswith('L')),check=True)
