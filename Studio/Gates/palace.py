"""Lacquer joinery, lattice, brass studs and knockers. Stage coordinates use positive z towards the audience."""
import numpy as np, mapbox_earcut as cut
from pathlib import Path
from math import pi,cos,sin
from fontTools.ttLib import TTFont
from fontTools.pens.basePen import BasePen
from functools import lru_cache

class Contours(BasePen):
    def __init__(self,g):
        super().__init__(g)
        self.curves=[]
    def _moveTo(self,p):self.curves.append([p])
    def _lineTo(self,p):self.curves[-1].append(p)
    def _curveToOne(self,b,c,d):
        a=self.curves[-1][-1]
        for k in range(1,10):
            t=k/9.; u=1-t
            self._lineTo(tuple(u**3*x+3*t*u*u*y+3*t*t*u*z+t**3*w for x,y,z,w in zip(a,b,c,d)))
    def _closePath(self):pass
    def _endPath(self):pass

@lru_cache(None)
def glyphs():
    font=TTFont(Path(__file__).resolve().parents[1]/'Source/Assets/Resources/NotoSerifCJKsc-SemiBold.otf' if (Path(__file__).resolve().parents[1]/'Source').exists() else Path(__file__).resolve().parents[2]/'Assets/Resources/NotoSerifCJKsc-SemiBold.otf')
    cmap=font.getBestCmap(); g=font.getGlyphSet()
    out=[]
    for ch in '福禄寿喜财':
        pen=Contours(g);g[cmap[ord(ch)]].draw(pen)
        allv=np.concatenate(pen.curves)
        c=(allv.max(0)+allv.min(0))/2
        pts=[(np.array(p)-c)*[.064,-.064] for p in pen.curves if len(p)>2]
        def inside(p,Q):
            x,y=p; a,b=Q.T; u,v=np.roll(Q,1,axis=0).T
            return np.count_nonzero(((b>y)!=(v>y)) & (x<(u-a)*(y-b)/(v-b+1.e-9)+a))%2==1
        depths=[sum(inside(p[0],q) for q in pts if q is not p) for p in pts]
        out.append([[p]+[q for q,d2 in zip(pts,depths) if d2==d+1 and inside(q[0],p)] for p,d in zip(pts,depths) if not d%2])
    return out

