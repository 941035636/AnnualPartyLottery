"""Five landing marks, in seconds relative to FiveGates. Blender coordinates: +X right, -Y towards audience, +Z up."""
import math
from math import sin,cos,pi
import numpy as np
def mat(x=0.,y=0.,z=0.,pitch=0.,yaw=0.,roll=0.):
 a,b=cos(pitch),sin(pitch)
 c,d=cos(yaw),sin(yaw)
 e,f=cos(roll),sin(roll)
 return np.array([[c*a,-d*e-c*b*f,d*f-c*b*e,x],[d*a,c*e-d*b*f,-c*f-d*b*e,y],[b,a*f,a*e,z],[0,0,0,1.]],float)
def soft(t):
 x=max(0,min(1,t));return x*x*(3-2*x)
def mix(a,b,k):return a+(b-a)*k
def gate(g,t):
 drift=1-soft((t-3.4)/7.5);h=abs(g-2)
 x=960+(354*(1-.205*drift)+13*drift)*(g-2)
 y=77+h*76+47*drift
 return x,y+(866-h*12-31*drift-y)*.312
def pose(t):
 # contact, compression, push-off, flight, forehoof extension
 a=(t-8.12)/.71
 g=min(4,max(-1,math.floor(a+1e-6)))
 u=max(0,a-g)
 if g<0:u=max(0,u)
 phase=min(1,max(0,(u-.21)/.79))
 if g<0:phase=u
 q=4*phase*(1-phase)
 if g==4:q=0.;phase=0
 squat=sin(pi*min(1,u/.226)) if g>=0 else 0
 tilt=((.28-.075*soft((phase-.82)/.18))*cos(pi*phase)*soft(phase/.18)-.205*max(0,1-u/.125)) if g!=4 else -.205*max(0,1-u/.15)
 tx,ty=gate(g,t);nx,ny=gate(g+1,t)
 if g<0:tx,ty=-102,536
 x=mix(tx,nx,phase) + (13*min(1,u/.21)-13*phase if g>=0 and g<4 else 0)
 y=mix(ty,ny,phase)-[130,98,92,116,0,166][g]*q
 if g==4:x=tx+11*soft(u/.29);y=ty-7*soft(u/.53)
 look=soft((t-11.01)/.49)
 turn=-.27-.29*look-.11*q
 nod=.102*sin(2*pi*(u-.1))-.12*squat if g<4 else -.19*sin(pi*min(1,u/.31))+.09*look
 bones={'Body':mat(0,0,62-10*squat+2*q,tilt,turn,.025*sin(8*t))}
 B=bones['Body']
 bones['Neck']=B@mat(35,0,16,.10+nod*.41,-.13*look)
 bones['Face']=H=bones['Neck']@mat(17,0,22,nod-.64*tilt,-.24-1.29*look,.055*sin(11*t)+.08*look)
 blink=max(0,1-abs(t-8.91)/.068,1-abs(t-11.28)/.07)
 for side in [-1,1]:
  sign=str(side)
  bones['Ear'+sign]=H@mat(-11,side*30,5,-.12,.12,side*(.03+.21*sin(9*t+side*.7)-.28*squat))
  bones['Eye'+sign]=H@mat(28,side*19,1)
  bones['Eye'+sign][:3,2]*=1-.90*blink
  for fore in [-1,1]:
   label=('Front' if fore==1 else 'Back')+sign
   v=min(1,max(0,phase-.05*side))
   flex=sin(pi*v)
   spread=(1. if side<0 else .67)
   if fore==1:
    ex=7-6*side+spread*flex*(24-40*sin(pi*v)) + 24*sin(pi*v)**2*soft((v-.47)/.34)
    ez=28*flex+8*flex*side
    if g==4:ex+=side*3*look
   else:
    ex=-6+6*side+spread*flex*(-43+42*v)
    ez=17*flex-6*flex*side+max(0,1-u/.13)*11
   origin=B@np.array([fore*29,side*15,-10,1.])
   goal=(mat(yaw=turn)@np.array([fore*29+ex,side*15,6+ez,1.]))
   dx,dz=goal[0]-origin[0],goal[2]-origin[2]
   length=math.hypot(dx,dz);fold=math.sqrt(max(8,25.8**2-.25*length**2))
   knee=(origin+goal)*.5
   knee[0]+=fore*fold*(-dz/length);knee[2]+=fore*fold*(dx/length)
   def seg(p,r):
    vec=r-p
    m=mat(*p[:3],pitch=math.atan2(vec[0],-vec[2]))
    m[:3,2]=-vec[:3]/24
    return m
   bones[label+'Up']=seg(origin,knee)
   bones[label+'Shin']=seg(knee,goal)
   bones[label+'Foot']=mat(*goal[:3],pitch=-.32*flex*fore,yaw=turn)
 bones['Tail']=B@mat(-48,0,7,-.38+.39*sin(13*t),.2)
 bones['Bell']=B@mat(44,-18,-6,.26*sin(t*8.85-.52)+tilt*.7)
 bones['Sash']=B@mat(22,-22,16,.155*sin(10*t)-.13-.12*q)
 bones['Tip']=bones['Sash']@mat(-44,-8,0,-.28*sin(10*t-.9)+.25*q)
 # anchor the lead hoof at the top of the medallion
 scale=1.17+.062*q+.056*look
 return bones,x-(36-8*look)*scale,y,scale

