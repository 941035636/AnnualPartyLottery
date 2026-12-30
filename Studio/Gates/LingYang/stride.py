"""A five-bound gallop on the Three Suns sculpture. Native +Y is down, +X is towards the tail."""
import math
import numpy as np
from pose import gate

STRIDE = .71
CUES = 8.12 + STRIDE*np.arange(5)
SIZES = np.array([.412, .447, .473, .49, .472, .45, .401])
RISES = [100, 84, 74, 82, 91, 116]
SUSPENSION = [.57,.60,.59,.55,.58,.63]
# Phase zero is the leading forefoot tapping the seal. Chest dips first,
# pelvis loads after it. Neck and tail follow the chest by a few frames.
# phase   pitch, neck,   far/near shoulder, far/near carpus, tail
FRONT = np.array([
    [0,    -.34, .24,   -.48,-.79,   .77, .30, -.12],
    [.074, -.39, .205,  -.80,-.98,   .96,-.27, -.20],
    [.145, -.27, .09,   -1.13,-1.18, .77,-.62, -.09],
    [.22,  -.068,.08,  -1.04,-.95,  .49,-.81,  .24],
    [.31,   .132,-.06,  -.62,-.53,   .25,-.43,  .37],
    [.43,   .19,-.155,  -.39,-.16,  -.06,-.02,  .22],
    [.556,  .131,-.127, -.13,.09,    .29, .29, -.09],
    [.682,  .025,-.025,  .01,.045,   .36, .69, -.36],
    [.807, -.116,.09,    .04,-.16,   .39, .78, -.28],
    [.924, -.245,.18,   -.18,-.49,   .55, .63, -.06],
])
# The four angles below are measured from vertical in the plane of
# motion. The fetlock trails the hock and releases last, even on recovery.
# phase    thigh  tibia  cannon  hoof
HIND = np.array([
    [0,      -50,   74,    -34,  14],
    [.082,   -61,   62,    -44,   3],
    [.158,   -56,   55,    -32,  -4],
    [.232,   -29,   49,    -16,  10],
    [.31,      5,   51,     16,  40],
    [.403,    26,   61,     37,  53],
    [.53,     34,   72,     54,  65],
    [.645,    23,   78,     42,  71],
    [.76,     -4,   83,     12,  58],
    [.875,   -29,   81,    -14,  35],
])
PIVOTS = [(307,199),(312,204)]
KNEES = [(199,223),(187,178)]
BENDS = [.5,.64]

def smooth(u):
    v = np.clip(u,0,1)
    return v*v*(3-2*v)

def curve(a,b,left,right,s):
    return a+(b-a)*smooth(s)+s*(1-s)*((1-s)*left-s*right)

def cycle(keys,f):
    f %= 1
    ids = np.searchsorted(keys[:,0],f,side='right') + np.arange(-2,2)
    times = keys[ids%len(keys),0]+ids//len(keys)
    a,b,c,d = keys[ids%len(keys),1:]
    duration = times[2]-times[1]
    return curve(b,c,(c-a)*duration/(times[2]-times[0]),
                 (d-b)*duration/(times[3]-times[1]),(f-times[1])/duration)

def step(t):
    p = np.clip((t-CUES[0])/STRIDE+1,0,5.99999)
    return int(p),p-int(p)

def angles(k,u):
    span=math.sin(math.pi*u)**2
    v=cycle(FRONT,u + (.58-SUSPENSION[k])*span)
    v[0]+=span*(.06,.045,.06,-.04,-.058,.135)[k]
    v[1]-=span*(.055,.02,.065,-.014,-.015,.07)[k]
    v[2]+=span*(.05,-.09,.115,-.26,-.115,.03)[k]
    v[3]+=span*(.08,.04,.11,-.095,-.14,.10)[k]
    v[5]+=span*(.09,.24,-.20,.29,.045,.23)[k]
    return v

def rotate(points,pivot,angle):
    c,s = np.cos(angle),np.sin(angle)
    x,y = points[:,0]-pivot[0], points[:,1]-pivot[1]
    points[:,0], points[:,1] = pivot[0]+x*c-y*s, pivot[1]+y*c+x*s
    x,y = points[:,3].copy(),points[:,4].copy()
    points[:,3], points[:,4] = x*c-y*s,y*c+x*s

def bend(points,i,angles,root=1,lower=1):
    rotate(points,KNEES[i],angles[i+4]*lower)
    rotate(points,PIVOTS[i],angles[i+2]*root)

def project(points,pitch,yaw,size):
    rotate(points,(391,215),pitch)
    x,z = points[:,0]-391,points[:,2].copy()
    co,si = math.cos(yaw),math.sin(yaw)
    points[:,2] = x*si+z*co
    depth = size*1320/(1320-points[:,2])
    points[:,0] = (z*si-x*co)*depth
    points[:,1] = (points[:,1]-215)*depth
    nx,nz = points[:,3].copy(),points[:,5].copy()
    points[:,3],points[:,5] = nz*si-nx*co, nx*si+nz*co

