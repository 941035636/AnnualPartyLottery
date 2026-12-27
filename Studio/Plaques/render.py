"""Studio/Plaques: python render.py 0.5 2.4 6.2 11.6 13.1 L4 to proof, 1.5 final to master.
Needs numpy, moderngl, opencv and ffmpeg (override path with RAM_FF)."""
from pathlib import Path
import os,sys,subprocess,math,time
import moderngl as gl, numpy as np
from stage import tableau,shell,cloth
import inlay
root=Path(__file__).resolve().parent
outdir=Path(os.environ.get("JU_FU_OUTPUT",root))
scale=float(sys.argv[1])
W,H=int(scale*1920),int(scale*1080)
ctx=gl.create_standalone_context(require=330)
print(ctx.info['GL_RENDERER'],W,H,flush=True)
def load(name):return (root/name).read_text(encoding='utf-8')+'\n'
base=load('../Gates/common.glsl')+load('stage.glsl')
quad=ctx.buffer(np.array([[-1,-1],[1,-1],[-1,1],[1,1]],'f').tobytes())
programs=[]
def shader(v,f):
    p=ctx.program(vertex_shader=base+v,fragment_shader=base+load(f+'.frag'))
    programs.append(p)
    return p
def screen(f):
    p=shader('in vec2 v;out vec2 uv;void main(){uv=v*.5+.5;gl_Position=vec4(v,0.,1.);}',f)
    return p,ctx.vertex_array(p,[(quad,'2f','v')])
def scene(name,mesh,layout):
    p=shader(load(name+'.vert'),name)
    a,i=mesh()
    return p,ctx.vertex_array(p,[(ctx.buffer(a.tobytes()),*layout)],ctx.buffer(i.tobytes()))
hall,back=screen('hall')
board,plaques=scene('board',shell,('3f 3f 1f','vertex','normal','surface'))
satin,ribbon=scene('satin',cloth,('2f','coords'))
dust=shader(load('dust.vert'),'dust')
flecks=ctx.vertex_array(dust,[(quad,'2f','v')])
silk=shader(load('strand.vert'),'strand')
rays=np.column_stack((np.repeat(np.linspace(0,1,280),2),np.tile([-1,1],280))).astype('f')
filaments=ctx.vertex_array(silk,[(ctx.buffer(rays.tobytes()),'2f','segment')])
final,post=screen('finish')
textures=[]
for idx,(p,k,make) in enumerate([(board,'emblem',inlay.sigil),(board,'tapestry',inlay.tapestry),(board,'cartouche',inlay.front),(satin,'stitch',inlay.embroidery)],1):
    art=make()
    a=ctx.texture(art.shape[1::-1],4,art.tobytes())
    a.repeat_y=False;a.repeat_x=(p==satin)
    a.build_mipmaps()
    a.anisotropy=4.
    textures.append(a)
    p[k]=idx
color=ctx.texture((W,H),4,dtype='f2')
color.repeat_x=False;color.repeat_y=False
fb=ctx.framebuffer([color],ctx.depth_renderbuffer((W,H)))
output=ctx.simple_framebuffer((W,H),components=3)
acc=ctx.framebuffer([ctx.texture((W,H),4,dtype='f2')])
resolve=screen('resolve')[1]
def exposure(sec,loop,weight):
    t=17. if loop else sec
    phase=(sec if loop else sec-12.5)*math.tau/10
    poses,floor=tableau(t)
    matrices=np.repeat(np.eye(4,dtype='f')[None],10,0)
    matrices[:,:3]=poses
    for p in programs:
        if 't' in p:p['t']=t
        if 'clockS' in p:p['clockS']=phase
        if 'floorY' in p:p['floorY']=floor
        if 'model' in p:p['model'].write(matrices.transpose(0,2,1).tobytes())
    fb.use()
    fb.clear()
    ctx.disable(gl.DEPTH_TEST|gl.BLEND)
    for i,tex in enumerate(textures,1):tex.use(i)
    back.render(gl.TRIANGLE_STRIP)
    ctx.enable(gl.DEPTH_TEST)
    if 5.41<t<8.42:
        board['reflected']=1
        ctx.enable(gl.BLEND)
        ctx.blend_func=gl.SRC_ALPHA,gl.ONE_MINUS_SRC_ALPHA,gl.ONE,gl.ONE
        plaques.render(gl.TRIANGLES,instances=10)
        ctx.disable(gl.BLEND)
    if t>5.41:
        board['reflected']=0
        plaques.render(gl.TRIANGLES,instances=10)
    for j in (1,2,3):
        if (j==1 and 5.41<t<10.76) or (j>=2 and t>8.94):
            satin['strip']=j
            ribbon.render(gl.TRIANGLES)
    ctx.disable(gl.DEPTH_TEST)
    # The foreground sweep passes the lens ahead of the suspended red sash.
    if t<7:
        satin['strip']=0
        ribbon.render(gl.TRIANGLES)
    ctx.enable(gl.BLEND)
    ctx.blend_func=gl.ONE,gl.ONE
    if t<3.8:filaments.render(gl.TRIANGLE_STRIP,instances=95)
    flecks.render(gl.TRIANGLE_STRIP,instances=640 if loop else 1840)
    ctx.disable(gl.BLEND)
    color.build_mipmaps(0,6)
    acc.use()
    color.use(0)
    final['shutter']=weight
    ctx.enable(gl.BLEND)
    ctx.blend_func=gl.ONE,gl.ONE
    post.render(gl.TRIANGLE_STRIP)
    ctx.disable(gl.BLEND)

def frame(sec,loop=False):
    # Short temporal exposure on fast fabric reveals and flips. No frame blending of live names.
    acc.use()
    acc.clear()
    count=1 if loop or sec>15.75 or sys.argv[2]!='final' else (4 if 3.16<sec<9.97 or 12.46<sec<15.78 else 2)
    for k in range(count):
        exposure(max(0,sec+((k+.5)/count-.5)*.016),loop,1./count)
    output.use()
    acc.color_attachments[0].use()
    resolve.render(gl.TRIANGLE_STRIP)
    return output.read(components=3,alignment=1)
def ff():
    return [os.getenv('RAM_FF','ffmpeg'),'-y','-loglevel','error','-f','rawvideo','-s',f'{W}x{H}','-pixel_format','rgb24','-framerate','30','-i','-']
if sys.argv[2]=='final':
    for loop,name,count in [(False,'PlaqueJourney',495),(True,'PlaqueGlory',300)]:
        args=ff()+['-vf','scale=1920:1080:flags=lanczos:out_color_matrix=bt709,format=yuv420p','-c:v','libx264','-crf','15','-preset','fast','-profile:v','baseline','-bf','0','-level:v','4.1','-g','30','-maxrate','24M','-bufsize','32M','-colorspace','bt709','-color_trc','bt709','-color_primaries','bt709','-movflags','+faststart','-an',str(outdir/(name+'.mp4'))]
        start=time.time()
        with subprocess.Popen(args,stdin=subprocess.PIPE) as enc:
            for i in range(count):
                enc.stdin.write(frame(i/30.,loop))
                if i%60==0:print(name,i,round(time.time()-start,1),flush=True)
        assert enc.returncode==0
else:
    for s in sys.argv[2:]:
        subprocess.run(ff()+['-q:v','1','-frames:v','1',str(outdir/('shot'+s+'.jpg'))],input=frame(float(s.lstrip('L')),s.startswith('L')),check=True)
