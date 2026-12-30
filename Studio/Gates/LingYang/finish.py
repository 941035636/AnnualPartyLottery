from pathlib import Path
import subprocess,sys,numpy as np
D=Path(__file__).resolve().parent
src=Path.cwd()/'Studio/Gates/LingYang/Original/FiveGates.mp4'
def ff(*args):
 subprocess.run([sys.argv[1],'-v','error','-y',*map(str,args)],check=True)
raw=D/'original.yuv'
if '--decoded' not in sys.argv:
 ff('-i',src,'-vf','fps=60','-pix_fmt','yuv420p','-f','rawvideo',raw)
assert raw.stat().st_size==1020*3110400
assert (D/'patch.rgb').stat().st_size==300*2880*1104*3
ff('-f','rawvideo','-pixel_format','rgb24','-s','2880x1104','-framerate',60,'-i',D/'patch.rgb','-vf','scale=1920:736:flags=lanczos:out_color_matrix=bt709','-pix_fmt','yuv420p','-f','rawvideo',D/'patch.yuv')
def planes(path,h,n,mode):
 s=h*1920
 a=np.memmap(path,np.uint8,mode=mode,shape=(n,s*3//2))
 return [a[:,:s].reshape(n,h,1920),a[:,s:s+s//4].reshape(n,h//2,960),a[:,s+s//4:].reshape(n,h//2,960)]
def smooth(a):
 a=np.clip(a,0,1)
 return a*a*(3-2*a)
for main,patch,down in zip(planes(raw,1080,1020,'r+'),planes(D/'patch.yuv',736,300,'r'),[1,2,2]):
 y=np.arange(patch.shape[1],dtype=np.float32)[:,None]*down
 mask=smooth(y/18)*smooth((735-y)/92)
 for i in range(300):
  b=main[420+i,40//down:776//down]
  a=mask*smooth(min(i/16,(299-i)/10))
  b[:]=np.rint(b+(patch[i].astype(np.float32)-b)*a)
 main.flush()
print("Composite ready",flush=True)
ff('-f','rawvideo','-pixel_format','yuv420p','-s','1920x1080','-framerate',60,'-i',raw,'-an','-c:v','libx264',
   '-crf',15,'-preset','fast','-profile:v','baseline','-level:v','4.2','-maxrate','24M','-bufsize','32M',
   '-g',60,'-bf',0,'-pix_fmt','yuv420p','-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-movflags','+faststart',D/'FiveGates.mp4')

