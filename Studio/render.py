"""Render the Three Suns plate and the looping winner background. Usage: python render.py 1 [frames in seconds, prefix L for loop] / weave (opening only) / final."""
from pathlib import Path
import os,sys,subprocess,time,math,moderngl as gl,numpy as np
from loom import sculpt
from leap import Leap
from ranges import profiles_texture
from pines import strokes
root=Path(__file__).resolve().parent
ff=os.environ.get('RAM_FF','ffmpeg')
scale=float(sys.argv[1])
W,H=int(1920*scale),int(1080*scale)
def load(f):return (root/f).read_text(encoding='utf-8')
ctx=gl.create_standalone_context(require=330)
print('Rendering via',ctx.info['GL_RENDERER'],W,H,flush=True)
common=load("base.glsl")+"#define THREE_SUNS\n"+load("stage.glsl")
ranges=profiles_texture()
relief=ctx.texture((ranges.shape[1],ranges.shape[0]),4,ranges.tobytes(),dtype='f4')
relief.repeat_x=relief.repeat_y=False
relief.filter=(gl.LINEAR,gl.LINEAR)
flat='in vec2 vertex;out vec2 uv;void main(){uv=vertex*.5+.5;gl_Position=vec4(vertex,0.,1.);}'
quad=ctx.buffer(np.array([[-1,-1],[1,-1],[-1,1],[1,1]],'f').tobytes())
def program(vs,fs):
    return ctx.program(vertex_shader=common+vs,fragment_shader=common+fs)
def rect(program):return ctx.vertex_array(program,[(quad,"2f","vertex")])
bg=program(flat,load('land.frag'))
b=rect(bg)
pine=program(load('pines.vert'),load('pines.frag'))
grove=ctx.vertex_array(pine,[(ctx.buffer(strokes().tobytes()),'2f 2f 1f','anchor','mark','ink')])
final=program(flat,load('post.frag'))
post=rect(final)
body=program(load('stag.vert'),load('stag.frag'))
v,i=sculpt()
leap=Leap(v)
skin=ctx.buffer(v.tobytes(),dynamic=True)
ram=ctx.vertex_array(body,[(skin,'3f 3f 3f 2f','pos','axis','uvr','style')],index_buffer=ctx.buffer(i.tobytes()))
thread=program(load('thread.vert'),load('thread.frag'))
u=np.repeat(np.linspace(0,1,1192),2)
grid=np.stack([u,np.tile([-1,1],len(u)//2)],1).astype('f')
yarn=ctx.vertex_array(thread,[(ctx.buffer(grid.tobytes()),'2f','grid')])
dust=program(load("spark.vert"),load("spark.frag"))
sparks=rect(dust)
tex=ctx.texture((W,H),4,dtype='f2')
tex.repeat_x=tex.repeat_y=False
fb=ctx.framebuffer([tex],ctx.depth_renderbuffer((W,H)))
out=ctx.simple_framebuffer((W,H),components=3)
def draw(group,count):
    dust["pass"]=group
    sparks.render(mode=gl.TRIANGLE_STRIP,instances=count)
def frame(clock,loop=False):
    for p in [bg,thread,body,dust,final,pine]:
        if "t" in p:p["t"]=clock if not loop else 0.
        if 'mode' in p:p['mode']=int(loop)
        if "clockS" in p:p["clockS"]=clock*math.tau/10.
    relief.use(1)
    for p in (bg,thread,dust,pine):
        if "relief" in p:p["relief"]=1
    fb.use()
    ctx.disable(gl.DEPTH_TEST|gl.BLEND)
    fb.clear()
    b.render(gl.TRIANGLE_STRIP)
    ctx.enable(gl.BLEND)
    ctx.blend_func=gl.ONE,gl.ONE
    if not loop and clock>4.1:
        ctx.blend_func=gl.SRC_ALPHA,gl.ONE_MINUS_SRC_ALPHA
        grove.render(gl.TRIANGLES)
        ctx.blend_func=gl.ONE,gl.ONE
    draw(0,386 if loop else 624)
    if loop:draw(1,2080)
    if not loop and clock<7.55:
        thread['pass']=0
        yarn.render(gl.TRIANGLE_STRIP,instances=144)
    for n in range(3):
        if loop and n!=2 or not loop and (clock<[7.18,8.55,9.86][n]):continue
        if loop:
            skin.write(v.tobytes())
        else:
            posed, placement, carriage = leap.sample(n,clock)
            skin.write(posed.tobytes())
        for p in (body,thread,dust):
            p['actor']=n
            if not loop:
                p['placement']=placement
                p['carriage']=carriage
        ctx.enable(gl.BLEND)
        thread['pass']=1
        yarn.render(gl.TRIANGLE_STRIP,instances=279 if n==2 else 83)
        ctx.blend_func=gl.SRC_ALPHA,gl.ONE_MINUS_SRC_ALPHA
        ctx.enable(gl.DEPTH_TEST)
        ram.render(gl.TRIANGLE_STRIP)
        ctx.disable(gl.DEPTH_TEST)
        ctx.blend_func=gl.ONE,gl.ONE
        ctx.enable(gl.BLEND)
        thread['pass']=2
        yarn.render(gl.TRIANGLE_STRIP,instances=168)
        if n==2 and not loop:
            ctx.enable(gl.BLEND)
            draw(2,830)
    ctx.disable(gl.BLEND)
    tex.build_mipmaps(0,6)
    out.use()
    tex.use()
    post.render(gl.TRIANGLE_STRIP)
    return out.read(components=3,alignment=1)
def args():
    return [ff,'-y','-loglevel','error','-f','rawvideo','-s',f'{W}x{H}','-pixel_format','rgb24','-framerate','30','-i','-']
if sys.argv[2] in ('weave','final'):
    for loop,stem,frames in [(False,'FirstWeave',510),(True,'FirstSunrise',300)]:
        if loop and sys.argv[2]=='weave':break
        cmd=args()+['-vf','scale=1920:1080:flags=lanczos:out_color_matrix=bt709,format=yuv420p','-c:v','libx264','-crf','15','-preset','fast','-profile:v','baseline','-bf','0','-level:v','4.1','-g','30','-maxrate','24M','-bufsize','32M','-colorspace','bt709','-color_trc','bt709','-color_primaries','bt709','-movflags','+faststart','-an',str(root/(stem+'.mp4'))]
        start=time.time()
        with subprocess.Popen(cmd,stdin=subprocess.PIPE) as enc:
            for i in range(frames):
                enc.stdin.write(frame(i/30.,loop))
                if i%60==0:print(stem,i,round(time.time()-start,1),flush=True)
        assert enc.returncode==0
else:
    for clock in sys.argv[2:]:
        subprocess.run(args()+['-q:v','1','-frames:v','1',str(root/('shot'+clock+'.jpg'))],input=frame(float(clock.lstrip('L')),clock.startswith('L')),check=True)
