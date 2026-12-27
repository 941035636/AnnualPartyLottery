"""Vector embroidery die. Channels: top inscription, four chapter rules, cloud brocade."""
import numpy as np
import cv2

def die():
    S=3
    surface=np.zeros((1080*S,1920*S),np.uint8)
    def line(points,w=1.4,a=255,closed=False):
        cv2.polylines(surface,[np.rint(np.array(points)*S).astype('i')],closed,int(a),max(1,round(w*S)),cv2.LINE_AA)
    def petal(x,y,w,h,a=255):
        p=np.array([[x+w,y],[x,y+h],[x-w,y],[x,y-h]])
        cv2.fillConvexPoly(surface,(p*S).astype('i'),a,lineType=cv2.LINE_AA)
    def anchor(x,y,span,gap,step=1):
        for d in (-step,step):
            def path(pts,width=1.4,a=255):
                line([(x+d*u,y+abs(d)*v) for u,v in pts],width,a)
            path([(gap,0),(gap+9,-9),(gap+18,0),(gap+9,9),(gap,0)],1.55)
            petal(x+d*(gap+9),y,4,4)
            path([(gap+18,0),(gap+31,0),(gap+40,-9),(gap+63,-9),(gap+63,0),(gap+53,0),(gap+53,-4)],1.6)
            path([(gap+31,0),(gap+40,9),(gap+73,9),(gap+82,0),(span,0)],1.4)
            path([(gap+75,-6),(span-19,-6)],1.0,140)
            petal(x+d*span,y,6,3)
            petal(x+d*(span+14),y,2,2)
    def channel():
        c=cv2.resize(surface,(3840,2160),interpolation=cv2.INTER_AREA)
        surface.fill(0)
        return c
    anchor(960,137,596,238)
    for d in (-1,1):
        line([(960+d*182,55),(960+d*278,55)],1.3,202)
        petal(960+d*170,55,6,4)
        for k in range(3):
            petal(960+d*(570+k*17),137,3+k,5+k*3)
    top=channel()
    anchor(960,249,205,91)
    anchor(960,463,350,90)
    for x in [495,1335]:anchor(x,674,256,91)
    for x in [510,810,1110,1410]:
        for s in [-1,1]:
            line([(x,551+s*12),(x,551+s*31)],1.3,175)
        petal(x,551,4,8,241)
    for s in [-1,1]:
        line([(865,781+s*15),(865,781+s*111)],1.45,173)
        petal(865,781+s*120,4,5,180)
    line([(865,770),(871,781),(865,792),(859,781),(865,770)],1.4)
    rule=channel()
    # A scalloped cloud crest with a double-line key and a long silk tail.
    def cloud(x,y,s,mirror=1,alpha=232):
        def arc(cx,cy,r,a,b):
            u=np.linspace(a*np.pi,b*np.pi,64)
            return np.stack((cx+r*np.cos(u),cy+r*np.sin(u)),1)
        for k in [0,5,10]:
            p=np.vstack(([[158,14+k],[7,14+k]],arc(7,-7,21+k,.5,1.56),
                    arc(42,-23,32+k,1.05,2),arc(95,-6,22+k,1.13,1.99),[[130,-6],[150,-6-k*.5],[194,-6-k*.5]]))
            line(p*[s*mirror,s]+[x,y],max(.8,1.8*s),alpha*(1-.22*k/5))
        for cx,cy,r in ((42,-23,22),(7,-7,12),(95,-6,13)):
            u=np.linspace(0,3.4*np.pi,110)
            v=(r*np.exp(-u*.21))
            line(np.stack((cx+v*np.cos(u),cy-v*np.sin(u)),1)*[s*mirror,s]+[x,y],max(1,1.7*s),alpha)
        for yy,l,b in [(37,0,86),(45,55,242),(14,171,205)]:
            line([(x+mirror*s*l,y+yy*s),(x+mirror*s*b,y+yy*s)],1.4,alpha*.85)
    for side in (-1,1):
        for X,Y,K,M,A in [(114,114,.88,1,190),(38,169,.56,1,137),(222,319,.64,-1,178),
                         (430,402,.87,-1,237),(536,425,.51,-1,206),(83,468,.60,1,157),
                         (342,212,.47,-1,183),(114,623,.41,-1,135),(75,915,.79,1,198),
                         (514,955,.52,1,120)]:
            cloud(960+side*(960-X),Y,K,-side*M,A)
    return np.dstack((top,rule,channel()))
