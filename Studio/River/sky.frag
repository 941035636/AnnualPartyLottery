in vec2 uv;out vec4 frag;
void main(){
 vec2 px=uv*RES;vec2 ray=(px-RES*.5)/lens.w;
 ray=turn(lens.z)*ray;
 float height=ray.y+lens.x;
 float x=ray.x+lens.y;
 vec2 p=vec2(x,height);
 float clouds=mist(p*vec2(5.1,14.)+vec2(.15*t,.0));
 float aurora=gaus((height-.01)/.18);
 vec3 ink=mix(vec3(.016,.059,.112),vec3(.445,.092,.073),gaus((height+.047)/.178));
 ink+=vec3(.37,.176,.081)*aurora+clouds*vec3(.131,.132,.139);
 for(int i=0;i<3;i++){
   float f=float(i);
   float ridgeY=-.014+f*.039-mist(vec2(x*4.1,54.+f))*.169;
   ink=mix(ink,mix(vec3(.066,.123,.176),vec3(.315,.246,.247),f*.27)*(.79+.41*clouds),smoothstep(-.001,.002,height-ridgeY)*.66);
   ink+=champagne*.19*gaus((height-ridgeY)/.0014);
 }
 float sparkle=h21(floor(px*.3));
 ink+=ivory*smoothstep(.996,1.,sparkle)*gaus(length(fract(px*.3)-.5)*3.4)*(.48+.25*cos(t+sparkle*2000.));
 frag=vec4(form(ink,px),244.);
}
