uniform int hold;
const vec3 brass=vec3(1.,.630,.24),cream=vec3(1.,.872,.614),lacquer=vec3(.551,.023,.018);
float tempo(){return mix(t,15.0+1.58*sin(clockS),float(hold));}
float dolly(){return hold>0?1.:smoothstep(13.57,16.38,t);}
float pulse(float g){return 8.12+.71*g;}
float cue(float g){return 14.2-1.1*abs(g-2.);}
float hinge(float g){
  float j=t-cue(g);
  float a=smoothstep(-.095,1.29,j);
  float b=smoothstep(.0,.72,j);
  return .66*a+.34*b;
}
float opening(float g){return smoothstep(-.35,1.86,t-cue(g));}
float gold(float x){return .5+.5*sin(x);}
float warp(vec2 p){return noise(p)*.48+noise(p*2.37)*.28+noise(p*7.3)*.16+noise(p*13.5)*.08;}
float vault(float g){return boxcar(-.1,.22,.42,1.91,t-cue(g));}
float arch(float g){return 4.7+.164*abs(g-2.);}
float gateInk(float g,float x,float y){
 float since=t-arch(g);
 return smoothstep(.09,.9,since-.00165*(800.-y)-.0008*abs(x));
}
float reel(float x){return 615.+65.*sin(x/248.+.6*t);}
vec4 frame(float g){
 float h=abs(g-2.);
 float f=dolly();
 float drift=1.-smoothstep(3.4,10.9,t);
 float push=1.-.205*drift-.026*smoothstep(11.4,13.3,t)*(1.-f);
 float y=mix(77.+h*76.,208.+h*77.,f)+47.*drift;
 float bottom=mix(866.-h*12.,891.-h*9.,f)-31.*drift;
 float dx=mix(354.,375.,f);
 float xx=960.+dx*(g-2.)*push + (g-2.)*13.*drift;
 return vec4(xx,y,push,(bottom-y)/800.);
}
vec2 gateUV(vec2 p,float g){
 vec4 fr=frame(g);
 return (p-fr.xy)/fr.zw;
}
vec3 engrave(float x,float shine){
 vec3 a=mix(vec3(.363,.117,.028),brass,sat(x));
 return mix(a,cream,sat(shine));
}
float inkline(float v,float wid){
 return 1.-smoothstep(wid,wid+max(.0001,fwidth(v)),abs(v));
}
