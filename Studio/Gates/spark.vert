in vec2 vertex;
out vec2 v;
out vec3 hue;
flat out float kind;
void main(){
 float id=float(gl_InstanceID)+17.;
 float j=rnd(id+2.),k=rnd(id*1.21),l=rnd(id+106.),m=rnd(id+225.);
 vec2 p,size;
 float a,ang=0.;
 vec3 col=mix(honey,white,l);
 kind=0.;
 float spin=clockS*2.+10.*m;
 if(id<837.){
  float n=fract(k-(clockS/TAU)*(1.+step(.82,l)));
  float width=1.4+3.4*l;
  p=vec2(1920.*j+cos(spin)*17.+14.*sin(3.*m+clockS),1120.*n-20.);
  a=boxcar(0.,.09,.91,1.,n)*(.084+.42*sq(gold(spin)))*(.46+.54*abs(cos(spin)));
  if(m>.924){
    width*=5.;
    a*=.186;
    kind=2.;
  }
  if(j>.2&&j<.8)a*=.37;
  if(l<.06&&m<.92){kind=3.;width=17.;a*=2.;}
  a*=1.-.81*dolly()*boxcar(370.,432.,734.,826.,p.y);
  size=vec2(width);
 }else if(id<1887.){
  float start=.59+k*3.2;
  float life=(t-start)/(1.58+1.55*j);
  float birth=.86*life-.32*life*life;
  float x=2220.*l+birth*603.-401.;
  p=vec2(x,reel(x)+(m-.5)*(43.+101.*sq(k))-life*life*(316.+173.*j));
  a=boxcar(.0,.14,.44,1.,life)*(.24+.55*l)*(.53+.47*sin(17.*j+4.81*t));
  size=vec2(3.+j*3.,1.7+l*2.2);
  ang=-.52*life+.21*cos(x/248.+.6*t);
 }else if(id<2297.){
  float g=mod(id,5.);
  vec4 f=frame(g);
  float time=t-pulse(g)+.19-j*.38;
  float r=15.+160.*(1.-exp(-time*2.8))+17.*cos(j*TAU);
  p=f.xy+f.zw*vec2(0.,332.)+radial(l*TAU)*r;
  a=boxcar(.0,.12,.32,1.19,time)*(.41+.7*m);
  size=vec2(2.+(1.-smoothstep(.0,.48,time))*9.,2.5+j*1.55);
  ang=l*TAU;
 }else{
  float g=mod(id,5.);
  vec4 f=frame(g);
  float u=max(-.1,t-cue(g)-.11-j*.72);
  float speed=1.+k*.78;
  float spread=(1.-exp(-1.24*u));
  float phi=(m-.5)*3.84;
  vec2 origin=f.xy+vec2(0.,(329.+361.*k)*f.w);
  vec2 vec=vec2(sin(phi)*252.,-cos(phi)*406.)*speed;
  p=origin+vec*spread+vec2(63.*sin(4.*u+k*5.),108.*u*u);
  a=boxcar(.0,.17,.71,2.16,u)*(.69+.52*sq(cos(spin+u*3.)))*(1.-smoothstep(15.93,16.97,t));
  size=vec2(7.+6.*l,(.67+3.5*k)*cos(u*6.+m*TAU));
  ang=phi+u*2.43+7.*j;
  kind=1.;
  if(l<.7){
   kind=0.;size=vec2(m*3.+3.);
  }
  if(l>.95){
   kind=3.;size=vec2(28.);a*=.64;ang=.3;
  }
 }
 v=vertex;
 hue=col*a;
 vec2 px=p+turn(ang)*(vertex*size);
 gl_Position=vec4(px*2./RES-1.,0.,1.);
 if(a<.003)gl_Position=vec4(-2.,-2.,0.,1.);
}
