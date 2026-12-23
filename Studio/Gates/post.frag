uniform sampler2D image;in vec2 uv;out vec4 frag;
// Low, scalloped ribbons of satin. Woven gold hems catch light at the change of curvature.
vec3 satin(vec3 col, vec2 p, float side, float layer){
 float x=p.x;
 float w=tempo();
 float rise=boxcar(3.35,5.05,6.71,8.93,t);
 float f=x*.0065+.48*sin(w*1.42+side*1.8+layer)+.3*side+layer*.97;
 float h=sin(f)+.39*sin(.74*f+.74*w+side);
 float y=p.y-855.-.379*x-h*(62.+64.*rise)+26.*sin(f*.55+.2)-layer*77.+182.*rise;
 float b=sin(.63*f-w*.48)+.85*sin(f*.32+side+.4*w);
 float thick=(87.+25.*b)*(1.-smoothstep(540.,1110.,x));
 if(abs(y)>thick*1.09||thick<1.)return col;
 float u=y/thick;
 float kink=sin(2.*f+.61*w)*.36+.59;
 float shimmer=pow(gold(9.4*f+u*8.),7.);
 float shine=.88*gaus((u-kink)/.55)+.56*gaus((u+.65)/.262);
 float thread=pow(gold(u*31.+f+side),5.);
 float v=.6+.4*cos(.57*f-1.73*w+u*2.);
 float fibre=h21(floor(p*vec2(.29,1.53)));
 vec3 c=vec3(.224,.0,.022)+vec3(.81,.048,.012)*shine*v+vec3(.137,.023,.012)*shimmer*shine;
 c*=.88+.12*fibre;
 float edge=gaus((u+.969)*thick/1.73)+.39*gaus((u+.873)*thick/1.41);
 c+=brass*(.67+.46*v)*edge+brass*gaus((u+.77)/.125)*thread*v*.53;
 c+=brass*.146*gaus((u+.87)/.193)*shimmer;
 float mask=(1.-smoothstep(.97,1.,abs(u)))*(1.-smoothstep(458.,900.,x));
 return mix(col,c,mask*smoothstep(3.6,4.81,t)*(.84+.09*layer));
}
void main(){
 vec2 p=uv*RES;
 vec3 c=textureLod(image,uv,0.).rgb;
 float x=p.x;
 float amp=smoothstep(4.58,7.83,t);
 if(p.y>776. && amp>.0){
  float g=clamp(floor((x-960.)/(frame(3.).x-960.)+2.5),0.,4.);
  vec4 fr=frame(g);
  float y0=fr.y+fr.w*822.+5.;
  float depth=(p.y-y0)/184.;
  float j=1.+.211*depth;
  vec2 q=vec2(960.+(x-960.)/j,(2.*y0-p.y)-95.*depth);
  float fleck=noise(vec2(p.x*.059,p.y*3.4))-.5;
  q.x+=fleck*(2.+21.*depth);
  q.y+=fleck*(3.+13.*depth);
  vec3 mirrored=textureLod(image,q/RES,1.25+1.92*depth).rgb;
  vec3 soft=textureLod(image,q/RES,4.5).rgb;
  float strength=.61*exp(-1.56*depth)*smoothstep(0.,.041,depth);
  c+=(mirrored*.77+soft*.33)*(1.+.21*fleck)*amp*strength;
  for(int i=0;i<5;i++){
    vec4 f=frame(float(i));
    float h=max(0.,p.y-f.y-f.w*790.);
    float a=x-960.-(f.x-960.)*(1.+h*.00167);
    float b=abs(a)/(14.+h*.43+hinge(float(i))*82.);
    float rays=.64+.36*noise(vec2(b*11.,float(i)*7.));
    c+=brass*vault(float(i))*smoothstep(0.,25.,h)*gaus(h/187.)*gaus(b*.83)*rays;
  }
 }
 float g=clamp(floor((x-960.)/(frame(3.).x-960.)+2.5),0.,4.);
 vec2 r=gateUV(p,g);
 float gap=(t-cue(g));
 float edge=gaus((r.y-542.)/343.);
 float offset=141.*(1.-cos(1.58*hinge(g)));
 float k=gaus((gap-.213)/.335);
 c+=cream*k*(.75*exp(-abs(abs(r.x)-offset)/4.2)+.44*gaus(r.x/38.))*edge;
 c+=amb*vault(g)*gaus((r.y-653.)/260.)*gaus(r.x/104.)*.24;
 float rise=gaus((t-5.27-.00165*(800.-r.y)-.165*abs(g-2.))/.184);
 c+=brass*.41*rise*gaus((abs(r.x)-164.)/46.)*boxcar(-131.,1.,757.,887.,r.y);
 if(p.y>347.){
  vec2 edge=vec2(min(p.x,1920.-p.x),p.y);
  float side=step(960.,p.x);
  c=satin(c,edge,side,0.);
  c=satin(c,edge,side,1.);
 }
 vec3 haze=vec3(0.);
 for(int j=0;j<5;j++){
  vec3 sampleC=textureLod(image,uv,float(j+2)).rgb;
  haze+=max(sampleC-vec3(.84,.54,.28),0.)*.062;
 }
 c+=haze;
 c=mix(c,vec3(.9)+.099*(1.-exp(-max(vec3(0.),c-.90)*10.)),step(vec3(.90),c));
 c+=(h21(floor(uv*RES))-.5)*.009;
 frag=vec4(c,1.);
}