def yaw_at(t):
    return .153*math.sin(3.37*t-.9)+.066*math.cos(1.7*t)

def mark(i):
    t=CUES[i]
    a=angles(i+1,0)
    tip=np.array([[144.,255.,38.,0,0,0]])
    bend(tip,1,a)
    project(tip,a[0],yaw_at(t),SIZES[i+1])
    return np.array(gate(i,t))-tip[0,:2]

MARKS=np.array([(-208,460),*(mark(i) for i in range(5)),(2075,228)])

def motion(t):
    k,u=step(t)
    i,j=max(0,k-1),min(6,k+2)
    def path(keys):
        return curve(keys[k], keys[k+1], .5*(keys[k+1]-keys[i]),
                     .5*(keys[j]-keys[k]),u)
    x=path(MARKS[:,0]) - 5*math.sin(2*math.pi*(u-.08)) - 5*math.sin(.16*math.pi)
    size=path(SIZES)
    # Preserve downward velocity at contact. Land, compress, spring off
    # the hind pair, follow the long floating arc, then lead with the chest.
    y0,y1=MARKS[k:k+2,1]
    crest=SUSPENSION[k]
    load=15*size/.47
    top=(y0+y1)*.5-RISES[k]
    if u<.135:
        y=curve(y0,y0+load,231*.135,0,u/.135)
    elif u<.30:
        y=curve(y0+load,y0-13,0,-340*.165,(u-.135)/.165)
    elif u<crest:
        y=curve(y0-13,top,-340*(crest-.30),0,(u-.30)/(crest-.30))
    else:
        y=curve(top,y1,0,231*(1-crest),(u-crest)/(1-crest))
    return np.array([x,y]),angles(k,u),size


def contact_point(target, z, yaw, size):
    """Inverse projection onto the plane of a planted toe."""
    c,s=math.cos(yaw),math.sin(yaw)
    x=(z*s-target[0]*(1-z*c/1320)/size)/(c-target[0]*s/(1320*size))
    return np.array([x,target[1]*(1-(x*s+z*c)/1320)/size])

def fore_contact(t,origin,a,size):
    # The front knee folds while the shoulder moves over the planted tip.
    beat=round((t-CUES[0])/STRIDE)
    if not 0<=beat<len(CUES): return
    u=(t-CUES[beat])/STRIDE
    grip=smooth((u+.056)/.052)*smooth((.135-u)/.063)
    if grip<=0: return
    target=contact_point(np.array(gate(beat,t))-origin,38,yaw_at(t),size)
    c,s=math.cos(a[0]),math.sin(a[0])
    local=np.array([[c,s],[-s,c]])@target+[391,215]
    upper=np.subtract(KNEES[1],PIVOTS[1])
    lower=np.subtract([144,255],KNEES[1])
    v=local-PIVOTS[1]
    l,h=np.linalg.norm(upper),np.linalg.norm(lower)
    knee=-math.acos(np.clip((v@v-l*l-h*h)/(2*l*h),-1,1))
    shoulder=math.atan2(v[1],v[0])-math.atan2(h*math.sin(knee),l+h*math.cos(knee))
    base=math.atan2(upper[1],upper[0])
    for j,angle in ((3,shoulder-base),(5,knee+base-math.atan2(lower[1],lower[0]))):
        a[j]+=grip*math.remainder(angle-a[j],2*math.pi)

