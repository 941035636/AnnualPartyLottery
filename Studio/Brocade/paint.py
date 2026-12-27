"""Author the idle court using our finale's silk, stone and gilt tooling.
Run from Studio/Brocade with numpy, moderngl and opencv-python.
All paths and curves below are in 1920 x 1080 stage points, Y down.
"""
from pathlib import Path
import sys
import numpy as np
import cv2
import moderngl as gl

here = Path(__file__).resolve().parent
sys.path.insert(0, str(here.parent))
from ranges import profiles_texture
from loom import spline, sculpt

out = here.parents[1] / 'Assets' / 'Resources' / 'Brocade'
out.mkdir(exist_ok=True)
S = 3
def canvas(w, h):
    return np.zeros((h*S, w*S), np.uint8)

def stroke(a, pts, width=1.3, strength=255, smooth=False):
    line = spline(pts, len(pts)*10) if smooth else np.array(pts)
    cv2.polylines(a, [np.rint(line*S).astype('i')], False, int(strength), max(1,round(width*S)), cv2.LINE_AA)

def leaf(a, x, y, w, h, bright=255):
    cv2.fillConvexPoly(a, np.rint((np.array([[w,0],[0,h],[-w,0],[0,-h]])+[x,y])*S).astype('i'), bright, lineType=cv2.LINE_AA)

def spiral(x,y,r,phase=0,turns=1.36):
    t=np.linspace(0,turns*np.pi*2,110)
    radius=r*np.exp(-t*.231)
    return np.array([x+radius*np.cos(t+phase),y+radius*np.sin(t+phase)]).T

def cloud(a, x, y, size, direction, opacity):
    # Round-headed cloud with long, tapered tails, engraved in nested paths.
    def line(p, w=1.4, k=1., smooth=True):
        stroke(a,np.array(p)*[size*direction,size]+[x,y],w*size,k*opacity,smooth)
    for i in range(3):
        d=i*5
        line([[214,-5-d*.72],[148,-5-d*.72],[128,-10-d*.7],[112+d,-32-d],
              [90,-34-d],[75,-51-d],[48,-56-d],[25-d*.86,-41-d],[19-d,-23-d],
              [-2-d,-19-d],[-13-d,-3],[-7-d,13+d],[16,20+d],[95,20+d],
              [144,20+d],[188+i*25,20+d]],1.38,1.-i*.26)
    line([[7,9],[35,9],[62,9],[96,8],[119,8],[140,10],[178,10]],1,.9)
    line(spiral(52,-26,23,1.4),1.65,1,False)
    line(spiral(92,-12,15,1.34),1.36,.94,False)
    line(spiral(11,-1,10,1.58),1.36,.96,False)
    for u,v,l in [(146,-25,115),(115,0,181),(20,40,98),(54,47,175),(117,40,64)]:
        line([[u,v],[u+l,v]],1.24,.64,False)
    leaf(a, x+size*direction*275,y,size*4,size*2,opacity)

def sky_relief():
    a=canvas(1920,315)
    for side in [1,-1]:
        def mirror(x):return x if side==1 else 1920-x
        cloud(a,mirror(47),190,.95,side,192)
        cloud(a,mirror(-18),239,.55,side,115)
        cloud(a,mirror(267),64,.58,side,196)
        cloud(a,mirror(387),164,.44,-side,126)
        # An echo of the curling horn. Each line starts at the left or right selvedge.
        for j in range(5):
            k=5*j
            p=[[-5,37+k],[49,37+k],[89,34+k],[133,19+k*.62],
               [165,13+k],[192,18+k],[213-k*.75,32+k*.62],[211-k,52+k*.2]]
            stroke(a,[[mirror(u),v] for u,v in p],1.35 if j==0 else 1,182-26*j,True)
        stroke(a,spiral(191,43,22,.38)*[side,1]+[mirror(0),0],1.55,189)
    return cv2.resize(a,(3840,630),interpolation=cv2.INTER_AREA)

