uniform int hold;
uniform vec3 eye;uniform vec4 lens; // pitch, yaw, roll, focal length
uniform vec2 buoy[8];
const vec3 bronze=vec3(.86,.39,.11), champagne=vec3(1.,.817,.468), ivory=vec3(1.,.935,.744);
float lift(){return smoothstep(5.7,8.66,t);}
float bloom(){return smoothstep(8.3,10.61,t);}
float pose(){return smoothstep(10.963,11.91,t);}
float riverTime(){return hold>0?12.+clockS*10./TAU-1.9:t;}
float wave(float x){return .5+.5*sin(x);}
vec3 worldToEye(vec3 point){
 vec3 r=point-eye;
 r.xz=turn(lens.y)*r.xz;
 r.yz=turn(-lens.x)*r.yz;
 r.xy=turn(lens.z)*r.xy;
 return r;
}
vec4 project(vec3 p){
 vec3 r=worldToEye(p);
 return vec4(r.xy*vec2(1.,-1.)*(2.*lens.w)/RES,1.00049*r.z-.125,r.z);
}
vec2 screen(vec3 p){
 vec3 r=worldToEye(p);
 return RES*.5+lens.w*vec2(r.x,-r.y)/max(.05,r.z);
}
float ridge(float n){return 1.-abs(2.*n-1.);}
float chime(int i){return 8.36+float(i)*.26+step(4.,float(i))*.1;}
float lit(int i){return smoothstep(-.13,.128,t-chime(i));}
float braid(float u,float s){
 return .094*sin(.37*s+2.9*u+.82*t)+.109*cos(.227*s+u*2.6-.39*t)+.039*sin(.52*s+u*5.2+.61*t);
}
float phase(int i){return smoothstep(10.85+.028*float(i),11.655+.027*float(i),t);}
vec2 destination(int i){
 return vec2(414.+float(i%4)*364.,443.+309.*float(i/4));
}
// Rise from the actual reflected crossing. The upper and lower flights
// occupy separate lanes before drifting onto the live inscription anchors.
vec2 star(int i,float u){
 const int slots[8]=int[8](1,3,0,2,6,7,5,4);
 const vec2 air[8]=vec2[8](vec2(816,184),vec2(1470,231),vec2(490,305),vec2(1104,331),
                           vec2(1260,594),vec2(1580,635),vec2(836,627),vec2(433,736));
 vec2 p=screen(vec3(buoy[i].x,0.,buoy[i].y));
 float j=float(i),age=t-chime(i);
 float rise=smoothstep(-.21,1.06+.07*sin(j*4.1),age);
 float wind=1.9*j+2.55*age;
 vec2 way=air[i]+vec2(12.*sin(wind),9.*cos(wind*1.24));
 p=mix(p,way,rise)+vec2(32.*sin(2.3*j+.7),-28.)*sin(rise*PI);
 vec2 q=destination(slots[i])-vec2(0.,52.);
 return mix(p,q,u)+vec2((p.x-960.)*.082+sin(j*2.4)*31.,-45.-15.*float(i%3))*sin(u*PI);
}
vec3 velvet(vec2 p){
 vec2 q=p/RES;
 float n=fbn(vec2(6.3*q.x,4.*q.y)+.038*t);
 float f=wave(13.*q.y+4.*q.x+n*2.+t*.62);
 return mix(vec3(.075,.013,.033),vec3(.368,.017,.017),gaus((q.y-.66)*2.78)*(.36+.54*n+.23*f))
  +vec3(.096,.109,.13)*smoothstep(.43,2.42,t)*(1.-smoothstep(.25,.82,q.y));
}
vec3 form(vec3 c,vec2 p){
 if(t>=3.48)return c;
 float n=noise(p*vec2(.005,.016));
 float emerge=smoothstep(.75,2.6,t-.65*p.y/1080.+.32*(n-.5));
 return mix(velvet(p),c,emerge);
}
float mist(vec2 p){return .48*noise(p)+.27*noise(p*2.13)+.15*noise(p*4.75)+.07*noise(p*11.)+.03*noise(p*23.);}
vec3 vapour(vec3 w,vec3 base,float dist){
 float fog=1.-exp(-max(0.,dist-3.)*.012);
 float cloud=mist(w.xz*vec2(.177,.263)+vec2(t*.115,.0)+.35*w.y);
 float bank=gaus((w.y-1.02+.32*sin(w.z*.54)+3.*(cloud-.5))/1.146);
 vec3 h=mix(vec3(.051,.138,.201),vec3(.358,.224,.214),smoothstep(50.,186.,dist));
 vec3 s=mix(base,h,.81*fog);
 return mix(s,mix(vec3(.13,.231,.268),vec3(.82,.788,.7),cloud),bank*(.253+1.12*fog)*smoothstep(1.,14.,dist)*(.27+1.05*cloud));
}