class HindLeg:
    """Repose the actual loft rings, keeping their goldwork, depth and taper."""
    def __init__(self,vertices,near):
        self.near=near
        mask=vertices[:,10]==(4 if near else 3)
        self.ids=np.flatnonzero(mask & (vertices[:,9]==0))
        self.foot=np.flatnonzero(mask & (vertices[:,9]==3))
        self.hip=np.array([475.,241.] if near else [478.,232.])
        self.ankle=np.array([605,385] if near else [651,364])
        self.length=np.array([61.,62.,67.,28.] if near else [62.,66.,70.,31.])
        self.roll=math.atan2(18,21) if near else math.atan2(25,23)
        rings=vertices[self.ids].reshape(-1,33 if near else 29,11)
        self.u=rings[:,0,6]
        self.v=rings[0,:,7]
        self.r=rings[:,0,8]
        self.z=rings[:,:,2]
        self.knots=np.array([0,.20,.40,.6,1] if near else [0,1/9,3/9,5/9,1])
        self.tipZ=40 if near else -42

    def joints(self,t,origin,pitch,size):
        k,u=step(t)
        # Shorter recovery on the off-side. The two knees never open in unison.
        f=u+(.58-SUSPENSION[k])*math.sin(math.pi*u)**2
        if not self.near:
            f += .064*math.cos(2*math.pi*(u-.38))
        rot=cycle(HIND,f)
        weight=math.sin(math.pi*u)**2
        rot+=weight*np.array([1.,.45,.85,.72])*(6,1,-6,5,-2,7)[k]
        if not self.near:
            rot+=np.array([10,4,9,6])*(.8+.2*math.cos(2*math.pi*(u-.56)))
        rot=np.radians(rot)
        # Plant on the same temporary support as the forehoof. Solve in
        # camera space, accounting for the sculpture's perspective and pitch.
        grip=smooth((u-.02)/.126)*smooth((.35-u)/.11)
        if k and grip>0:
            target=np.array(gate(k-1,t))-origin
            target[0]-=26 if self.near else 53
            target[1]-=1 if self.near else 4
            point=contact_point(target,self.tipZ,yaw_at(t),size)
            c,s=math.cos(pitch),math.sin(pitch)
            delta=point-np.array([[c,-s],[s,c]])@(self.hip-[391,215])
            # Damped solve leaves toe roll intact, even for a foreshortened view.
            solved=rot.copy()
            for _ in range(6):
                xx=self.length*np.sin(solved)
                yy=self.length*np.cos(solved)
                err=delta-[xx.sum(),yy.sum()]
                J=np.array([yy[:3],-xx[:3]])
                solved[:3]+=np.clip(J.T@np.linalg.solve(J@J.T+np.eye(2)*24,err),-.21,.21)
            rot+=(solved-rot)*grip
        local=rot+pitch
        offsets=self.length[:3,None]*np.stack([np.sin(local[:3]),np.cos(local[:3])],1)
        return np.vstack([self.hip+[-25,-6],self.hip,self.hip+offsets.cumsum(axis=0)]),local[3]

    def pose(self,v,t,origin,pitch,size):
        knots,foot_angle=self.joints(t,origin,pitch,size)
        # Round the stifle and hock without stretching the calf between them.
        u=self.u
        lines=np.diff(knots,axis=0)/np.diff(self.knots)[:,None]
        line=knots[0]+u[:,None]*lines[0]
        for i,width in enumerate([.086,.083,.051],1):
            d=u-self.knots[i]
            blend=np.maximum(d,0)+np.maximum(width-np.abs(d),0)**2/(4*width)
            line+=blend[:,None]*(lines[i]-lines[i-1])
        tangent=np.gradient(line,axis=0)
        across=np.stack([-tangent[:,1],tangent[:,0]],1)
        across/=np.linalg.norm(across,axis=1)[:,None]
        offset=(self.r[:,None]*np.cos(self.v))[:,:,None]*across[:,None,:]
        points=np.dstack([line[:,None,:]+offset,self.z])
        du=np.gradient(points,axis=0)
        dv=np.roll(points[:,:-1],-1,axis=1)-np.roll(points[:,:-1],1,axis=1)
        n=np.cross(np.concatenate((dv,dv[:,:1]),axis=1),du)
        n/=np.maximum(1e-6,np.linalg.norm(n,axis=2)[:,:,None])
        v[self.ids,:3]=points.reshape(-1,3)
        v[self.ids,3:6]=n.reshape(-1,3)
        hoof=v[self.foot]
        rotate(hoof,self.ankle,self.roll-foot_angle)
        hoof[:,:2]+=knots[-1]-self.ankle
        v[self.foot]=hoof

class Stride:
    def __init__(self,vertices):
        self.bind=vertices
        self.hinds=[HindLeg(vertices,side) for side in (False,True)]
        self.limbs=[]
        for i in range(2):
            ids=np.flatnonzero(vertices[:,10]==i+1)
            u=np.where(vertices[ids,9]==3,1,vertices[ids,6])
            self.limbs.append((ids,smooth((u-.09)/.20),smooth((u-BENDS[i]+.085)/.17)))
        self.neck=np.flatnonzero((vertices[:,10]==0)&(vertices[:,1]<177))
        self.influence=smooth((177-vertices[self.neck,1])/67)
        self.tail=np.flatnonzero((vertices[:,10]==0)&(vertices[:,0]>510)&(vertices[:,1]<247)&(vertices[:,2]<0))
        self.tail_weight=smooth((vertices[self.tail,0]-510)/43)

    def sample(self,t):
        origin,a,size=motion(t)
        fore_contact(t,origin,a,size)
        v=self.bind.copy()
        neck=v[self.neck]
        rotate(neck,(298,145),a[1]*self.influence)
        v[self.neck]=neck
        tail=v[self.tail]
        rotate(tail,(514,232),a[6]*self.tail_weight)
        v[self.tail]=tail
        for i,(ids,root,lower) in enumerate(self.limbs):
            leg=v[ids]
            bend(leg,i,a,root,lower)
            v[ids]=leg
        for leg in self.hinds:
            leg.pose(v,t,origin,a[0],size)
        project(v,a[0],yaw_at(t),size)
        return v,origin
