"""Articulate the Three Suns sculpture in its native (+Y down) coordinates."""
import math
import numpy as np
from pose import gate

STRIDE = .71
CUES = 8.12 + STRIDE*np.arange(5)
# One pass of the leading forefoot, rebound, hind impulsion, flight, reach.
# Inclination and neck counter-rotation, 4 upper and 4 lower joint angles.
# The second hind leg and far foreleg trail the near pair.
KEYS = np.array([
    [0,    -.38, .31,  -.53,-.66,-.12,.13,   -.18,.28,.25,-.21],
    [.116, -.39, .32,  -.92,-.96,.36,.60,    -.25,-.015,.33,.18],
    [.216, -.15, .15,  -1.06,-.69,.88,1.13,  -.66,-.80,-.47,-.40],
    [.32,   .14,-.03,  -.55,-.06,.49,.79,    -.66,-.65,-.39,-.32],
    [.49,   .17,-.12,  -.07,.14,-.05,.16,    -.23,-.15,-.08,-.03],
    [.67,   .035,-.02, .08,-.16,-.23,-.16,   -.04,.66,-.14,-.11],
    [.83,  -.18,.12,   -.20,-.44,-.28,-.31,  -.22,.81,-.10,-.05],
    [.945, -.32,.24,   -.41,-.56,-.25,-.14,  -.16,.45, .10,-.22],
])
# Do not mirror a single leap across every gate. The central stride has
# the longest suspension, and the last step drives a full exit to the right.
CRESTS = np.array([.48, .44, .46, .53, .56, .55])
RISES = np.array([99, 92, 72, 77, 96, 101])
SIZES = np.array([.412, .447, .473, .49, .472, .45, .401])
REACH = np.array([.91,1.08,1.14,.94,.89,1.18])
PIVOTS = [(307,199),(312,204),(477,244),(477,244)]
KNEES = [(199,223),(187,178),(590,306),(555,328)]
BENDS = [.5,.64,.56,.57]

def smooth(u):
    v = np.clip(u,0,1)
    return v*v*(3-2*v)

def hermite(a,b,c,d,u):
    return b+.5*u*(c-a+u*(2*a-5*b+4*c-d+u*(3*(b-c)+d-a)))

def angles(k,u):
    peak = CRESTS[k]
    # Map the apex to the extension pose with a continuous time warp.
    f = u + (.49-peak)*u*(1-u)/(peak*(1-peak))
    j = np.searchsorted(KEYS[:,0], f, side='right')-1
    ids = np.arange(j-1,j+3)
    times = KEYS[ids%len(KEYS),0]+ids//len(KEYS)
    a,b,c,d = KEYS[ids%len(KEYS),1:]
    duration = times[2]-times[1]
    s = (f-times[1])/duration
    left = (c-a)*duration/(times[2]-times[0])
    right = (d-b)*duration/(times[3]-times[1])
    v = b+(c-b)*smooth(s)+s*(1-s)*((1-s)*left-s*right)
    span = math.sin(math.pi*u)**2
    v[2:] *= 1 + (REACH[k]-1)*span
    # Reach uphill, tuck over the high lintel and open out into the descent.
    v[3] += span*(.08,.04,.15,-.15,-.18,.07)[k]
    v[7] += span*(.09,.26,-.25,.49,.07,.36)[k]
    v[4] += span*(-.18,.24,-.17,.06,-.13,-.12)[k]
    v[0] += span*(.026,.07,.025,-.075,-.045,.16)[k]
    v[1] -= span*(.13,.06,-.04,.044,-.07,.09)[k]
    return v

def rotate(points,pivot,angle):
    c,s = np.cos(angle),np.sin(angle)
    x,y = points[:,0]-pivot[0], points[:,1]-pivot[1]
    points[:,0], points[:,1] = pivot[0]+x*c-y*s, pivot[1]+y*c+x*s
    x,y = points[:,3].copy(),points[:,4].copy()
    points[:,3], points[:,4] = x*c-y*s,y*c+x*s

def bend(points,i,angles,root=1,lower=1):
    rotate(points,KNEES[i],angles[i+6]*lower)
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
    # Plant the actual leading hoof from loom.sculpt, including foreshortening.
    t = CUES[i]
    a = angles(i+1,0.)
    tip = np.array([[144.,255.,38.,0,0,0]])
    bend(tip,1,a)
    project(tip,a[0],yaw_at(t),SIZES[i+1])
    return np.array(gate(i,t))-tip[0,:2]

MARKS = np.array([(-208,460), *(mark(i) for i in range(5)), (2075,228)])

def motion(t):
    p = np.clip((t-CUES[0])/STRIDE+1,0,5.99999)
    k = int(p)
    u = p-k
    args = [max(0,k-1),k,k+1,min(6,k+2)]
    x,y = hermite(*MARKS[args],u)
    size = hermite(*SIZES[args],u)
    peak = CRESTS[k]
    f = u+(0.5-peak)*u*(1-u)/(peak*(1-peak))
    # A rounded take-off and landing around a ballistic central arc.
    arc = math.sin(math.pi*f)**1.8
    y -= RISES[k]*arc
    return np.array([x,y]),angles(k,u),size

class Stride:
    def __init__(self,vertices):
        self.bind = vertices
        self.limbs = []
        for i in range(4):
            ids = np.flatnonzero(vertices[:,10]==i+1)
            # The hoof has its own UV origin. Keep it rigid with the shin.
            u = np.where(vertices[ids,9]==3,1,vertices[ids,6])
            self.limbs.append((ids,smooth((u-.09)/.20),smooth((u-BENDS[i]+.085)/.17)))
        self.neck = np.flatnonzero((vertices[:,10]==0)&(vertices[:,1]<177))
        self.influence = smooth((177-vertices[self.neck,1])/67)

    def sample(self,t):
        origin,a,size = motion(t)
        v = self.bind.copy()
        neck = v[self.neck]
        rotate(neck,(298,145),a[1]*self.influence)
        v[self.neck] = neck
        for i,(ids,root,lower) in enumerate(self.limbs):
            leg = v[ids]
            bend(leg,i,a,root,lower)
            v[ids] = leg
        project(v,a[0],yaw_at(t),size)
        return v,origin
