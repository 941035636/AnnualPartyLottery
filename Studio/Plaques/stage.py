import math,numpy as np
from math import sin,cos,pi
def smooth(a,b,t):
    r=min(max((t-a)/(b-a),0.),1.)
    return r*r*(3.-2.*r)
def mix(a,b,t): return a+(b-a)*t
def mat(yaw,roll,pitch):
    a,b=cos(yaw),sin(yaw)
    c,d=cos(roll),sin(roll)
    e,f=cos(pitch),sin(pitch)
    return np.array([[c,-d,0],[d,c,0],[0,0,1]])@np.array([[a,0,-b],[0,1,0],[b,0,a]])@np.array([[1,0,0],[0,e,-f],[0,f,e]])
F=1450
def tableau(t):
    # Pan along a single row of ten standing plaques, then crane back.
    sweep=smooth(5.08,7.86,t)
    cam=smooth(6.56,9.69,t)
    lift=smooth(7.13,9.35,t)
    yaw=mix(-.865,0.,cam)
    c,s=cos(yaw),sin(yaw)
    near=mix(401.,679.,sweep)
    centre=(near+4.5*330*(-s))*(1-cam)+2460*cam
    x0=mix(-32.,218.,sweep)-4.5*330*c
    offset=mix(x0,0.,cam)
    floor=mix(131.,151.,sweep)+212*lift+785*smooth(9.0,11.,t)
    transforms=[]
    for i in range(10):
        # Neighbours alternate high and low. Keep the right foreground panel on the outer edge.
        col,row=i%5,i//5
        j=2*col+row
        q=(j-4.5)
        rise=smooth(6.88+.085*(9-j),9.64+.065*(9-j),t)
        u=smooth(8.39+.065*(9-j),10.59+.055*(9-j),t)
        x=offset+330*c*q
        z=centre+330*s*q
        y=mix(mix(131.,151.,sweep)-144.+56*lift,(row-.5)*453.-83*cos(q*.63)+32*sin(j*1.93),rise)
        z-=rise*(320.*cos(.54*q)+128*row+56*sin(q*1.5))
        y-=rise*(1-u)*29.*sin(4.8*t-.975*j)
        join=1-smooth(11.95,12.48,t)
        home=np.array([(col-2)*(320-28*join),(row-.5)*(330-28*join)-2,F+9.])
        pos=mix(np.array([x,y,z]),home,u)
        pos[0]+=sin(pi*u)*54*sin(t*1.5+j*.43)
        pos[1]-=sin(pi*u)*53
        angle=yaw*.54+.042*sin(j*2.96)-.063
        r=.045*sin(2.*j)*sweep-.036
        pitch=.139-.024*cos(j*.73)
        angle=mix(angle,0.,u)+rise*(1.-u)*sin(3.1*t-.74*j)*.32
        r=mix(r,.0,u)+.148*sin(3.4*t-.78*j)*rise*(1.-u)
        pitch=mix(pitch,0.,u)-.223*rise*(1.-u)
        lag=t-12.5-row*1.54-col*.215
        flip=smooth(0.,.68,lag)
        angle+=pi*flip+.055*sin(min(1.,max(0.,lag-.68)/.29)*pi)
        pos[2]-=27.*sin(pi*flip)
        transforms.append(np.column_stack((mat(angle,r,pitch),pos)))
    return np.array(transforms,dtype='f'),floor

def shell():
    # Square, eased corners. Each contour ring is a separate milled bevel.
    pts=[];faces=[]
    def loop(d,z,alpha,matid):
        v=[]
        for j in range(4):
            for a in np.linspace(0,pi/2,17)+pi/2*j:
                dx,dy=cos(a),sin(a)
                x=123*(1 if j in [0,3] else -1)+(20-d)*dx
                y=128*(1 if j<2 else -1)+(20-d)*dy
                v.append([x,y,z,dx*sin(alpha),dy*sin(alpha),cos(alpha),matid])
        return v
    # Surface, hairline inlay, second ridge, rim, lacquer side and gilt edge.
    profile=[(9.2,9,0,0),(8.15,9,0,0),(7.85,9.36,-.94,1),(7.35,9.65,-.18,1),
             (6.85,9.36,1.22,1),(6.6,9.17,0,2),(5.44,9.38,-1.06,2),
             (5.25,9.75,-1.08,1),(4.9,10.24,-.82,1),(4.36,10.66,-.44,1),
             (3.82,10.83,-.21,1),(3.22,10.86,.06,1),(2.4,10.77,.33,1),(1.82,10.47,.56,1),
             (1.11,9.8,.82,1),(.63,9.1,1.07,1),(.22,8.2,1.28,1),(0,7.,pi/2,1),
             (0,5,pi/2,1),(.4,4.2,1.05,2),(.45,3.7,1.45,2),(.45,1.1,pi/2,3),
             (.24,.75,1.1,1),(.06,0,pi/2,1)]
    for side in [-1,1]:
        for j,(d,z,a,m) in enumerate(profile):
            row=loop(d,z*side,a if side==1 else pi-a,m)
            n=len(pts);cnt=len(row);pts+=row
            if not j:
                for i in range(1,cnt-1):faces.append([n,n+i,n+i+1])
            else:
                for i in range(cnt):
                    k=n+i;l=n+(i+1)%cnt
                    faces.extend([[k,l,k-cnt],[l,l-cnt,k-cnt]])
    return np.array(pts,'f'),np.array(faces,'i')

def cloth():
    u,v=780,46
    p=np.stack(np.meshgrid(np.linspace(-1.65,1.65,u),np.linspace(-1,1,v)),-1).reshape(-1,2).astype('f')
    a=np.arange(u*(v-1)).reshape(v-1,u)[:,:-1].reshape(-1,1)
    return p,(a+np.array([[0,1,u,u,1,u+1]])).astype('i')
