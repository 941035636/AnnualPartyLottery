in vec2 v;
out vec2 cell;
flat out float type;
flat out float illumination;
flat out vec3 hue;
void main(){
 float i=float(gl_InstanceID);
 float a=rnd(i*.227+3.);
 float b=rnd(i*.38+15.);
 float c=rnd(i*.87+.4);
 float d=rnd(i*1.31+1.7);
 float side=mod(i,2.)*2.-1.;
 vec2 size=vec2(.0),center=vec2(0.);
 float l=0.,angle=0.;
 hue=mix(vec3(.924,.344,.069),cream,a*.82);
 type=0.;
 cell=v;
 if(i<640.){
   // Stray gilt specks on travelling air currents, 10 s loop.
   float drift=clockS+TAU*a;
   center=vec2(2030.*b-55.+61.*cos(drift),1160.*fract(c-clockS/TAU)-40.);
   float depth=1.+.42*sin(drift+31.*c);
   size=vec2(1.04+5.5*pow(a,6.))*depth;
   l=(.16+.65*pow(wave(drift*5.+16.*d),2.))*(.18+.51*a);
   float after=1.-.92*(1.-smoothstep(716.,922.,abs(center.x-960.)))*boxcar(128.,259.,915.,985.,center.y);
   l*=mix(.9,after,settle());
   if(i<95.){
      size=vec2(6.+24.*pow(a,4.))*depth;
      l*=.33+.54*boxcar(4.95,5.85,7.66,9.8,t);
      type=1.;
   }
   l*=1.-.82*boxcar(3.24,4.21,5.31,6.2,t);
 }else if(i<1170.){
    float x=(b-.5)*2250.;
    float progress=t-1.-b*.83;
    float grow=smoothstep(1.45,3.34,t);
    float phase=x/307.-.96*t;
    float width=(4.+126.*grow)*(.89+.15*cos(phase*1.6+.2*t));
    center=vec2(x+960.,600.+144.*sin(phase)-.14*x+side*(width+187.*a*a)+35.*cos(3.6*t+c*6.));
    size=vec2(1.+6.*d*d,1.+2.*d);
    angle=-.135+.41*cos(phase);
    l=boxcar(-.5,.69,1.89,2.68,progress)*(.22+.83*wave(28.*c+6.*t));
 }else if(i<1550.){
    // Side fountains: ballistic fans, then a quiet fall past the outside cards.
    float age=t-14.87-c*.49;
    float k=max(0.,age);
    float speed=253.+b*456.;
    float x=side*(859.-(a-.5)*k*speed);
    float y=985.-(735.+462.*d)*k+354.*k*k;
    center=vec2(960.+x,y);
    size=vec2(2.8+6.6*b,1.45+2.45*a);
    angle=k*(6.+12.*c)+TAU*b;
    l=boxcar(.0,.068,.53,1.05,age)*(.24+wave(.94*angle))*(1.-smoothstep(16.22,16.49,t));
    l*=.095+.91*smoothstep(734.,833.,abs(x));
    type=2.;
 }else{
    float seed=i-1550.,j=mod(seed,10.);
    float progress=gate(j);
    float k=max(.0,progress-.465);
    float flow=83.*a+132.*k;
    center=vec2(320.+320.*mod(j,5.)+side*(137.+k*123.*c),373.+330.*floor(j/5.)+(b-.5)*287.-flow*.61+k*k*82.);
    l=boxcar(.46,.57,.66,1.03,progress)*(.35+a*.5);
    size=vec2(2.3+2.54*b);
 }
 illumination=l;
 if(l<.007)center=vec2(-120.);
 gl_Position=vec4((center+turn(angle)*(size*v))*2./RES-1.,0.,1.);
}
