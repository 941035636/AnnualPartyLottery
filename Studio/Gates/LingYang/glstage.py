import ctypes as c, numpy as np
from ctypes import wintypes as wt
P=c.c_void_p;I=c.c_int;U=c.c_uint;F=c.c_float;S=c.c_char_p
def api(fn,ret,*args):
 fn.restype=ret;fn.argtypes=args;return fn
user=c.windll.user32;gdi=c.windll.gdi32;ogl=c.windll.opengl32
win=api(user.CreateWindowExW,P,U,c.c_wchar_p,c.c_wchar_p,U,I,I,I,I,P,P,P,P)(0,'STATIC','',0,0,0,16,16,None,None,None,None)
dc=api(user.GetDC,P,P)(win)
import struct
fmt=struct.pack('<HHIBB26xI',40,1,36,0,32,0)
key=api(gdi.ChoosePixelFormat,I,P,S)(dc,fmt)
assert key and api(gdi.SetPixelFormat,I,P,I,S)(dc,key,fmt)
rc=api(ogl.wglCreateContext,P,P)(dc)
assert api(ogl.wglMakeCurrent,I,P,P)(dc,rc)
def gl(name,r,*args):
 name='gl'+name
 if hasattr(ogl,name):return api(getattr(ogl,name),r,*args)
 addr=api(ogl.wglGetProcAddress,P,S)(name.encode())
 assert addr,name
 return c.WINFUNCTYPE(r,*args)(addr)
print([gl('GetString',S,U)(k) for k in [7937,7938]],flush=True)
from pathlib import Path
import math,sys,time,subprocess
D=Path(__file__).resolve().parent
G=Path.cwd()/'Studio/Gates'
sys.path.insert(0,str(G))
def read(n):
 s=(G/n).read_text(encoding="utf8")
 if n=='palace.frag':
  s=s.replace('boxcar(-.55,-.12,.28,.97,j)','boxcar(-.022,.08,.22,.61,j)').replace('smoothstep(-.34,.2,j-width*.0017)','smoothstep(-.015,.14,j-width*.001)').replace('smoothstep(-.235,.245,j-.0024*width-.0014*x)','smoothstep(-.008,.132,j-.00183*length(vec2(x,y-254.)))').replace('brass*reveal*.42','brass*reveal*.21').replace('gaus((j-.0024*width-.0014*x)/.082)*.66','gaus((j-.00183*length(vec2(x,y-254.))-.069)/.042)*.41')
 if n=='spark.vert':
  s=s.replace('t-pulse(g)+.19-j*.38','t-pulse(g)-j*.21')
 return s
def one(name):
 v=U();gl('Gen'+name,None,I,P)(1,c.byref(v));return v.value
def program(vs,fs):
 prog=gl('CreateProgram',U)()
 for k,src in [(35633,vs),(35632,fs)]:
  sh=gl('CreateShader',U,U)(k)
  st=S(src.encode())
  gl('ShaderSource',None,U,I,P,P)(sh,1,c.byref(st),None)
  gl('CompileShader',None,U)(sh)
  buf=c.create_string_buffer(4096)
  gl('GetShaderInfoLog',None,U,I,P,P)(sh,4096,None,buf)
  if buf.value:print(buf.value)
  gl('AttachShader',None,U,U)(prog,sh)
 gl('LinkProgram',None,U)(prog)
 buf=c.create_string_buffer(2048)
 gl('GetProgramInfoLog',None,U,I,P,P)(prog,2048,None,buf)
 if buf.value:print(buf.value)
 return prog
def geom(p,v,attr,ix=None):
 vao=one('VertexArrays')
 bindVA(vao)
 for target,x in [(34962,v),(34963,ix)]:
  if x is None:continue
  gl('BindBuffer',None,U,U)(target,one('Buffers'))
  z=np.ascontiguousarray(x,dtype='f' if target==34962 else 'uint32')
  gl('BufferData',None,U,c.c_ssize_t,P,U)(target,z.nbytes,z.ctypes.data,35044)
 off=0
 for name,n in attr:
  loc=gl('GetAttribLocation',I,U,S)(p,name.encode())
  if loc>=0:
   gl('EnableVertexAttribArray',None,U)(loc)
   gl('VertexAttribPointer',None,U,I,U,I,I,P)(loc,n,5126,0,4*sum(b for a,b in attr),off)
  off+=4*n
 return (p,vao,len(v) if ix is None else ix.size,ix is not None)
