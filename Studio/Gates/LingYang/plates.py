from glstage import *
start=time.time()
for i,img in enumerate(gateframes(2880,1620,(i/2 for i in range(420,720))),420):
 # The patch is composited only over the pulse section of the master.
 img[60:1164].tofile(D/('plate%03d.rgb'%i))
 if i%15==0:print(i,time.time()-start,flush=True)

