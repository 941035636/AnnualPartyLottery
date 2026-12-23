in vec2 vertex;out vec2 l;out vec3 tint;uniform int pass;
void main(){
 float i=float(gl_InstanceID),a=rnd(i+7.),b=rnd(i+125.),c=rnd(i+89.),d=rnd(i+1232.);
 float m=mode==1?clockS:movement();
 vec2 p,r;
 float light=1.,theta=0.;
 l=vertex;
 tint=mix(gilt,flare,a);
 if(pass==0){
  float step=mode==1?m/TAU:t*.024;
  float x=a*page.x+12.*sin(m+b*14.);
  float y=fract(b-step)*page.y;
  p=vec2(x,y);
  if(mode==0){
   float on=boxcar(1.,3.5,6.4,8.8,t);
   float f=floor(7.99*b);
   p.y=mix(y,strata(x,f).r+(c-.5)*(18.+27.*a)+12.*sin(t*1.1+9.*a),on);
  }
  light=.74*sq(sat(.49+.51*cos(3.*m+49.*d)))*(.35+.65*b);
  r=vec2(.59+.75*c);
  if(c>.965){r*=vec2(1.43,3.77);theta=m+a*17.;}
  if(mode==1)light*=.95-.83*boxcar(120.,278.,560.,743.,p.x);
 }else if(pass==1){
  // Four small chrysanthemum shells at the borders, each with its own delay and gravity.
  float group=floor(i/520.);
  bool east=group==1.||group==2.;
  vec2 src=east?vec2(754.,123.):vec2(84.,148.);
  if(group>=2.)src+=vec2(east?12.:-13.,east?84.:54.);
  float stamp=group==0.?2.73:group==1.?3.26:group==2.?7.06:8.38;
  float sec=mod(m/TAU*10.-stamp+1.5,10.)-1.5;
  float scale=group<2.?1.:.68;
  float dart=floor(mod(i,520.)/10.);
  float lag=mod(i,10.)*.019;
  float j=max(.0,sec-lag);
  float h=rnd(21.+dart+group);
  float r0=rnd(dart+group*92.);
  float theta0=TAU*dart/52.+h*.041+group*1.271;
  float power=scale*(32.+28.*r0);
  if(mod(dart,3.)==1.)power*=.59;
  float k=(1.-exp(-j*2.14))*power;
  vec2 vec=radial(theta0);
  p=src+vec*k+vec2(j*j*1.29,scale*j*j*10.4);
  theta=atan(vec.y*power*2.14*exp(-j*2.14)+j*20.8*scale,vec.x*power*2.14*exp(-j*2.14)+j*2.58);
  r=vec2(1.06+3.3*exp(-j*2.08),.48+.38*scale)*(1.0-lag*2.5);
  light=boxcar(.0,.12,.51+.29*h,1.39+.77*h,j)*(.68+.49*h)*exp(-lag*10.);
  light*=.86+.14*sin(d*14.+j*10.);
  tint=mix(gilt,white,h);
  if(dart<1.){
   float a0=sat(1.+(sec-lag)/.87);
   p=src+vec2(35.*(east?1.:-1.),170.)*(1.-a0*a0);
   theta=east?1.37:1.77;
   r=vec2(6.,.82)*(1.-lag*3.);
   light=boxcar(-.92,-.49,-.08,.01,sec-lag)*.6*exp(-lag*14.);
  }
 }else{
  float g=fract(c+.16*t);
  float k=mix(.2,1.,d)*g;
  float x=289.+k*740.;
  vec3 cr=vec3(x,211.+k*(sin(7.*k+a*5.+m)*71.+(b-.5)*330.)+24.*sin(23.*a+7.*g),24.*a);
  p=arrange(cr,0).xy;
  r=vec2(1.72,.54)*(.58+c);
  light=.68*smoothstep(.43,.96,build())*boxcar(.14,.4,.72,1.,g)*(.25+.75*a);
 }
 tint*=light;gl_Position=vec4((p+turn(theta)*(r*vertex))*2./page-1.,0.,1.);
}
