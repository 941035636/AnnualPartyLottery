from glstage import *
from pose import pose,gate,soft
ff=sys.argv[1]
sub=lambda a,**kw:subprocess.run([ff,'-v','error','-y']+a,check=True,**kw)
def jpg(pic,name,scale=1):
 H,W=pic.shape[:2]
 sub(['-f','rawvideo','-pixel_format','rgb24','-s',f'{W}x{H}','-i','-','-vf',f'scale={int(W*scale)}:{int(H*scale)}:flags=lanczos','-frames:v','1','-q:v','1',str(D/(name+'.jpg'))],input=pic.tobytes()+bytes(65536))
vs="""#version 330
uniform mat4 joint[32];
in vec3 pos,norm,rgb;
in float bone,kind;
out vec3 v,N,tint;
flat out float k;
void main(){
 mat4 T=joint[int(bone)];
 vec3 p=(T*vec4(pos,1)).xyz;
 vec3 n=mat3(T)*norm;
 N=normalize(vec3(n.x,n.y-.09*n.z,n.z+.09*n.y));
 v=p;tint=rgb;k=kind;
 gl_Position=vec4(p.x/132.,(82.-p.z-.09*p.y)/132.,p.y/180.,1.);
}"""
fs="""#version 330
in vec3 v,N,tint;
flat in float k;
out vec4 color;
void main(){
 vec3 n=normalize(N);
 vec3 l=normalize(vec3(.33,-.65,.94));
 float diffuse=max(0.,dot(n,l));
 float rim=pow(1.-max(.0,-n.y),3.);
 float fleck=fract(sin(dot(floor(gl_FragCoord.xy),vec2(14.1,77.4)))*14326.);
 vec3 base=tint*(vec3(.65,.50,.41)+vec3(.54,.65,.73)*diffuse);
 base+=vec3(.30,.18,.045)*max(0.,n.z)*rim;
 base+=vec3(.30,.12,.06)*pow(max(0.,dot(n,normalize(vec3(-.8,.6,.56)))),2.);
 if(k==0.||k==1.)base+=vec3(.04,.034,.032)*(fleck-.5);
 if(k==5.||k==2.){
   vec3 r=reflect(vec3(0.,1.,0.),n);
   float shine=pow(max(.0,cos(9.*r.z+3.*r.x)),6.);
   base=tint*(.38+.35*n.z+.53*diffuse+.68*shine+.35*rim);
   base+=vec3(.8,.6,.38)*pow(max(0.,dot(n,normalize(vec3(.5,-.8,.5)))),12.);
 }
 if(k==9.)base=vec3(1.);
 color=vec4(base,1.);
}"""
mesh=np.load(D/'lamb.npz')
g=mesh['group'];m=mesh['material']
v=np.c_[mesh['v'],mesh['n'],mesh['colors'][m],g,m]
p=program(vs,fs)
geo=geom(p,v,[('pos',3),('norm',3),('rgb',3),('bone',1),('kind',1)],mesh['f'])
fb,tex=fbo(792,792,32856)
def sprite(t):
 bones,x,y,k=pose(t)
 j=np.array([bones[n].T for n in mesh['bones']],dtype='f')
 bindfb(36160,fb);clear(16640);en(2929)
 use(p);gl('UniformMatrix4fv',None,I,I,I,P)(uniform(p,b'joint[0]'),len(j),0,j.ctypes.data)
 draw(geo,t)
 a=pixels(792,792,4)
 return a,x,y,k
