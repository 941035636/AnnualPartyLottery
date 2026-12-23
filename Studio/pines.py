"""Wind-bent pine brush marks, rooted on individual landscape ledges."""
import numpy as np

def strokes():
    prng=np.random.default_rng(102)
    vertices=[]
    def brush(a,b,weight,w2,pigment):
        u=b-a; n=np.array([-u[1],u[0]])/np.linalg.norm(u)
        v0=a-n*weight;v1=a+n*weight;v2=b-n*w2;v3=b+n*w2
        for v in (v0,v1,v2,v1,v2,v3):
            vertices.append([source,level,*(v*scale*np.array([wind,1])),pigment])
    def leaf(x,y,r):
        # Chisel-shaped foliage clusters grow towards the light.
        a=np.array([x-r*.85,y+.12*r])
        b=np.array([x+r*.79,y-.11*r])
        brush(a,b,.125*r,.165*r,.15)
        for j in range(11):
            h=prng.uniform(-.3,.25)
            p=a+(b-a)*prng.uniform(.05,.95)
            c=p+np.array([prng.uniform(-.24,.21)*r,h*r])
            brush(c,c+np.array([r*.32,-.03*r]),r*.076,.036*r,prng.uniform(.04,.71))
    def tree():
        points=np.array([(0,4),(-1,-7),(2,-12),(1,-18),(6,-23),(7,-27)],dtype='f')
        points[:,0]+=prng.uniform(-1.,1.15,6)
        for i in range(5):
            brush(points[i],points[i+1],.84-.118*i,.78-.13*i,.25)
            if not i:continue
            v=points[i+1]
            for k in range(1+(i==3)):
                side=(-1)**(i+k)
                p=v+np.array([side*(4+prng.uniform(.0,5.5)),prng.uniform(-3.,1.)])
                brush(v,p,.47,.21,.24)
                leaf(p[0],p[1]-1.1,prng.uniform(3.6,6.))
        leaf(6,-28,6.)
    for source,level,scale,wind in [(57,3,.57,1),(46,3,.89,1),(32,3,.63,1),(117,4,.42,1),(144,4,.61,1),(285,4,.43,1),(704,3,.52,-1),(692,3,.36,-1),(763,5,1.02,-1),(745,5,.61,-1),(779,5,.68,-1),(793,5,.47,-1),(412,3,.29,1),(430,3,.34,1),(612,4,.52,-1),(622,4,.63,-1)]:
        tree()
    return np.asarray(vertices,'f')
