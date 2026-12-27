"""Draw the metalwork as a height field. Coordinates are in plaque design units."""
import numpy as np, cv2 as cv
from math import sin,cos,pi
gold,pale,clay,teal=152,240,75,9
class Die:
    def __init__(self,w,h,ss):
        self.w,self.h,self.s=w,h,ss
        self.im=np.zeros((h*ss,w*ss),np.uint8)
    def xy(self,a):
        return np.rint(np.array(a)*self.s).astype('int32')
    def line(self,p,width=1,c=gold):
        cv.polylines(self.im,[self.xy(p)],False,c,max(1,round(width*self.s)))
    def fill(self,p,c=gold):
        cv.fillPoly(self.im,[self.xy(p)],c)
    def pearl(self,x,y,r,c=pale):
        cv.circle(self.im,(round(x*self.s),round(y*self.s)),max(1,round(r*self.s)),c,-1)
    def star(self,x,y,r):
        a=np.arange(60)*pi/30
        self.fill(np.c_[x+.73*r*np.cos(a)**3,y+r*np.sin(a)**3],pale)
    def path(self,ps,width,col=gold,origin=(0,0),scale=(1,1)):
        p=np.array(ps); k=np.linspace(0,1,32)[:,None]; b=1-k
        out=np.concatenate([b**3*p[i]+3*b*b*k*p[i+1]+3*k*k*b*p[i+2]+k**3*p[i+3] for i in range(0,len(p)-1,3)])
        out=out*scale+origin
        if width<0: self.fill(out,col)
        else: self.line(out,width,col)
    def cloud(self,x,y,s,flip=1,jade=False):
        def draw(pts,w=-1,c=gold):
            self.path(np.reshape(pts,(-1,2)),w*s,c,(x,y),(s*flip,s))
        # A tapered lingzhi scroll, three lobes, returning hook and two separated tails.
        p=[-130,30,-78,54,-76,3,-44,17,-67,12,-59,-18,-38,-16,-31,-48,11,-42,16,-19,
            42,-25,48,13,16,13,34,19,51,15,68,0,54,23,22,37,1,26,-48,5,-47,69,-130,30]
        draw(p,-1,teal if jade else clay)
        draw(p,2.15,pale)
        draw([-128,30,-64,58,-59,-4,-13,12,22,27,44,12,62,5],1.45,pale)
        draw([-46,9,-60,-1,-42,-20,-34,-5,-30,-1,-39,4,-41,-3],2.45)
        draw([-38,-10,-25,-30,-4,-21,-2,-7,0,13,-31,8,-27,-9,-20,7,-3,-4,-15,-14,-21,-19,-34,-14,-38,-10],-1,pale)
        draw([-33,-18,-17,-46,15,-32,9,-10,34,-29,45,10,14,8,29,-1,18,-8,12,-3,0,10,-11,8,-9,8,14,-7,-9,-35,-33,-18],-1,gold)
        draw([-92,55,-37,65,-45,16,-1,33,18,39,40,35,53,25],1.8)
        draw([-58,52,-22,39,-43,28,-1,41],1.1,pale)
    def horn(self,x,y,r,f=1):
        def curve(a,v):
            th=pi*.56-2.59*pi*a
            rad=r*(1.-a*.976)**.87
            thick=r*(.197*(1-a)**.69+.006)
            u=rad+v*thick
            return np.stack([x+f*(u*np.cos(th)+.143*r*a*a),y+u*np.sin(th)-.19*r*a*a],axis=-1)
        a=np.linspace(0,.998,475)
        lo,hi=curve(a,-1),curve(a,1)
        self.fill(np.vstack((hi,lo[::-1])),clay)
        # Raised flutes separated by curved grooves, narrowing continuously into the tip.
        for j in range(20):
            start=j/20;stop=(j+1)/20-.003
            v=np.linspace(-1,1,28)
            aa=np.clip(start+.011*(1-v*v)*(1.-.35*start),0,.999)
            bb=np.clip(stop+.011*(1-v*v)*(1.-.35*stop),0,.999)
            self.fill(np.vstack((curve(aa,v),curve(bb,v)[::-1])),gold)
            self.line(curve(aa,v),r*.012*(1-start)+.18,0)
            self.line(curve(aa+.004,v),r*.009*(1-start)+.12,pale)
        self.line(lo,r*.014,pale)
        self.line(hi,r*.014,pale)
        self.line(curve(a,.64),r*.010,pale)
        self.line(curve(a,-.71),r*.013,clay)
    def finish(self,bevel):
        h=self.im; mask=h>0
        d=cv.distanceTransform(mask.astype('uint8'),cv.DIST_L2,5)/self.s
        # Each gold cell has its own rounded shoulder, inset grooves and a polished crown.
        b=np.sqrt(1.-np.maximum(0.,1.-d/bevel)**2)*bevel*.9+np.sqrt(d)*.33
        b+=(h.astype('float32')/255)*mask*.21*bevel
        b=cv.GaussianBlur(b,(0,0),.21*self.s)
        dy,dx=np.gradient(b)
        norm=np.sqrt((dx**2+dy**2)*self.s**2+1)
        out=np.stack((127.5-126*dx*self.s/norm,127.5-126*dy*self.s/norm,h,255.*mask),-1).astype('u1')
        return out