bindVA=gl('BindVertexArray',None,U)
use=gl('UseProgram',None,U)
bindfb=gl('BindFramebuffer',None,U,U)
bindtex=gl('BindTexture',None,U,U)
uniform=gl('GetUniformLocation',I,U,S)
en=gl('Enable',None,U)
dis=gl('Disable',None,U)
clear=gl('Clear',None,U)
blend=gl('BlendFunc',None,U,U)
def fbo(w,h,fmt=34842):
 f=one('Framebuffers');bindfb(36160,f)
 tex=one('Textures');bindtex(3553,tex)
 for k,val in [(10242,33071),(10243,33071),(10241,9729),(10240,9729),(33085,6)]:gl('TexParameteri',None,U,U,I)(3553,k,val)
 gl('TexImage2D',None,U,I,I,I,I,I,U,U,P)(3553,0,fmt,w,h,0,6408,5121,None)
 gl('FramebufferTexture2D',None,U,U,U,U,I)(36160,36064,3553,tex,0)
 r=one('Renderbuffers');gl('BindRenderbuffer',None,U,U)(36161,r)
 gl('RenderbufferStorage',None,U,U,I,I)(36161,33190,w,h)
 gl('FramebufferRenderbuffer',None,U,U,U,U)(36160,36096,36161,r)
 assert gl('CheckFramebufferStatus',U,U)(36160)==36053
 gl('Viewport',None,I,I,I,I)(0,0,w,h)
 return f,tex
def draw(mesh,clock,inst=1):
 p,vao,n,index=mesh
 use(p);bindVA(vao)
 for key,x in [(b't',clock),(b'clockS',(clock-15)*math.tau/10)]:
  gl('Uniform1f',None,I,F)(uniform(p,key),x)
 if index:gl('DrawElements',None,U,I,U,P)(4,n,5125,None)
 else:gl('DrawArraysInstanced',None,U,I,I,I)(5,0,n,inst)
def pixels(w,h,ch=3):
 gl('PixelStorei',None,U,I)(3333,1)
 a=np.empty((h,w,ch),'uint8')
 gl('ReadPixels',None,I,I,I,I,U,U,P)(0,0,w,h,6404+ch,5121,a.ctypes.data)
 return a
def tri(pts,ends):
 assert len(ends)==1
 ids=list(range(len(pts)));res=[]
 cross=lambda a,b,c:(b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
 if sum(cross((0,0),pts[i-1],pts[i]) for i in ids)<0:ids.reverse()
 while len(ids)>=3:
  for i,j in enumerate(ids):
   a,b,c=pts[ids[i-1]],pts[j],pts[ids[(i+1)%len(ids)]]
   if cross(a,b,c)<=0:continue
   if any(cross(a,b,x)>0 and cross(b,c,x)>0 and cross(c,a,x)>0 for x in pts[ids]):continue
   res.extend([ids[i-1],j,ids[(i+1)%len(ids)]]);ids.pop(i);break
  else:break
 return np.array(res,'i')
def make():
 code=read('palace.py')
 # Closed gates only. The scripted calligraphy is hidden behind the doors.
 env=dict(Path=Path,np=np,pi=math.pi,sin=math.sin,cos=math.cos,cut=type('Ear',(),dict(triangulate_float32=tri)),glyphs=lambda:[[]]*5,__file__=str(G/'palace.py'))
 exec(code[code.index('class Palace:'):],env)
 v,i=env['Palace']().mesh()
 common=read('common.glsl')+read('stage.glsl')
 flat='in vec2 vertex;out vec2 uv;void main(){uv=vertex*.5+.5;gl_Position=vec4(vertex,0.,1.);}'
 def obj(a,b,verts=None,attr=None,ix=None):
  p=program(common.replace("fwidth(v)","1.")+(read(a) if a else flat),common+read(b))
  if verts is None:verts=[[-1,-1],[1,-1],[-1,1],[1,1]];attr=[('vertex',2)]
  return geom(p,verts,attr,ix)
 return [obj(None,'sky.frag'),obj('palace.vert','palace.frag',v,[('position',3),('normal',3),('attr',4)],i),
 obj('thread.vert','thread.frag',np.stack([np.repeat(np.linspace(0,1,1192),2),np.tile([-1,1],1192)],1),[('grid',2)]),
 obj('spark.vert','spark.frag'),obj(None,'post.frag')]
def gateframes(W,H,frames):
 bg,house,yarn,sparks,post=make()
 fb,tex=fbo(W,H);out,tmp=fbo(W,H,32856)
 for i in frames:
  t=i/30.
  bindfb(36160,fb)
  dis(2929);dis(3042);clear(16640);draw(bg,t)
  en(3042);blend(770,771);en(2929);draw(house,t);dis(2929)
  blend(1,1);draw(yarn,t,120);draw(sparks,t,3220);dis(3042)
  bindtex(3553,tex);gl('GenerateMipmap',None,U)(3553)
  gl('TexParameteri',None,U,U,I)(3553,10241,9987)
  bindfb(36160,out);draw(post,t)
  yield pixels(W,H)
if __name__=='__main__':
 start=time.time()
 size=(2880,1620)
 for i,img in zip([258,288,330],gateframes(*size,[258,288,330])):
  subprocess.run([sys.argv[1],'-loglevel','error','-y','-f','rawvideo','-pixel_format','rgb24','-s','2880x1620','-i','-','-vf','scale=960:540','-q:v','2','-frames:v','1',str(D/f'gate{i}.jpg')],input=img.tobytes()+bytes(65536),check=True)
  print(i,time.time()-start)

