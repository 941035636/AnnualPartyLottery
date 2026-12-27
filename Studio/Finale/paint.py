"""Render two silent Full HD plates for the roll of honour. RAM_FF selects ffmpeg.
python paint.py 1.5 final    or    python paint.py .5 0 1.4 2.3 4 6 7 L1
"""
from pathlib import Path
import sys,os,math,subprocess,time,moderngl as gl,numpy as np
from inlay import die
root=Path(__file__).resolve().parent
sys.path.insert(0,str(root.parent))
from loom import sculpt
from ranges import profiles_texture
output=root.parents[1]/"Logs"/"JinXiu"/"Art"
output.mkdir(exist_ok=True,parents=True)
def src(name):
    return (root/name).read_text(encoding='utf-8')+'\n'
stage=src('../stage.glsl')
# Re-use the embroidery poses from the sunrise. Actor 0 is the reversed silhouette.
stage=stage.replace('if(mode==1) return vec3(685.,349.+1.25*cos(clockS),.298);','''
 if(mode==1){
   if(actor==1){
    float k=smoothstep(0.,1.6,t);
    return vec3(685.-17.*k,349.+1.25*cos(clockS)-29.*k,.298-.046*k);
   }
   float s=smoothstep(3.35,4.72,t);
   return vec3(418.+(actor==0?-1.:1.)*(196.+51.*(1.-s)),142.+27.*(1.-s)+.8*cos(clockS),.189+.013*s);
 }''')
shared=src('../base.glsl')+stage
ctx=gl.create_standalone_context(require=330)
scale=float(sys.argv[1]);W,H=int(1920*scale),int(1080*scale)
print(ctx.info['GL_RENDERER'],W,H,flush=True)
def texture(data,dtype):
    x=ctx.texture((data.shape[1],data.shape[0]),data.shape[2],data.tobytes(),dtype=dtype)
    x.repeat_x=x.repeat_y=False
    x.filter=(gl.LINEAR,gl.LINEAR)
    return x
relief=texture(profiles_texture(),'f4')
pattern=texture(die(),'f1')
quad=ctx.buffer(np.array([[-1,-1],[1,-1],[-1,1],[1,1]],'f').tobytes())
flat='in vec2 vertex;out vec2 uv;void main(){uv=vertex*.5+.5;gl_Position=vec4(vertex,0.,1.);}'
def program(vs,fs):
    return ctx.program(vertex_shader=shared+vs,fragment_shader=shared+fs)
def rectangle(p):return ctx.vertex_array(p,[(quad,'2f','vertex')])
land=program(flat,src('../land.frag').split('void main()')[0]+src('screen.frag'))
bg=rectangle(land)
post=program(flat,src('../post.frag'));film=rectangle(post)
spark=program(src('gilt.vert'),'''in vec2 spot;in vec3 paint;out vec4 frag;
void main(){float r=dot(spot,spot);frag=vec4(paint*(exp(-r*8.)+.18*exp(-r*3.)),1.);}''')
lights=rectangle(spark)
body=program(src('../stag.vert'),src('../stag.frag').replace('smoothstep(.025,.21,build())','''
 actor==1?1.-smoothstep(.45,1.58,t+(local.x-390.)*.00122+fine*.16):
 smoothstep(3.28,4.47,t+.00085*(local.x-390.)+.095*fine)'''))
v,i=sculpt()
ram=ctx.vertex_array(body,[(ctx.buffer(v.tobytes()),'3f 3f 3f 2f','pos','axis','uvr','style')],index_buffer=ctx.buffer(i.tobytes()))
tex=ctx.texture((W,H),4,dtype='f2')
tex.repeat_x=tex.repeat_y=False
fb=ctx.framebuffer([tex],ctx.depth_renderbuffer((W,H)))
out=ctx.simple_framebuffer((W,H),components=3)
def render(at,loop):
    t=9. if loop else at
    for p in (land,body,spark):
        for key,x in {'t':t,'clockS':(at if loop else at-8.5)*math.tau/12.,'mode':1}.items():
            if key in p:p[key]=x
    relief.use(1);pattern.use(2)
    land['relief']=1;land['embroidery']=2
    fb.use();ctx.disable(gl.DEPTH_TEST|gl.BLEND);fb.clear()
    bg.render(gl.TRIANGLE_STRIP)
    ctx.enable(gl.BLEND|gl.DEPTH_TEST)
    ctx.blend_func=gl.SRC_ALPHA,gl.ONE_MINUS_SRC_ALPHA
    for actor in ([1] if t<2. else [0,2] if t>2.98 else []):
        body['actor']=actor
        ram.render(gl.TRIANGLE_STRIP)
    ctx.disable(gl.DEPTH_TEST)
    ctx.blend_func=gl.ONE,gl.ONE
    for j,count in enumerate([687,1078,2240 if 6.6<t<8.5 else 0,922 if 1.21<t<3.9 else 0]):
        if count:
            spark['pass']=j
            lights.render(gl.TRIANGLE_STRIP,instances=count)
    ctx.disable(gl.BLEND);tex.build_mipmaps(0,6);out.use();tex.use()
    film.render(gl.TRIANGLE_STRIP)
    return out.read(components=3,alignment=1)
args=[os.environ.get('RAM_FF','ffmpeg'),'-y','-loglevel','error','-f','rawvideo','-s',f'{W}x{H}','-pixel_format','rgb24','-framerate','30','-i','-']
if sys.argv[2]=='final':
    for loop,stem,frames in [(False,'JinXiuOpen',255),(True,'JinXiuHold',360)]:
        cmd=args+['-vf','scale=1920:1080:flags=lanczos:out_color_matrix=bt709,format=yuv420p','-c:v','libx264','-crf','15','-preset','fast','-profile:v','baseline','-bf','0','-level:v','4.1','-g','30','-maxrate','24M','-bufsize','32M','-colorspace','bt709','-color_trc','bt709','-color_primaries','bt709','-movflags','+faststart','-an',str(output/(stem+'.mp4'))]
        start=time.time()
        with subprocess.Popen(cmd,stdin=subprocess.PIPE) as enc:
            for i in range(frames):
                enc.stdin.write(render(i/30.,loop))
                if i%60==0:print(stem,i,round(time.time()-start,1),flush=True)
        assert enc.returncode==0
else:
    for arg in sys.argv[2:]:
        subprocess.run(args+['-q:v','1','-frames:v','1',str(output/(arg+'.jpg'))],input=render(float(arg.lstrip('L')),arg.startswith('L')),check=True)