def sigil():
    m=Die(286,296,6)
    m.horn(188,167,69)
    m.cloud(145,225,1.02)
    m.cloud(87,245,.47,1,True)
    m.path([(25,215),(68,238),(86,183),(116,218)],1.5,pale)
    m.path([(52,218),(77,217),(84,188),(111,202)],1.1)
    m.path([(152,266),(186,271),(249,255),(255,203)],1.2)
    m.star(110,126,6);m.star(130,109,3)
    for i in range(21):
        a=.17+i*.087
        m.pearl(190+cos(a)*89,166-sin(a)*89,.55+.25*sin(a*3))
    return m.finish(5.0)
def tapestry():
    m=Die(1566,626,2)
    for f in (-1,1):
        m.horn(783+f*268,257,242,f)
        m.cloud(783+f*508,463,1.26,-f,True)
        m.cloud(783+f*581,163,1.45,-f)
        m.cloud(783+f*596,333,.67,-f)
        m.cloud(783+f*337,532,.87,-f)
        m.cloud(783+f*112,119,1.25,-f,True)
        def wing(y,k,w,c):
            m.path([(0,498+y),(180,522+y),(258,585+y),(397,576+y),
                    (578,565+y),(514,208+k),(746,283+k)],w,c,(783,0),(f,1))
        for j in range(7):wing(-j*6,-j*7,2.8 if j%3==0 else 1.1,pale if j%2==0 else gold)
        for j in range(5):
            m.path([(175,65-5*j),(345,-37+6*j),(484,198+4*j),(724,77+6*j)],1.8 if j%2==0 else .7,gold,(783,0),(f,1))
        for i in range(53):
            a=i/52
            m.pearl(783+f*(147+a*524),66+52*sin(a*3.93),1.6)
        for u,v,r in [(183,158,12),(472,74,16),(689,377,11),(559,530,8),(611,488,13),(428,553,7),(706,158,7)]:
            m.star(783+f*u,v,r)
        # Central ruyi pendant, one mirrored half per horn.
        for j in range(3):
            m.path([(0,385-17*j),(56,327-7*j),(167-17*j,357),(154-18*j,248),
                    (147-18*j,188),(93-11*j,200),(79-j*9,216),(59-j*6,155+j*14),(26,148+j*14),(0,148+j*14)],5 if j==0 else 2.4,
                    pale if j!=1 else gold,(783,0),(f,1))
        m.path([(0,339),(46,301),(111,313),(103,249),(99,221),(57,231),(69,257),
                (32,239),(48,201),(0,191),(12,223),(3,238),(31,264),(46,280),(77,275),(78,255),
                (85,298),(22,292),(0,339)],-1,gold,(783,0),(f,1))
        m.cloud(783+f*119,408,1.43,-f)
        m.path([(0,568),(60,519),(182,558),(242,452)],4.2,pale,(783,0),(f,1))
        m.path([(0,535),(36,484),(115,530),(150,469)],2,gold,(783,0),(f,1))
    m.star(783,277,27)
    m.star(783,477,26)
    m.star(783,585,14)
    return m.finish(10)
def embroidery():
    m=Die(560,140,4)
    m.cloud(155,63,.92,1,True)
    m.cloud(414,62,.91,-1,True)
    for j in range(3):
        m.path([(0,74+j*4),(83,39+j*4),(131,145-j*5),(215,87+j*4),(299,29+j*4),(333,116+j*4),(395,113-j*4),(462,110-j*4),(503,100+j*4),(560,74+j*4)],1.1,pale)
    for j in range(2):
        m.path([(0,54+j*6),(100,-13+j*7),(128,58+j*6),(214,42+j*6),(369,14+j*5),(396,101-j*7),(560,54+j*6)],1.2)
    m.star(254,72,6);m.star(315,49,4);m.star(56,44,4)
    return m.finish(2.)
def front():
    m=Die(286,296,5)
    for f in (-1,1):
        m.horn(143+f*37,53,21,f)
        for j in range(3):
            m.path([(0,85-j*4),(41,91-4*j),(65,54-j*4),(114,60-j*4)],.84 if j==0 else .42,gold,(143,0),(f,1))
            m.path([(0,257-j*4),(59,283-4*j),(88,214-j*4),(120,229-j*5)],1 if j==0 else .45,gold,(143,0),(f,1))
        m.cloud(143+f*69,227,.40,-f,True)
        m.star(143+f*84,48,3.3)
    m.star(143,64,6);m.star(143,233,4)
    return m.finish(1.75)

