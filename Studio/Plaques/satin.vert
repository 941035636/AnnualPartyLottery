in vec2 coords;
uniform int strip;
out vec2 fabric;
out vec3 position;
out float filled;
vec3 weave(vec2 uv){
 float x=uv.x*960.,v=uv.y;
 float stage=movement();
 if(strip==0){
    // A laid gold thread widens into the warp. Same cut as NameSphere.Shuttle.
    float grow=smoothstep(1.45,3.34,t);
    float zoom=smoothstep(3.1,5.52,t);
    float lift=smoothstep(5.36,6.96,t);
    float p=x/(1.+zoom*1.87);
    float phase=p/307.-.96*t;
    float line=60.+144.*sin(phase)-.14*p;
    float tilt=.89+.15*cos(phase*1.6+.2*t);
    float width=(4.+126.*grow)*tilt+812.*zoom;
    float y=line+v*width+zoom*(.19*p-161.)-2010.*lift;
    float z=592.+127.*cos(phase*1.34)+v*(76.+41.*sin(phase*1.41))+19.*v*v;
    z=mix(z,144.+v*10.+14.*cos(phase*3.)+9.*sin(6.8*v+phase),zoom);
    return vec3(x,y,z);
 }else if(strip==1){
    // A second length weaves between the standing pieces of lacquer.
    float retreat=smoothstep(7.22,10.76,t);
    float p=x*.0069-1.62*t+.51;
    float a=4.61+t*.82;
    float y=33.+(141.+25.*sin(t*1.71))*sin(p)+59.*cos(.52*p-a)+.08*x;
    y-=222.*exp(-sq((x-539.)/344.))*exp(-sq((t-6.69)/.85));
    float w=58.+34.*cos(p*1.67+t*.67);
    float z=focus()*(.66+.079*sin(p+.97)+.052*v*sin(p*1.6));
    y+=v*w-.10*x+smoothstep(6.5,7.5,t)*51.;
    y+=retreat*(943.+104.*sin(.004*x+1.32*t));
    return vec3(x+23.*v*sin(p),y,z);
 }else{
    float f=strip==2?-1.:1.;
    float h=uv.x*1.4;
    float fold=sin(.84*h+.4*f+clockS);
    float x0=1028.-141.*h-78.*cos(4.*h+breath()*.62+f);
    float width=(91.+71.*sin(.74+3.8*h+f))*v;
    float y=h*580.+97.*v*sin(3.1*h+f);
    float k=sin(4.*h+f*.4+.74*breath());
    float z=2270.+449.*k+113.*v*sin(2.*h);
    return vec3(f*(x0+width+19.*fold+43.*k+429.*(1.-settle())),y,z);
 }
}
void main(){
    float u=coords.x;float v=coords.y;
    vec3 p=weave(coords);
    vec2 px=p.xy;
    if(strip==0)fabric=vec2((u*960.-271.)/(1.+smoothstep(3.1,5.52,t)*5.16)-t*147.-113.,v);
    else if(strip==1)fabric=vec2(u*960.*1.14-t*380.,v);
    else fabric=vec2(u*1290.+157.*breath(),v);
    position=vec3(px*p.z/1450.,p.z);
    filled=strip==0?smoothstep(.43,2.38,t-.21*u):1.;
    gl_Position=project(position);
}
