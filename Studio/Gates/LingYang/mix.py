from pathlib import Path
import wave,numpy as np
D=Path(__file__).resolve().parent
Fs=48000
def read(path):
 with wave.open(str(path),'rb') as w:
  assert w.getparams()[:3]==(2,2,Fs)
  return np.frombuffer(w.readframes(w.getnframes()),'<i2').reshape(-1,2)/32768.
def smooth(x):
 x=x.clip(0,1)
 return x*x*(3-2*x)
master=read(Path.cwd()/'Studio/Gates/LingYang/Original/WuFu-JinQue.wav')
take=read(D/'Jade.wav')
out=master.copy()
section=out[11*Fs:16*Fs]
t=(np.arange(len(section))/Fs+11)[:,None]
weight=smooth((t-11.755)/.14)*smooth((15.58-t)/.18)
freq=np.fft.rfftfreq(len(section),1/Fs)
low=np.fft.irfft(np.fft.rfft(section,axis=0)*smooth((420-freq)/120)[:,None],axis=0)
section+=weight*(low-section)
# All pitched, panned and delayed layers come from the same isolated take.
idx=np.arange(len(take))
def sample(u,rate):
 at=(.155+u[:,0]*rate)*Fs
 return np.stack([np.interp(at,idx,c,left=0,right=0) for c in take.T],axis=1)
for gate,(f,level) in enumerate(zip([329.63,369.99,440.,493.88,554.37],[.043,.039,.047,.040,.050])):
 u=t-(11.92+.71*gate)
 rate=f/311.1
 hit=sample(u,rate)+.31*sample(u-.007,rate*.5)
 hit+=.102*sample(u-.062,rate*.997)[:,::-1]+.057*sample(u-.103,rate*1.003)
 hit*=smooth((u+.009)/.014)*smooth((1.26-u)/.68)
 pan=(gate-2)*.075
 hit*=np.sqrt([1-pan,1+pan])*level/np.std(hit[(u[:,0]>=0)&(u[:,0]<.18)])
 section+=weight*hit
assert np.max(abs(section))<1.
assert np.array_equal(out[:int(11.75*Fs)],master[:int(11.75*Fs)]) and np.array_equal(out[int(15.59*Fs):],master[int(15.59*Fs):])
with wave.open(str(D/'WuFu-JinQue.wav'),'wb') as f:
 f.setparams((2,2,Fs,0,'NONE',''))
 f.writeframes(np.rint(out*32768).astype('<i2').tobytes())
print('RMS',np.std(master[571200:744000]),np.std(out[571200:744000]),'peak',abs(out[571200:744000]).max())

