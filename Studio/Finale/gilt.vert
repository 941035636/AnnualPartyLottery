in vec2 vertex;
out vec2 spot;
out vec3 paint;
uniform int pass;
void main(){
 float id=float(gl_InstanceID)+1.;
 float a=rnd(id+1.), b=rnd(id+141.2), f=rnd(id+407.), k=rnd(id+1161.9);
 vec2 c=vec2(0.),radius=vec2(1.);
 float theta=0.,power=0.;
 spot=vertex;
 if(pass==0){
    // Glints float up through the folds; time is periodic over 12 seconds.
    float y=fract(a-clockS/TAU);
    float x=1920.*b+11.*sin(9.*y+clockS+f*11.);
    float mask=smoothstep(.23,.42,abs(b-.5))+.35*smoothstep(.81,.95,y);
    c=vec2(x,y*1180.-50.);
    power=(.033+.79*pow(f,3.))*(.25+.74*sq(.5+.5*cos(3.*clockS+23.*a)))*(.095+mask);
    radius=vec2(1.46+k*k*4.5);
 }else if(pass==1){
    // Visible points of molten thread carried by the river.
    float x=2010.*fract(a+clockS/TAU)-45.;
    float v=(b-.5)*(13.+36.*k);
    c=vec2(x,1037.-139.*pow(abs(x-960.)/960.,3.5)-17.*sin(x*.009+.42*sin(clockS))+v);
    power=(.73+.6*cos(2.*clockS+16.*k))*smoothstep(2.,3.,t);
    radius=vec2(1.5+f*3.,1.5+f*1.9);
 }else if(pass==2){
    float group=floor((id-1.)/560.);
    float u=(t-6.64-.17*group)/1.26;
    float lead=floor((id-1.)/7.);
    float angle=rnd(lead+225.)*TAU;
    float v=sat(u-.005*mod(id-1.,7.));
    float r=(.28+.78*rnd(lead+520.))*181.*(1.-pow(1.-v,3.));
    float left=mod(group,2.);
    vec2 origin=vec2(mix(235.,1689.,left),214.);
    if(group>1.5)origin=vec2(mix(101.,1819.,left),459.);
    c=origin+radial(angle)*r+vec2(0.,59.*v*v);
    power=boxcar(0.,.08,.32,1.,u)*(.96-.14*mod(id-1.,7.))*(.56+.74*b);
    radius=vec2(2.+7.*sq(1.-v),1.5+b*2.);
    theta=angle;
 }else{
    float side=b>.5?1.:-1.;
    float u=smoothstep(1.42,3.29,t-.38*f);
    c=vec2(960.+side*(1004.*u+52.*k),a*1180.-70.+48.*u);
    power=boxcar(1.23,1.66,3.27,3.88,t)*(.18+f)*1.3;
    radius=vec2(2.+31.*k*sin(PI*u),1.5+b*1.6);
 }
 paint=mix(honey,white,k)*power;
 gl_Position=vec4((c+turn(theta)*(radius*vertex))*2./RES-1.,0.,1.);
}
