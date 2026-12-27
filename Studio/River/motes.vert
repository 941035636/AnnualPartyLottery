in vec2 vertex;
out vec3 tint;out vec2 coord;
flat out float flakeType;
uniform sampler2D reach;
void main(){
 float id=float(gl_InstanceID)+3.;
 float m=rnd(id+117.1),k=rnd(id*2.341),h=rnd(id+53.491),j=rnd(id+78.);
 vec4 pt;
 float size,a;
 if(id<1203.){
  vec2 xy=vec2(2000.*m-40.+cos(clockS+h*6.)*49.,fract(j-clockS/TAU)*1210.-60.);
  pt=vec4(xy*2./RES-1.,0.,1.);
  size=1.75+4.58*h;
  a=(.083+.57*wave(clockS*4.+m*21.))*(.42+.58*k);
  a*=1.-(1.-pose())*smoothstep(2.1,3.4,t)*.828;
  if(k>.946){flakeType=1.;size*=4.; a*=.48;}else flakeType=0.;
  if(h>.905){flakeType=2.;size*=2.5;a*=.118;}
  a*=1.-.849*pose()*smoothstep(38.,460.,min(xy.x,1920.-xy.x));
 }else{
  float z=fract(m+t*(2.+2.8*k)/211.);
  vec4 sec=textureLod(reach,vec2(z,.5),0.);
  float u=(k-.5)*2.86;
  float hgt=.13+sq(j)*(.32+1.81*abs(u))*(.736+.26*sin(t*2.5+6.*h));
  float x=sec.x+sec.z*(u+braid(u,sec.w))+.22*cos(t+7.*m);
  pt=project(vec3(x,hgt,sec.y));
  size=clamp(46.*(h+.57)/max(pt.w,.11),1.43,15.);
  flakeType=h>.892?1.:0.;
  a=sq(wave(id*9.721+t*(2.+h*3.23)))*.86+.094;
  if(flakeType>.5)size*=3.;
  a*=smoothstep(.38,3.,pt.w)*(1.-smoothstep(32.,114.,pt.w))*smoothstep(.9,2.9,t)*(1.-pose());
 }
 if(hold==1&&id>=1203.)a=0.;
 pt.xy+=vertex*size*2.*pt.w/RES;
 coord=vertex;tint=mix(honey,white,h)*a;
 gl_Position=pt;
}
