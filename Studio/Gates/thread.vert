in vec2 grid;
out vec2 st;
out vec3 ink;
void main(){
 float id=float(gl_InstanceID);
 float u=grid.x;
 float j=rnd(id+7.),k=rnd(id+38.),w=rnd(129.+id);
 float x=u*2140.-110.;
 float y=reel(x);
 float width=1.3+1.6*j;
 float a;
 vec2 axis=vec2(0.,1.);
 vec3 col=mix(amb,white,k);
 if(id<70.){
   float form=smoothstep(2.85,5.94,t);
   float petal=sin(x*.006+2.7*t)+.85*cos(x*.0041-1.55*t);
   float sail=sin(x*.0042-2.13*t+j*.49);
   float slope=sin(PI*(u+.027));
   float thickness=(.42+.35*abs(petal))*(148.-74.*smoothstep(.74,3.91,t)+123.*form);
   float flow=smoothstep(3.72,6.67,t);
   float base=mix(y,941.+106.*sail+93.*sin(x*.002+1.),flow);
   y=base+(j-.5)*thickness*petal+(.18*slope+.82)*sin(3.3*t+u*16.+k*5.)*24.*(1.07-form);
   a=.41*boxcar(.42,.74+2.42*k,5.04+1.07*k,6.95+1.41*k,t);
   float rush=fract(u*.85-t*(.22+j*.24)+k*3.);
   a*=.29+1.39*gaus((rush-.38)/.135);
   if(id<17.){
    width=17.+42.*w;
    a*=.17;
    col=mix(vec3(.69,.008,.013),amb,k*.77);
   }
   if(id<3.){y=mix(reel(x),base,flow);width=4.+id*10.;a*=.92;col=brass;}
 }else if(id<120.){
   float g=floor((id-70.)/10.);
   vec4 f=frame(g);
   float side=mod(id,2.)*2.-1.;
   float time=t-3.7-abs(g-2.)*.174-.45*j;
   float v=clamp(time/2.91,0.,1.23);
   float tip=v*1.23;
   float l=u*1.28;
   float h=smoothstep(.0,.436,l);
   float edge=smoothstep(.32,1.13,l);
   float brow=smoothstep(1.08,1.26,l);
   float delta=(w-.5)*57.;
   x=f.x+side*mix(-18.+89.*k,163.*f.z,h)*(1.-brow);
   x+=side*(41.*sin(11.*l+1.9*t+j)*sin(h*PI)+delta*sin(PI*edge)+.06*delta);
   y=mix(reel(x),f.y+f.w*805.,h);
   y=mix(y,f.y+7.,edge)+delta*.16;
   a=boxcar(-.034,.0,.28,.79,tip-l)*boxcar(.0,.32,2.47,3.42,time);
   a*=.64*gaus((tip-l)/.089)+.286;
   axis=mix(vec2(0.,1.),vec2(1.,0.),boxcar(.26,.38,1.06,1.135,l));
   width=mix(2.,18.,sq(w)*w);
   if(w>.62)a*=.38;
 }else{
   // Single flourish, threading the five medallions in the same order as the bells.
   float h=(x-960.)/354.;
   float arc=sin(TAU*h);
   float rise=sqrt(h*h+.033);
   float delay=t-9.54-h*.71;
   float bend=(j-.5)*sin(3.28*h);
   y=403.+45.*rise+arc*67.+31.*bend+32.*(k-.5)+38.*sin(PI*h);
   a=boxcar(-.09,.03,.094,1.21,delay-.19*j)*boxcar(7.33,7.84,11.04,11.91,t);
   a*=.11+.63*gaus((delay-.17*j)/.064);
   width=mix(1.5,14.,w*w*w);
   if(width>4.4)a*=.31;
 }
 st=grid;
 ink=col*a;
 gl_Position=vec4((vec2(x,y)+axis*grid.y*width)*2./RES-1.,0.,1.);
}
