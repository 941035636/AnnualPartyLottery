"""Continuous route and a sculpted triangular height field, in stage coordinates."""
import numpy as np
from math import sin,cos,pi
# z,x. The first cosine is also evaluated in NameSphere.Shuttle.Sample.
points=np.float32([[-49,-10],[-39,7],[-27,-5.8],[-12,6.1],[11,-11],[28,10],[44,-7.3],[60,14],[77,-2],[100,24],[121,9],[158,51],[210,68]])
def bed(z):
    i=np.minimum(np.maximum(np.searchsorted(points[:,0],z)-1,0),len(points)-2)
    a=points[i];b=points[i+1]
    angle=(z-a[...,0])*np.float32(pi)/(b[...,0]-a[...,0])
    x=a[...,1]+(b[...,1]-a[...,1])*.5*(1.-np.cos(angle))
    slope=np.sin(angle)*np.float32(.5*pi)*(b[...,1]-a[...,1])/(b[...,0]-a[...,0])
    return x,slope
def halfwidth(z,slope):
    return (2.48+.39*np.cos(z*.236+.4)+.38*np.cos(z*.088-.41)+.29*np.sin(z*.54))*np.sqrt(1.+.57*slope*slope)
def sat(a):return np.clip(a,0.,1.)
def ease(a,b,x):
    u=sat((x-a)/(b-a))
    return u*u*(3.-2.*u)
# time, position xyz, pitch down, azimuth, roll, focal length
key=np.float64([
 [0,-6,3.4,-54,.29,0,0,1150],
 [3.08,-6,3.4,-54,.29,0,0,1150],
 [3.78,-6.75,2.56,-50.24,.205,.585,-.033,1050],
 [4.48,.16,1.75,-43.82,.121,.43,.014,1030],
 [5.04,5.62,1.92,-37.8,.147,-.26,.041,1090],
 [5.87,-3.11,2.67,-28.65,.172,-.22,-.043,1080],
 [6.48,.12,4.62,-19.82,.24,.254,-.045,1095],
 [7.21,3.78,8.05,-9.43,.302,-.187,.021,1090],
 [8.58,-1.34,15.76,-2.41,.335,-.054,.0,1110],
 [10.96,-2.27,16.44,-1.76,.353,-.034,.0,1115],
 [12,-2.27,16.44,-1.76,.353,-.034,.0,1115]])
def camera(t):
    t=min(max(3.08,t),11.999)
    i=min(len(key)-2,np.searchsorted(key[:,0],t,side='right')-1)
    dt=key[i+1,0]-key[i,0]
    u=(t-key[i,0])/dt
    def slope(j):
        if j<=1 or j>=len(key)-2:return 0.
        return (key[j+1]-key[j-1])/(key[j+1,0]-key[j-1,0])
    return (key[i]*(1-u)**2*(1+2*u)+key[i+1]*(3-2*u)*u*u+
            dt*u*(1-u)*((1-u)*slope(i)-u*slope(i+1)))[1:]
