"""Five blessings. python render.py 1 5 9 13 16 L4 for art checks, 1.5 final for the two plates. Needs numpy moderngl fonttools mapbox-earcut ffmpeg."""
from palace import Palace
from pathlib import Path
import os,sys,subprocess,time,math,moderngl as gl,numpy as np
root=Path(__file__).resolve().parent
ff=os.environ.get('RAM_FF','ffmpeg')
scale=float(sys.argv[1])
W,H=int(1920*scale),int(1080*scale)
def load(f):return (root/f).read_text(encoding='utf-8')
ctx=gl.create_standalone_context(require=330)
print('Rendering via',ctx.info['GL_RENDERER'],W,H,flush=True)
common=load("common.glsl")+load('stage.glsl')
flat='in vec2 vertex;out vec2 uv;void main(){uv=vertex*.5+.5;gl_Position=vec4(vertex,0.,1.);}'
quad=ctx.buffer(np.array([[-1,-1],[1,-1],[-1,1],[1,1]],'f').tobytes())
def program(vs,fs):
    return ctx.program(vertex_shader=common+vs,fragment_shader=common+fs)
def rect(program):return ctx.vertex_array(program,[(quad,"2f","vertex")])
bg=program(flat,load('sky.frag'))
b=rect(bg)
final=program(flat,load('post.frag'))
post=rect(final)
body=program(load('palace.vert'),load('palace.frag'))
v,i=Palace().mesh()
house=ctx.vertex_array(body,[(ctx.buffer(v.tobytes()),'3f 3f 4f','position','normal','attr')],index_buffer=ctx.buffer(i.tobytes()))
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
def frame(clock,loop=False):
    for p in [bg,thread,body,dust,final]:
        if "t" in p:p["t"]=clock if not loop else 22.
        if "hold" in p:p["hold"]=int(loop)
        if "clockS" in p:p["clockS"]=(clock if loop else clock-15)*math.tau/10.
    fb.use()
    ctx.disable(gl.DEPTH_TEST|gl.BLEND)
    fb.clear()
    b.render(gl.TRIANGLE_STRIP)
    ctx.enable(gl.BLEND)
    ctx.blend_func=gl.SRC_ALPHA,gl.ONE_MINUS_SRC_ALPHA
    if loop or clock>4.7:
        ctx.enable(gl.DEPTH_TEST)
        house.render(gl.TRIANGLES)
        ctx.disable(gl.DEPTH_TEST)
    ctx.blend_func=gl.ONE,gl.ONE
    if not loop and clock<12.75:
        yarn.render(gl.TRIANGLE_STRIP,instances=150)
    sparks.render(mode=gl.TRIANGLE_STRIP,instances=820 if loop else 3220)
    ctx.disable(gl.BLEND)
    tex.build_mipmaps(0,6)
    out.use()
    tex.use()
    post.render(gl.TRIANGLE_STRIP)
    return out.read(components=3,alignment=1)
def args():
    return [ff,'-y','-loglevel','error','-f','rawvideo','-s',f'{W}x{H}','-pixel_format','rgb24','-framerate','30','-i','-']
if sys.argv[2]=='final':
    for loop,stem,frames in [(False,'FiveGates',510),(True,'FiveBlessings',300)]:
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


