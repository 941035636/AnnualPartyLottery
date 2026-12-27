"""Bake a single silk lantern for both the film and the live Unity title."""
from pathlib import Path
import numpy as np
import moderngl as gl
import cv2

here = Path(__file__).resolve().parent
asset = here.parents[1] / 'Assets/Resources/RiverLantern.png'

def lightbox():
    ctx=gl.create_standalone_context(require=330)
    fb=ctx.simple_framebuffer((1536,1920),components=4)
    quad=ctx.buffer(np.array([[-1,-1],[1,-1],[-1,1],[1,1]],'f').tobytes())
    p=ctx.program(vertex_shader="""#version 330
        in vec2 v;out vec2 uv;void main(){uv=.5+.5*v;gl_Position=vec4(v,0.,1.);}""",
        fragment_shader=(here/'base.glsl').read_text(encoding='utf8')+'\n'+(here/'lantern.frag').read_text(encoding='utf8'))
    fb.use()
    ctx.vertex_array(p,[(quad,'2f','v')]).render(gl.TRIANGLE_STRIP)
    rgba=np.frombuffer(fb.read(components=4,alignment=1),np.uint8).reshape(1920,1536,4).astype('f')
    rgba[:,:,:3]*=rgba[:,:,3:]*.00392156863
    small=cv2.resize(rgba,(768,960),interpolation=cv2.INTER_AREA)
    small[:,:,:3]*=255/np.maximum(small[:,:,3:],.001)
    cv2.imwrite(str(asset),cv2.cvtColor(np.clip(small+.5,0,255).astype('uint8'),cv2.COLOR_RGBA2BGRA))

if __name__=='__main__':
    lightbox()