parting=sprite(11.46)
def render(i):
 t=i/30
 r=np.fromfile(D/f'plate{i}.rgb','uint8').reshape(1104,2880,3)
 if t<7.36 or t>=11.91:return r
 a,x,y,k=sprite(t)
 side=round(264*k*1.5)
 left=round(1.5*x-side*.5);top=round((y-82*k)*1.5-side*.5)-60
 # filtered, premultiplied 3D render
 pos=(np.arange(side)+.5)*792/side
 a=sum(a[np.minimum(791,(pos+i).astype(int))[:,None],np.minimum(791,(pos+j).astype(int))].astype(np.float32) for i in [-.51,.51] for j in [-.51,.51])*.25
 op=soft((t-7.36)/.18)*(1-soft((t-11.46)/.4))
 if t>11.46:
  z=np.arange(side)[:,None]/side
  f=np.clip(1+(11.48-t)*4.2+.52*(1-z),0,1)
  a*=f[:,:,None];op=1.
 L=max(0,-left);R=min(side,2880-left);T=max(0,-top);B=min(side,1104-top)
 if R>L and B>T:
  dest=r[top+T:top+B,left+L:left+R]
  alpha=a[:,:,3:4]/255*op
  shadow=alpha[::6,::6]
  shadow=sum(np.roll(shadow,(di,dj),(0,1)) for di in range(-3,4) for dj in range(-3,4))*.008
  dest[:]=dest*(1-np.repeat(np.repeat(np.roll(shadow,(3,-1),(0,1)),6,0),6,1)[T:B,L:R])
  dest[:]=np.clip(dest*(1-alpha[T:B,L:R])+a[T:B,L:R,:3]*op,0,255)
 # Short-lived contact glint and a diffuse ellipse underneath the hooves.
 for gateid in range(5):
  age=t-8.12-.71*gateid
  if not -.04<=age<=.46:continue
  gx,gy=gate(gateid,t);cx,cy=int(gx*1.5),int(gy*1.5)-60
  patch=r[cy-58:cy+58,cx-200:cx+200]
  yy,xx=np.mgrid[-58:58,-200:200]
  rad=np.hypot(xx,yy*5)
  glow=np.exp(-(xx/48)**2-(yy/11)**2)*math.exp(-(age/.116)**2)
  glow+=.62*np.exp(-((rad-21-330*age)/6)**2)*max(0,1-age/.43)
  patch[:]=np.clip(patch+glow[:,:,None]*[249,177,65],0,255)
 if t>=11.46:
  # A single set of particles seeded from the final pose, drifting apart from the fleece.
  ref,sx,sy,sk=parting
  elapsed=t-11.46
  rng=np.random.default_rng(2027)
  ids=rng.choice(np.flatnonzero(ref[:,:,3]>200),430,replace=False)
  py,px=np.divmod(ids,792)
  vel=rng.normal(size=(2,len(ids)))
  life=(elapsed-.125*rng.random(len(ids))-.08*py/792)/.30
  px=((px-396)*sk/3+sx*1.5+vel[0]*65*life+27*life).astype(int)
  py=((py-396)*sk/3+(sy-82*sk)*1.5-60+vel[1]*51*life-82*life).astype(int)
  bright=np.sin(np.pi*life.clip(0,1))**1.5*rng.uniform(.3,1.1,len(ids))
  add=np.zeros((610,595),np.float32)
  for dx,dy,a0 in [(0,0,1),(-1,0,.7),(1,0,.7),(0,-1,.7),(0,1,.7),(-2,0,.21),(2,0,.21),(0,2,.21),(0,-2,.21)]:
   np.add.at(add,((py+dy).clip(0,609),(px+dx-2285).clip(0,594)),bright*a0)
  r[:610,2285:]=np.clip(r[:610,2285:]+add[:,:,None]*np.array([242,174,65],np.float32),0,255)
 return r
if __name__=='__main__' and sys.argv[2:]==['full']:
 with open(D/'patch.rgb','wb') as out:
  for i in range(210,360):
   r=render(i)
   r.tofile(out)
   if i%15==0:print(i,flush=True)
   if i in (278,298,349):jpg(r,'test'+str(i),1/3)
elif __name__=='__main__':
 for i in map(int,sys.argv[2:]):
  r=render(i)
  jpg(r,'test'+str(i),1/3)
  a,*_=sprite(i/30)
  jpg(a[:,:,:3],'lamb'+str(i),.55)

