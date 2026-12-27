"""Build the original articulated palace lamb, save the rig and a compact render mesh."""
import bpy,bmesh,sys,math,random,numpy as np
from mathutils import Vector,Matrix
from math import pi,cos,sin
from pathlib import Path
D=Path(__file__).resolve().parent
sys.path.insert(0,str(D))
from pose import pose,mat
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(212)
V=[];N=[];C=[];I=[];groups={}
def add(v,n,f,col):
 start=len(V);groups.setdefault(bone,[]).extend(range(start,start+len(v)))
 V.extend(v);N.extend(n);C.extend([col]*len(v));I.extend(f+start)
def ball(center,radii,col,rot=0,yaw=0,roll=0,n=20):
 r=np.array(radii)
 a,b=np.meshgrid(np.arange(n)*2*pi/n,np.linspace(.001,pi-.001,n//2+1))
 p=np.stack([np.cos(a)*np.sin(b),np.sin(a)*np.sin(b),np.cos(b)],-1).reshape(-1,3)
 Q=mat(pitch=rot,yaw=yaw,roll=roll)[:3,:3]
 ix=np.arange(len(p)).reshape(-1,n)
 i=ix[:-1].ravel();j=np.roll(ix[:-1],-1,axis=1).ravel()
 add(p*r@Q.T+center,(p/r)@Q.T,np.vstack([np.c_[i,i+n,j],np.c_[j,i+n,j+n]]),col)
def tube(path,r,col,n=10):
 path=np.array(path);d=np.gradient(path,axis=0)
 d/=np.linalg.norm(d,axis=1)[:,None]
 v=np.eye(3)[np.argmin(abs(d[0]))]
 norm=[]
 for t in d:
  v=v-t*(v@t);v/=np.linalg.norm(v)
  w=np.cross(t,v);norm.extend([v*cos(j*2*pi/n)+w*sin(j*2*pi/n) for j in range(n)])
 normal=np.array(norm)
 ix=np.arange(len(normal)).reshape(-1,n)
 i=ix[:-1].ravel();j=np.roll(ix[:-1],-1,axis=1).ravel()
 pos=np.repeat(path,n,0)+normal*np.repeat(np.broadcast_to(r,len(path)),n)[:,None]
 add(pos,normal,np.vstack([np.c_[i,j,i+n],np.c_[j,j+n,i+n]]),col)
def line(a,b,r,c,n=10):tube([a,b],r,c,n)
def goldarc(p,r):tube(p,r,2,12)
def curl(cx,y,cz,sz,roll=0,col=1):
 a=np.linspace(0,2.17*pi,35);r=sz*np.linspace(1,.04,len(a))
 tube(np.c_[cx+r*np.cos(a+roll),np.zeros_like(a)+y,cz+r*np.sin(a+roll)],np.linspace(sz*.20,.2,len(a)),col)
bone='Body'
ball((0,0,0),(51,29,32),0,n=36)
# cloud curls break the silhouette and carry the scroll motif
for ring in [-.81,-.44,0,.44,.80]:
 for a in np.arange(13)*2*pi/13+ring:
  h=math.sqrt(1-ring**2);r=random.uniform(8,12)
  ball((ring*46,h*23*sin(a),h*26*cos(a)),(r*1.25,r,r),0,n=14)
for x,z,r in [(-33,4,8),(-18,-6,7),(-3,-12,5)]:
 curl(x,-30+abs(x)**2*.005,z,r,1.4,1)
bone='Neck'
ball((3,0,4),(26,25,34),0,-.32)
for a in np.arange(10)*pi/5:ball((8+21*cos(a),21*sin(a),15),(10,9,10),0,n=14)
# embroidered collar
for z,r,c in [(-8,5.8,3),(-12,1.35,2),(-4,1.55,2)]:
 tube([(4+26*cos(a),25*sin(a),z+2*cos(a)) for a in np.linspace(0,2*pi,44)],r,c)
bone='Tail'
ball((-6,0,1),(14,10,10),0,-.24)
ball((-14,0,5),(8,8,8),0)
bone='Bell'
line((0,0,7),(2,0,-7),2,2)
ball((2,0,-10),(7.3,6.5,7.2),2)
tube([(2+7*cos(a),6*sin(a),-11) for a in np.linspace(0,2*pi,24)],1.05,5)
ball((3,-5,-14),(1.8,1,1.7),6)
bone='Sash'
ball((0,0,0),(10,10,7),3)
for xx,zz,rr in [(0,0,1)]:
 for name,L,Z in [('Sash',44,0),('Tip',38,5)]:
  bone=name
  for off in range(-5,6,2):
   tube([(-L*u,-8*u if name=='Sash' else -1.8*sin(u*pi),off*(1-.39*u)+Z*u+3.3*sin(pi*u)) for u in np.linspace(0,1,15)],1.35 if abs(off)<5 else .8,3 if abs(off)<5 else 2)
bone='Face'
ball((0,0,2),(35,34,33),0,n=36)
ball((11,0,-4),(27,29,28),4,.05,n=32)
ball((26,0,-11),(15,21,15),4,-.16,n=28)
ball((40,0,-10),(3.2,6.5,3.8),6,n=18)
for side in [-1,1]:
 s=side;sign=str(side)
 bone='Face'
 ball((25,17*s,-10),(7.5,6.2,4.8),7,yaw=.68*s)
 tube([(40,0,-12),(40,0,-15),(39,5*s,-17),(37,9*s,-16),(36,12*s,-14)],.82,6)
 tube([(25,16*s,13),(23,21*s,15),(20,25*s,14)],1.23,6)
 bone='Eye'+sign
 ball((0,0,0),(4.2,7.3,9.1),6,yaw=.67*s,n=24)
 ball((1.9,1.85*s,.4),(3.4,6.1,7.6),8,yaw=.67*s,n=24)
 ball((4.5,2.45*s,3.3),(2.31,2.31,2.31),9,n=14)
 ball((2.4,5*s,-2.6),(.94,.94,.94),9,n=10)
 bone='Ear'+sign
 ball((-7,s*9,0),(10,18,6.6),0,.06,.49*s,-.20*s)
 ball((-4,12*s,2.1),(7,14,4.3),7,.15,.49*s,-.22*s)
 bone='Face'
 a=np.linspace(.10,pi*1.93,66);r=np.linspace(21,4,len(a))
 horn=np.c_[-10+r*np.cos(a),s*(24+np.linspace(0,13,len(a))),14+r*np.sin(a)]
 rad=np.linspace(8.9,1.25,len(a))*(1+.058*np.cos(a*16))
 tube(horn,rad,2,18)
 for j in range(5,57,5):tube(horn[j-1:j+1],rad[j]+.47,5,14)
 ball(horn[-1],(1.45,1.45,1.45),2)
 for fore in [-1,1]:
  label=('Front' if fore==1 else 'Back')+sign
  bone=label+'Up'
  ball((0,0,-5),(12,11,19),0,n=16)
  ball((0,0,-15),(9,9,13),0,n=16)
  bone=label+'Shin'
  ball((0,0,-10),(6.6,6.7,16),4,n=16)
  ball((0,0,-3),(7.7,7,8.8),0,n=16)
  tube([(0,0,-16),(0,0,-19)],7,2,16)
  bone=label+'Foot'
  ball((1,0,1),(7.2,6.8,6.2),5,n=16)
  ball((2,0,-1),(7.2,6.9,5),2,n=16)
bone='Face'
for x,y,z,r in [(1,-16,24,11),(3,15,26,11),(4,0,31,11),(16,-11,24,11),(16,11,24,11),(24,0,20,10),(14,0,30,10)]:
 ball((x,y,z),(r,r*1.15,r),0,n=18)
curl(18,-21,26,7,-1.3,1)
# forehead ornament
ball((32,0,14),(2,4.6,5.5),2,.4)
ball((34,0,14),(1.8,3.1,4),3,.4)
colors=np.array([[1,.928,.79],[.87,.67,.41],[1,.683,.218],[.87,.037,.044],[1,.853,.674],[.71,.327,.075],[.273,.11,.052],[1,.506,.384],[.122,.052,.033],[1,.999,.97]])
V=np.array(V);N=np.array(N);N/=np.linalg.norm(N,axis=1)[:,None];I=np.array(I)
G=np.zeros(len(V),'i')
for k,(b,j) in enumerate(groups.items()):G[j]=k
np.savez(D/'lamb.npz',v=V,n=N,f=I,group=G,bones=list(groups),material=C,colors=colors)
print('mesh',V.shape,I.shape,flush=True)
sc=bpy.context.scene
sc.render.fps=30;sc.frame_start=218;sc.frame_end=358
rig=bpy.data.armatures.new("LingYang")
obj=bpy.data.objects.new("Five Blessings - Lamb",rig);sc.collection.objects.link(obj)
bpy.context.view_layer.objects.active=obj;obj.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
for name in groups:
 bb=rig.edit_bones.new(name);bb.head=(0,0,0);bb.tail=(0,10,0)
bpy.ops.object.mode_set(mode='OBJECT')
mesh=bpy.data.meshes.new("Cloud fleece and spiral horns")
mesh.from_pydata(V.tolist(),[],I.tolist());mesh.update()
lamb=bpy.data.objects.new("LingYang",mesh);sc.collection.objects.link(lamb)
for i,col in enumerate(colors):
 m=bpy.data.materials.new("Silk %02d"%i);m.diffuse_color=tuple(col**2.2)+(1.,);m.metallic=.79 if i in (2,5) else .02;m.roughness=.28 if i in (2,5,8) else .73;mesh.materials.append(m)
mesh.polygons.foreach_set("material_index",np.array(C,'i')[I[:,0]].copy())
mesh.polygons.foreach_set("use_smooth",np.ones(len(I),dtype=bool))
for name,j in groups.items():lamb.vertex_groups.new(name=name).add(j,1.0,'REPLACE')
lamb.modifiers.new('Jump rig','ARMATURE').object=obj
for i in range(218,359):
 b,x,y,k=pose(i/30)
 for name in groups:
  pb=obj.pose.bones[name];pb.matrix_basis=Matrix(b[name].tolist())
  for attr in ['location','rotation_quaternion','scale']:pb.keyframe_insert(data_path=attr,frame=i)
 for item in (obj,lamb):
  item.location=(x-960,0,540-y);item.scale=(k,k,k)
  item.keyframe_insert(data_path='location',frame=i);item.keyframe_insert(data_path='scale',frame=i)
bpy.ops.object.camera_add(location=(0,-2500,0),rotation=(pi/2,0,0))
sc.camera=bpy.context.object;sc.camera.data.type='ORTHO';sc.camera.data.ortho_scale=1920
bpy.ops.object.light_add(type='SUN',rotation=(.55,-.6,.1));bpy.context.object.data.energy=2.8
sc.frame_set(286)
bpy.ops.wm.save_as_mainfile(filepath=str(D/'LingYang.blend'),compress=True)

