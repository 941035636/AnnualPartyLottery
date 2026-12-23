in vec2 uv;out vec4 frag;
vec3 lantern(vec3 col,vec2 pos,float radius,float phase){
 vec2 p=turn(.046*sin(clockS+phase)+.022*sin(2.*clockS-phase))*pos/radius;
 float x=p.x,y=p.y,ax=abs(x);
 float c=length(vec2(x,y*.924));
 col+=vec3(.43,.088,.012)*exp(-c*.96);
 if(c>5.&&ax>.35)return col;
 if(y<-.8)col+=brass*.52*inkline(x,.013);
 if(y>1.&&y<3.03){
  float dx=ax-.053*(y-1.);
  float lines=1.-smoothstep(.018,.05,abs(dx));
  col=mix(col,brass*(.32+.44*gold(31.*dx)),lines);
  col+=brass*.35*inkline(x,.016)*(1.-smoothstep(1.3,2.11,y));
  col+=vec3(1.,.14,.03)*(1.-smoothstep(.0,.04,ax-.07))*boxcar(1.54,1.6,2.93,3.03,y);
 }
 float band=abs(y)-.941;
 if(abs(band)<.124&&ax<.48){
  col=brass*(.3+.45*gold(11.*x)+.36*gold(band*48.));
 }else if(abs(y)<.93&&c<1.){
  float ang=asin(clamp(x/sqrt(1.-y*y*.853),-.99,.99));
  float ribs=pow(.5+.5*cos(16.*ang),5.);
  col=mix(vec3(.57,.017,.008),vec3(1.27,.35,.08),gaus(c*1.32))*(.94+.06*ribs);
  col+=brass*(.16*ribs+.34*inkline(abs(y)-.788,.016)+.31*inkline(abs(y)-.68,.009));
  col+=cream*gaus((x-.16)/.086)*.19;
 }
 return col;
}
vec3 portal(vec2 q,float g,float fibre){
 float x=q.x,y=q.y,ax=abs(x);
 float v=t-cue(g),d=vault(g);
 vec3 col=vec3(.305,.008,.026);
 float f=sin(x*.053+.5*sin(y*.008+tempo()))*.39+sin(.143*x+.27*sin(tempo()+x*.03))*.11;
 float edge=gaus(x/131.);
 col+=vec3(.393,.045,.021)*edge*(.88+f*.38+.16*gaus((y-443.)/180.));
 col*=.7+.3*smoothstep(62.,207.,y);
 col+=vec3(.079,.021,0.)*fibre;
 col*=.96+.04*gold(.027*y+.017*x+g*2.3);
 // Embroidered ridges inside each opening. The centre is left clear for live type.
 if(y>595.){
  float s=x+g*329.;
  float h=sin(s*.012+.12)*42.+19.*sin(s*.031)+41.*warp(vec2(s*.003,1.7));
  float h2=sin(s*.019)*37.+12.*sin(s*.009)+18.*warp(vec2(.01*s,9.));
  float level=(y-723.)+h;
  float level2=(y-742.)+h2;
  if(level>0.)col=mix(col,vec3(.085,.107,.108),.67);
  col+=brass*(.76*gaus(level/1.45)+.25*gaus((level-7.)/1.8));
  if(level2>0.)col=mix(col,vec3(.034,.144,.149)*(.84+.43*fibre),.92);
  col+=brass*(.94*gaus(level2/1.32)+.36*gaus((level2-5.)/1.04));
  col+=brass*gaus((level2-31.)/26.)*.18*pow(gold(level2*.71),3.);
 }
 col+=brass*(.6*inkline(ax-132.,.93)+.38*inkline(ax-127.,.65))*boxcar(109.,124.,739.,758.,y);
 col*=.68+.32*edge;
 float ray=atan(x,680.-y);
 float beams=warp(vec2(ray*27.,.46*tempo()));
 float intense=gaus(x/(19.+160.*opening(g)));
 vec3 sun=mix(vec3(1.,.292,.051),vec3(1.41,1.21,.857),intense*(.33+.52*gaus((y-590.)/281.)+.46*beams));
 col=mix(col,sun,d);
 return col;
}
void main(){
 vec2 p=uv*RES;
 vec2 k=(p-vec2(960.,540.))/vec2(1010.,673.);
 float side=abs(k.x),r=length(k);
 float cl=tempo();
 float fibre=warp(p*vec2(.024,.26));
 float deep=warp(p*.0024+vec2(.071*cl,.0));
 float fold=.017*p.x+1.37*sin(k.y*2.43+deep+cl*.36)+deep;
 float v=.4+.38*sin(fold)+.22*sin(fold*2.43+.57*k.y);
 vec3 col=mix(vec3(.096,.003,.014),vec3(.479,.019,.028),sat(1.22-r*.92+.27*deep));
 col*=.76+.42*deep;
 col+=vec3(.221,.027,.011)*v*v*(.31+side*.81)*(.23+.92*uv.y);
 col+=vec3(.183,.044,.013)*gaus((p.y-820.)/186.)*smoothstep(1.,5.,t);
 col+=vec3(.244,.033,.007)*gaus((p.y-reel(p.x))/188.)*boxcar(0.,3.7,4.37,7.7,t);
 vec2 d=vec2(min(p.x,1920.-p.x),p.y);
 float phase=step(960.,p.x);
 vec3 lamps=lantern(col,d-vec2(268.,79.+7.*phase+65.*dolly()),35.,1.+phase*2.4);
 lamps=lantern(lamps,d-vec2(417.,45.+4.*phase+23.*dolly()),21.,3.+phase*3.7);
 col=mix(col,lamps,smoothstep(5.31,8.31,t));
 if(t>4.7){
  for(int j=0;j<5;j++){
   float g=float(j);
   vec2 q=gateUV(p,g);
   float glow=gateInk(g,q.x,q.y);
   vec2 corner=vec2(abs(q.x)-153.,abs(q.y-404.)-395.);
   float dist=length(max(vec2(0.),corner));
   if(dist>315.)continue;
   col+=vec3(.294,.067,.012)*gaus(dist/85.)*glow*(.51+.82*vault(g));
   col+=brass*gaus(dist/24.)*glow*(1.-glow);
   if(max(corner.x,corner.y)<=0.)
     col=mix(col,portal(q,g,fibre)*(.15+.85*smoothstep(11.,11.98,t)),glow);
  }
 }
 col*=.958+.059*fibre+.025*h21(floor(p));
 float y=p.y-861.;
 if(y>0.){
  vec3 wet=vec3(.128,.006,.015)+vec3(.151,.018,.016)*exp(-abs(y)*.014);
  col=mix(col,wet*(.8+.24*fibre),smoothstep(0.,32.,y)*smoothstep(3.5,6.8,t));
 }
 frag=vec4(col,1.);
}