def gild(stem,a,power=1):
    # Vary the height of each inlaid border very slightly.
    h,w=np.array(a.shape)//S
    y,x=np.mgrid[:h*2,:w*2]*.5
    v=np.cos(.046*x+.033*y)**2*.22+.51+.20*np.sin(y*.105)+.07*np.sin(x*.021-y*.015)
    metal=np.stack([199+57*v,108+116*v,39+102*v],2)*power
    alpha=cv2.resize(a,(2*w,2*h),interpolation=cv2.INTER_AREA)
    write(stem,np.dstack([metal,alpha]))

def headings():
    a=canvas(1920,244)
    for d in [-1,1]:
        def line(p,w=1.4,power=255,smooth=False):
            stroke(a,[[960+d*x,y] for x,y in p],w,power,smooth)
        def dot(x,y,u,v,k=255):leaf(a,960+d*x,y,u,v,k)
        def scroll(gap,y,span,s):
            def rule(points,w=1.4,k=255):
                line([(gap+s*x,y+s*h) for x,h in points],w,k)
            rule([(0,0),(10,-10),(20,0),(10,10),(0,0)],1.55)
            dot(gap+10*s,y,4*s,4*s)
            rule([(20,0),(34,0),(46,12),(74,12),(74,1),(64,1),(64,5)])
            rule([(34,0),(46,-11),(81,-11),(92,0)])
            line([(gap+84*s,y),(span,y)],1.55)
            line([(gap+94*s,y+6*s),(span-27*s,y+6*s)],1,156)
            for j in range(3):dot(span+j*12*s,y,(5-j)*s,(9-3*j)*s)
        line([(88,39),(223,39)],1.35,232)
        dot(77,39,6.8,4.8)
        dot(231,39,3,3)
        scroll(392,117,602,1.)
        scroll(174,208,320,.76)
    gild('Finials',a)
    # Two very small ornamental strokes above the actual, live glyph.
    b=canvas(106,39)
    for side in [-1,1]:
        for k in range(3):
            p=[[15,34],[18+k*3,23],[28+k*2,11+k*3],[39,8+k*3],[48-k*2,12+k*2],
               [50-2*k,21],[46-k,28-k],[39,30-k*2],[34+k,26-k],[34+k,21],
               [38,19],[41,21],[40,23]]
            stroke(b,[[53+side*x,y] for x,y in p],2.4-k*.45,255-46*k,True)
        for x,y in [(19,23),(23,17),(29,12),(35,10),(42,11)]:
            stroke(b,[[53+side*(x-1),y-3],[53+side*(x+3),y+6]],1.3,241)
    gild('Curls',b)

def seal():
    # A hand-drawn four-lobed lacquer tablet, transparent outside its gilt edge.
    w,h=512,136
    a=canvas(w,h)
    q=[[0,54],[155,54],[174,54],[181,51],[185,45],[193,43],[204,43],[211,40],
       [215,32],[223,29],[233,26],[236,19],[237,12],[244,6],[251,0]]
    arc=spline(q,310)
    right=np.vstack([arc,arc[-2::-1]*[1,-1]])
    rim=np.vstack([right,right[::-1]*[-1,1]])
    def shape(target,dx,dy,col,weight=0):
        pts=np.rint((rim*[1-dx/251.,1-dy/54.]+[256,68])*S).astype('i')
        if weight:cv2.polylines(target,[pts],True,col,max(1,round(weight*S)),cv2.LINE_AA)
        else:cv2.fillPoly(target,[pts],col,cv2.LINE_AA)
    shape(a,0,0,255)
    Y,X=np.mgrid[:S*h,:S*w]/S
    l=Y/136
    hot=np.exp(-((X-256)/176)**2-((Y-62)/49)**2)
    v=.4-.18*l+.43*hot+.11*np.sin(Y*.037)**2+.04*np.sin(X*.05+Y*.18)
    v+=.08*np.random.default_rng(1).random(a.shape)
    c=np.stack([78+118*v,2+27*v,9+10*v],2)
    # Fine fabric diamond diaper, with warm lit top edge and narrow burgundy recess.
    c+=((np.cos(.45*X+.47*Y)+np.cos(.45*X-.47*Y))**10)[...,None]*[.011,.007,.001]
    mask=canvas(w,h)
    for dx,dy,g,b in [(1.6,1.7,172,3.2),(4,4.5,251,1.4),(11,9,198,1.15)]:
        shape(mask,dx,dy,g,b)
    for d in [-1,1]:
        def path(p,w=1.6,k=235,smooth=False):
            stroke(mask,np.array(p)*[d,1]+[256,68],w,k,smooth)
        for s in (-1,1):
            arm=[[114,0],[139,0],[155,16],[174,16],[174,9],[167,9]]
            path(np.array(arm)*[1,s])
            p=[[194,0],[182,10],[180,23],[167,28],[130,28],[120,26]]
            path(np.array(p)*[1,s],1.35,186,True)
        path([[137,0],[172,0],[191,0],[204,-12],[215,0],[204,12],[191,0]])
        leaf(mask,256+204*d,68,5,5,255)
        leaf(mask,256+222*d,68,6,2,231)
        leaf(mask,256+111*d,68,6,4,255)
    m=.5+.5*np.sin(Y*.129+.85*np.sin(X*.03))
    metal=np.stack([237+18*m,155+77*m,61+110*m],2)
    cover=mask[:,:,None]/255.
    c=c*(1-cover)+metal*cover
    write('Tablet',cv2.resize(np.dstack([c,a]),(w*2,h*2),interpolation=cv2.INTER_AREA))

