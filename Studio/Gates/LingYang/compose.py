"""Render first-prize goldwork on the five gates. Run from the Unity root."""
from pathlib import Path
import math
import sys
import cv2
import numpy as np
import moderngl as gl
from stride import CUES, Stride, motion
from pose import soft, gate

D = Path(__file__).resolve().parent
studio = Path.cwd() / 'Studio'
sys.path.insert(0,str(studio))
from loom import sculpt

def read(name):
    return (studio/name).read_text(encoding='utf-8')

# A 400 x 320 stage-pixel window, supersampled before the full 1080p resolve.
ctx=gl.create_standalone_context(require=330)
base=read('base.glsl')
material=ctx.program(vertex_shader=base+"""
in vec3 pos, norm, uvr;
in vec2 tag;
out vec3 normal,st;
flat out int kind,leg;
uniform vec2 shift;
void main(){
    normal=norm;
    st=uvr;
    kind=int(tag.x+.1);
    leg=int(tag.y+.1);
    gl_Position=vec4((pos.xy+shift)/vec2(200.,160.),-pos.z/108.,1.);
}""",fragment_shader=base+read('stage.glsl')+read('Gates/LingYang/gold.frag'))
verts,ids=sculpt()
ram=Stride(verts)
buf=ctx.buffer(reserve=verts.nbytes,dynamic=True)
geo=ctx.vertex_array(material,[(buf,'3f 3f 3f 2f','pos','norm','uvr','tag')],
                       index_buffer=ctx.buffer(ids.tobytes()))
fb=ctx.simple_framebuffer((1200,960),components=4)
fb.use()
ctx.enable(gl.DEPTH_TEST)

def exposure(t,centre):
    vertices,origin=ram.sample(t)
    material['shift']=tuple(origin-centre)
    material['t']=t
    material['touch']=math.exp(-(np.min(np.abs(CUES-t))/.105)**2)
    fb.clear()
    buf.write(vertices.tobytes())
    geo.render(gl.TRIANGLE_STRIP)
    pixels=np.frombuffer(fb.read(components=4),np.uint8).reshape(960,1200,4)
    return cv2.resize(pixels,(600,480),interpolation=cv2.INTER_AREA).astype('f')

def stamp(img,t,quality):
    # A short moving shutter, never a blend between poses at different gates.
    origin=motion(t)[0]
    x,y=np.round(origin*1.5).astype(int)
    left,top=x-300,y-300
    if left+600<=0 or left>=img.shape[1] or top+480<=0 or top>=img.shape[0]:return
    centre=np.array([x,y])/1.5
    if quality:
        tile=.22*exposure(t-.0027,centre)+.56*exposure(t,centre)+.22*exposure(t+.0027,centre)
    else:
        tile=exposure(t,centre)
    # Fine reflected light and a soft, mobile penumbra behind the sculpture.
    alpha=tile[:,:,3]/255
    shadow=cv2.GaussianBlur(alpha,(0,0),9)
    shade=np.roll(shadow,(10,-3),axis=(0,1))
    # Separate gold-on-gold silhouettes while the horns pass the carved lintels.
    edge=cv2.GaussianBlur(cv2.dilate(alpha,np.ones((7,7),np.uint8)),(0,0),4)
    halo=cv2.GaussianBlur(alpha,(0,0),18)
    opacity=soft((t-7.41)/.19)*(1-soft((t-11.49)/.20))
    bounds=np.s_[max(0,-top):min(480,1104-top),max(0,-left):min(600,2880-left)]
    target=img[max(0,top):min(1104,top+480),max(0,left):min(2880,left+600)]
    if not target.size:return
    color=target*(1-.58*shade[bounds][:,:,None]*opacity)*(1-.52*edge[bounds][:,:,None]*opacity)
    color+=halo[bounds][:,:,None]*np.array([68,36,8],dtype='f')*opacity
    target[:]=np.clip(color*(1-alpha[bounds][:,:,None]*opacity)+tile[bounds][:,:,:3]*opacity,0,255)

def glimmer(img,t):
    for g,cue in enumerate(CUES):
        age=t-cue
        if not -.053<=age<=.395:continue
        x,y=gate(g,t)
        cx,cy=int(x*1.5),int(y*1.5)-60
        region=img[cy-50:cy+50,cx-150:cx+150]
        yy,xx=np.mgrid[-50:50,-150:150]
        radius=np.hypot(xx,yy*4.7)
        glow=np.exp(-(xx/42)**2-(yy/9)**2-(age/.096)**2)
        glow+=.39*np.exp(-((radius-19-290*age)/6)**2)*max(0,1-age/.39)
        region[:]=np.clip(region+glow[:,:,None]*[249,184,80],0,255)

def render(i,quality=True):
    pic=np.fromfile(D/f'plate{i}.rgb','uint8').reshape(1104,2880,3)
    t=i/60
    if 7.41<t<11.69:
        glimmer(pic,t)
        stamp(pic,t,quality)
    return pic

if __name__=='__main__':
    if sys.argv[1:]==['full']:
        with open(D/'patch.rgb','wb') as out:
            for i in range(420,720):
                render(i).tofile(out)
                if i%30==0:print(i,flush=True)
    else:
        for i in map(int,sys.argv[1:]):
            img=render(i,False)
            cv2.imwrite(str(D/f'test{i}.png'),cv2.cvtColor(img,cv2.COLOR_RGB2BGR))