class Palace:
    def __init__(self):
        self.v=[];self.i=[];self.k=0;self.gate=0;self.part=0;self.param=0.
    def add(self,xyz,norm,idx,mat):
        v=np.asarray(xyz,dtype='f').reshape(-1,3)
        attrs=np.empty((len(v),10),'f')
        attrs[:,:3]=v;attrs[:,3:6]=np.broadcast_to(np.asarray(norm).reshape(-1,3),(len(v),3))
        attrs[:,6:]=[mat,self.part,self.gate,self.param]
        self.v.append(attrs);self.i.append(np.asarray(idx,'i').ravel()+self.k);self.k+=len(v)
    def face(self,pts,z,mat):
        if isinstance(pts[0],(list,tuple)) or np.asarray(pts[0]).ndim==1:pts=[pts]
        ring=np.vstack(pts).astype('f')
        idx=cut.triangulate_float32(ring,np.cumsum([len(p) for p in pts]).astype('uint32'))
        self.add(np.c_[ring,np.full(len(ring),z)],[0,0,1],idx,mat)
    def box(self,x,y,z,w,h,deep,mat,bevel=1):
        # front coordinate z. recessed side faces, cut corner bevel
        a,b=w/2,h/2; bevel=min(bevel,.86*min(a,b),deep*.95)
        def corners(hx,hy,Z):return np.array([[x-hx,y-hy,Z],[x+hx,y-hy,Z],[x+hx,y+hy,Z],[x-hx,y+hy,Z]])
        front=corners(a-bevel,b-bevel,z);mid=corners(a,b,z-bevel);rear=corners(a,b,z-deep)
        quads=[front,rear];ns=[[0,0,1],[0,0,-1]]
        for i,(dx,dy) in enumerate([(0,-1),(1,0),(0,1),(-1,0)]):
            j=(i+1)%4
            quads.extend(([front[i],front[j],mid[j],mid[i]],[mid[i],mid[j],rear[j],rear[i]]))
            ns.extend(([dx*.74,dy*.74,.68],[dx,dy,0]))
        self.add(quads,np.repeat(ns,4,axis=0),np.arange(10)[:,None]*4+[0,1,2,0,2,3],mat)
    def surface(self,p,n,mat):
        ids=np.arange(p.shape[0]*p.shape[1]).reshape(p.shape[:2])
        l=ids[:-1,:-1]
        self.add(p,n,l[...,None]+np.array([0,1,p.shape[1]+1,0,p.shape[1]+1,p.shape[1]]),mat)
    def bead(self,x,y,z,rx,ry,rz,mat,sub=12):
        a,b=np.meshgrid(np.linspace(0,2*pi,sub+1),np.linspace(-pi/2,pi/2,1+max(5,sub//2)))
        n=np.stack([np.cos(a)*np.cos(b),np.sin(b),np.sin(a)*np.cos(b)],-1)
        self.surface(n*[rx,ry,rz]+[x,y,z],n,mat)
    def pipe(self,pts,z,width,mat,segs=6):
        q=np.array(pts,float);q=q[np.r_[True,np.linalg.norm(q[1:]-q[:-1],axis=1)>.00001]]
        if len(q)<2:return
        vec=np.gradient(q,axis=0);vec=vec/np.maximum(.00001,np.linalg.norm(vec,axis=1)[:,None])
        n=np.c_[vec[:,1],-vec[:,0],np.zeros(len(vec))]
        a=np.linspace(0,2*pi,segs+1)
        normal=n[:,None,:]*np.cos(a)[None,:,None]+np.array([0,0,1])[None,None,:]*np.sin(a)[None,:,None]
        self.surface(np.c_[q,np.full(len(q),z)][:,None,:]+normal*(width/2.),normal,mat)
    def ring(self,x,y,z,r,w,mat,k=56,s=8):
        a=np.linspace(0,2*pi,k+1)
        self.pipe(np.stack((x+r*np.cos(a),y+r*np.sin(a)),1),z,w,mat,s)
    def fret(self,sign,top,z=8):
        # pierced lattice, double summer key pattern
        def stroke(points,w=3):
            q=[(sign*(151-x),top+y) for x,y in points]
            for (x,y),(a,b) in zip(q,q[1:]):
                self.box((x+a)/2,(y+b)/2,z,abs(x-a)+w,abs(y-b)+w,4,1,.73)
        stroke([(0,7),(153,7)],3.4)
        stroke([(0,88),(27,88),(27,65),(57,65),(57,48),(152,48)],3.)
        stroke([(0,76),(14,76),(14,53),(44,53),(44,36),(63,36),(63,19),(36,19),(36,42),(8,42),(8,14),(23,14),(23,28),(0,28)])
        stroke([(0,60),(22,60),(22,36),(52,36),(52,3)],2.5)
        stroke([(76,7),(76,36),(106,36),(106,25),(93,25),(93,7)],2.6)
        stroke([(64,41),(64,30),(83,30),(83,17),(118,17),(118,47)],2.4)
        stroke([(111,6),(111,29),(141,29),(141,16),(129,16),(129,47)],2.6)
        stroke([(19,2),(19,22),(44,22),(44,34)],1.7)
    def architecture(self,g):
        self.gate=g;self.part=0;self.param=0.
        # Threshold and plinth
        self.box(0,800,18,354,19,76,3,3.5)
        self.box(0,792,20,349,4,62,1,1)
        self.box(0,809,28,365,5,85,2,1.1)
        self.box(0,817,32,371,11,90,3,2)
        self.box(0,814,33,370,1.5,80,1,.51)
        for h in [-1,1]:
            # gilded jambs and tapered block feet
            self.box(h*161,402,6,23,782,50,3,3)
            self.box(h*164,400,9,10,770,40,0,3)
            for off,w in [(151,4),(158,1.7),(171,3)]:
                self.box(h*off,399,12,w,777,8,1,w*.32)
            for y,ww,hh in [(763,28,45),(41,26,48)]:
                self.box(h*161,y,15,ww,hh,54,2,2)
                self.box(h*161,y,17,ww-7,hh-7,3,3,1.2)
                self.bead(h*161,y,18,5,9,3,1)
                for k in [-1,1]:self.box(h*161,y+hh*.48*k,17,ww+2,4,57,1,1)
            self.fret(h,19)
        self.box(0,11,16,354,15,56,3,2)
        self.box(0,4,18,361,5,59,1,1.6)
        self.box(0,20,15,350,4,57,1,1.1)
        self.box(0,45,-5,303,51,20,3,4)
        for i in [-1,1]:
            self.bead(176*i,8,7,5.,9,7,1)
            self.box(i*174,9,16,7,16,52,2,1.9)
        self.ring(0,46,13,17,4,1)
        self.bead(0,46,13,14,14,3,3,24)
        for s in [-1,1]:
            self.pipe([(0,32),(s*14,46),(0,60)],16,3,1)
        self.bead(0,46,17,6,6,4,1)
        for h in [-1,1]:
            self.part=h
            self.box(h*75.2,431,0,149.6,722,13,0,2)
            for d in [5,140]:
                self.box(h*d,429,1.5,2.5,709,3.5,2,.62)
            self.box(h*3.3,429,1.8,2.2,716,2,1,.63)
            for d in (88,777): self.box(h*72,d,1.7,134,2.7,3,2,1)
            for y in [140,198,568,672,731]:
                for x in [28,76,124]:
                    self.bead(h*x,y,.5,5.4,5.4,2.,2)
                    self.bead(h*x,y,2.4,4.15,4.15,3.5,1)
            # pair of eight-petal chased escutcheons with brass knockers
            x=h*42
            self.bead(x,481,1.1,28,28,1.9,2,24)
            for a in np.arange(8)*pi/4:
                self.bead(x+cos(a)*21,481+sin(a)*21,8,7.,7.,3.,1)
            self.ring(x,481,10.,21,3.8,1,36)
            self.bead(x,481,9,19,19,8,2,22)
            self.bead(x,481,14,12,13,10,1,22)
            self.ring(x,510,24.,22,5.7,1,52,10)
            self.bead(x,489,24,7,9,6,1)
        self.part=3
        # hanging plaque above the name in the open doorway
        self.ring(0,252,-32,51,2.6,1,88)
        self.ring(0,252,-32,45,1.8,1,88)
        for points in glyphs()[g]:
            self.face([p+[0,252] for p in points],-30,5)
        for s in [-1,1]:
            self.pipe([(s*9,63),(s*9,202)],-32,2.5,1)
            self.bead(s*9,164,-31,3.2,6,3,1)
    def emblem(self,g):
        import insignia
        self.gate=g;self.part=2;self.param=0.
        def stroke(pts,width=2,color=0):
            self.param+=.008
            self.pipe(np.array(pts)*1.018+[0.,332.],5.+self.param,width,[1,3,2,4,5][color],6)
        def fill(pts,color=0):
            self.param+=.008
            self.face(np.array(pts)*1.018+[0.,332.],5.+self.param,[1,3,2,4,5][color])
        self.ring(0,332,4,98,1.45,1,116)
        self.ring(0,332,4,93,2.55,2,116)
        a=np.linspace(0,2*pi,240)
        radius=86.+np.cos(a*8)*3.4
        stroke(np.c_[np.cos(a)*radius,np.sin(a)*radius],1.6)
        for f in np.arange(8)*pi/4:
            self.bead(cos(f)*93,332+sin(f)*93,5.,3.,3.,1.5,1)
        insignia.draw(g,stroke,fill)
    def mesh(self):
        for g in range(5):
            self.architecture(g)
            if (Path(__file__).parent/'insignia.py').exists():self.emblem(g)
        return np.vstack(self.v),np.concatenate(self.i)