def terrain():
    # Make a ridged multifractal with displaced strata. Quiet, low shelves around the channel.
    nx,nz=794,1140
    u=np.linspace(-1,1,nx,dtype='f')
    x=(u*37.+u**5*79.)[None,:]
    v=np.linspace(0,1,nz,dtype='f')
    z=(-53.+119.*v+126.*v**5)[:,None]
    rng=np.random.default_rng(20270206)
    lattice=rng.random((1024,1024),dtype='f')
    def field(x,z):
        a=x+124.7; b=z+238.5
        i=np.floor(a).astype('i');j=np.floor(b).astype('i')
        f=(a-i).astype('f');g=(b-j).astype('f')
        f=f*f*(3.-2.*f);g=g*g*(3.-2.*g)
        i&=1023;j&=1023
        m=(i+1)&1023;n=(j+1)&1023
        return ((1.-f)*lattice[i,j]+f*lattice[m,j])*(1.-g)+g*((1.-f)*lattice[i,n]+f*lattice[m,n])
    river,slope=bed(z); w=halfwidth(z,slope)
    shore=(np.abs(x-river)-w)/np.sqrt(1.+.65*slope*slope)
    ax=x+7.4*field(.09*x,.14*z)+1.53*field(.26*x,.29*z)
    az=z+6.1*field(.035*x+87.,.117*z)+.98*field(x*.17,z*.33)
    hills=field(.046*ax,.052*az)
    grain=.0
    for k in range(6):
        scale=np.float32(.088*2.16**k)
        n=field((ax*.95+az*.55)*scale+k,(az*.94-ax*.55)*scale)
        grain+=(1.-np.abs(2*n-1.))**2*np.float32(.54*.48**k)
    cliff=(.17+.77*hills+grain*.82)**1.83
    base=.27+ease(0.,21.,shore)*7.1+ease(15.,61.,shore)*7.2
    near=ease(.05,4.3,shore)
    y=-.85+base*cliff*(.62+.38*ease(-27.,10.,z))*near+near*(1.04*grain+.064*shore)
    # keep two winding passes free of occluders in the low-altitude dolly
    y-=.58*(1.-ease(-31.,-14.,z))*(1.-ease(3.,8.,shore))
    y+=ease(73.,181.,z)*(.38+cliff)*8.
    y+=ease(.35,8.,shore)*ease(0.,8.,z)*(1.-ease(36.,64.,z))*(grain*3.+.8)
    # Shelter the sight lines through the bends while retaining the river's gorge.
    coast=ease(4.,21.,np.abs(x-2.))*ease(-3.,14.,z)
    valley=ease(-12.,16.,z)
    y*=.413-.317*valley+coast*.263
    y+=ease(1.24,7.,shore)*(.72*field(.39*ax,.26*az)+.22*grain-.26)
    y+=ease(-12.,28.,z)*ease(9.,32.,np.abs(x))*(.6+grain)*1.92
    y+=ease(-29.,8.,z)*(1.-ease(8.,16.,z))*ease(1.,7.,shore)*(.33+grain)*1.14
    y+=ease(85.,150.,z)*(1.-ease(150.,195.,z))*7.*(.16+grain)
    y*=1.-.54*ease(83.,143.,z)
    # Narrow coves and gold leaf terraces eroded into the banks.
    y+=.46*ease(1.,5.,shore)*field(ax*.38-az*.19,az*.48)
    dZ,dX=np.gradient(y,z[:,0],x[0])
    attrs=np.stack(np.broadcast_arrays(x,y,z,-dX,np.ones_like(y),-dZ,grain,hills,shore),axis=-1)
    ix=np.arange(nx*nz,dtype='i').reshape(nz,nx)[:-1,:-1,None]+np.int32([0,nx,nx+1,0,nx+1,1])
    return attrs.astype('f').reshape(-1,9),ix
def current():
    z=np.linspace(-51.,182.,2351,dtype='f')[:,None]
    u=np.linspace(-1.,1.,69,dtype='f')[None,:]
    x,d=bed(z)
    w=halfwidth(z,d)
    along=np.cumsum(np.sqrt(1.+d*d)*np.diff(z[:,0],prepend=z[0,0])[:,None],axis=0)
    attrs=np.stack(np.broadcast_arrays(x+w*u,z,u,along,w),axis=-1).astype('f')
    nx=u.shape[1];nz=z.shape[0]
    ix=np.arange(nx*nz,dtype='i').reshape(nz,nx)[:-1,:-1,None]+np.int32([0,nx,nx+1,0,nx+1,1])
    return attrs.reshape(-1,5),ix
def lamps():
    z=np.float32([75.,59.,45.,37.,33.6,27.,20.5,16.])
    x,d=bed(z)
    return np.stack((x,z),axis=1)