def write(stem,img):
    pixels=np.clip(img,0,255).astype('uint8')
    cv2.imwrite(str(out/(stem+'.png')),cv2.cvtColor(pixels,cv2.COLOR_RGB2BGR if pixels.shape[2]==3 else cv2.COLOR_RGBA2BGRA))

def stock():
    def src(p):return (here/p).read_text(encoding='utf8')+'\n'
    glsl=src('../base.glsl')+src('../stage.glsl')
    ctx=gl.create_standalone_context(require=330)
    def tex(data,dtype):
        tex=ctx.texture((data.shape[1],data.shape[0]),1 if data.ndim==2 else data.shape[2],data.tobytes(),dtype=dtype)
        tex.repeat_x=tex.repeat_y=False
        return tex
    relief=tex(profiles_texture(),'f4')
    pattern=tex(sky_relief(),'f1')
    program=ctx.program(vertex_shader=glsl+'''in vec2 vertex;out vec2 uv;void main(){
        uv=vertex*.5+.5;gl_Position=vec4(vertex,0.,1.);}''',
        fragment_shader=glsl+src('../land.frag').split('void main()')[0]+src('valley.frag'))
    quad=ctx.buffer(np.array([[-1,-1],[1,-1],[-1,1],[1,1]],'f').tobytes())
    vao=ctx.vertex_array(program,[(quad,'2f','vertex')])
    size=(3840,2160)
    fb=ctx.simple_framebuffer(size,components=3)
    fb.use()
    program['mode']=1
    relief.use(1);pattern.use(2)
    program['relief']=1;program['pattern']=2
    def image():
        return np.frombuffer(fb.read(components=3,alignment=1),np.uint8).reshape(2160,3840,3)
    vao.render(gl.TRIANGLE_STRIP)
    write('Valley',image())
    program['guide']=True
    vao.render(gl.TRIANGLE_STRIP)
    detail=cv2.resize(image()[-864:],(1920,432),interpolation=cv2.INTER_AREA)
    # Emboss a tiny silhouette of the existing sunrise motif in the mountain weave.
    gold=glsl.replace('return vec3(685.,349.+1.25*cos(clockS),.298);','return vec3(108.,414.,.108);')
    ram=ctx.program(vertex_shader=gold+src('../stag.vert'),fragment_shader=gold+src('../stag.frag'))
    v,i=sculpt()
    mesh=ctx.vertex_array(ram,[(ctx.buffer(v.tobytes()),'3f 3f 3f 2f','pos','axis','uvr','style')],index_buffer=ctx.buffer(i.tobytes()))
    ram['mode']=1;ram['actor']=0
    fb.clear();ctx.enable(gl.DEPTH_TEST)
    mesh.render(gl.TRIANGLE_STRIP)
    sh=cv2.resize(image()[-864:,:,0],(1920,432),interpolation=cv2.INTER_AREA)
    detail[:,:,2]=np.maximum(cv2.dilate(sh,np.ones((3,3),np.uint8))-sh,sh//3)
    write('Skein',detail)
if __name__=='__main__':
    headings()
    seal()
    stock()
