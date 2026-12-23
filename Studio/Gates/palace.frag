in vec3 local,N;in vec2 px;
flat in float gate,part,mat;
out vec4 frag;
void main(){
 float x=local.x,y=local.y;
 if(abs(part)==1.&&abs(gateUV(px,gate).x)>155.)discard;
 float m=tempo(),j=t-pulse(gate),unseal=t-cue(gate);
 vec3 n=normalize(N);
 float a=gateInk(gate,x,y);
 float reveal=boxcar(-.55,-.12,.28,.97,j);
 float width=length(local.xy-vec2(0.,332.));
 float symbol=smoothstep(-.34,.2,j-width*.0017)*(1.-smoothstep(-.51,-.025,unseal));
 if(part==2.){
   a=smoothstep(-.235,.245,j-.0024*width-.0014*x)*(1.-smoothstep(-.51,-.025,unseal));
   if(a<.001)discard;
 }else if(part==3.){
   a=smoothstep(.49,1.48,unseal);
   if(a<.001)discard;
 }else if(a<.002)discard;
 float rough=warp(local.xy*.47);
 float fibre=warp(vec2(x*.28,y*.006)+vec2(gate*58.,12.));
 float grain=h21(floor(px*1.44));
 float angle=sin(.94*m-gate*.74)*.52;
 vec3 L=normalize(vec3(-.57+angle,-.78,.36));
 float light=sat(dot(n,L)*.5+.5);
 vec3 reflected=reflect(normalize(vec3((px.x-960.)/2020.,(px.y-380.)/1720.,-1.)),n);
 float streak=exp(-sq((reflected.y+.64*reflected.x-.43*angle+.14)/.057));
 float fleck=pow(abs(cos(6.*reflected.x+7.*reflected.y+2.*angle)),9.);
 float seam=exp(-abs(x)/39.);
 float gateBloom=vault(gate);
 float fire=exp(-abs(y-630.+sin(gate)*93.)/220.);
 float running=exp(-sq((px.x-.42*px.y-((t-5.16)*539.-230.))/106.));
 vec3 col;
 if(mat==0.){
  float val=.86+.23*(fibre-.5)+.18*(rough-.45);
  float side=abs(x)/150.;
  float v=sat((y-72.)/680.);
  float ink=(.81+.23*cos((x-y*.18)*.014+gate)+.17*sin(y*.018+x*.008));
  float reflectedLight=gaus((abs(x)-54.+.17*(y-351.)-angle*121.)/53.);
  col=mix(vec3(.30,.012,.014),vec3(.887,.058,.031),light*ink);
  col*=val*(1.-.32*pow(side,3.))*(.64+.36*sin(v*PI));
  col+=vec3(.169,.037,.013)*reflectedLight*(.67+.53*fibre);
  col+=vec3(.32,.061,.006)*gaus((abs(x)-12.)/28.)*(.67+reveal);
  col*=.58+.42*smoothstep(68.,174.,y);
  col*=1.-.19*gaus((width-93.)/4.)*symbol;
  float q=length(vec2(abs(x)-46.,y-490.));
  col*=1.-.51*gaus(q/33.);
  col*=1.-.37*gaus((length(vec2(abs(x)-46.,y-518.))-22.)/4.);
  float level=646.+34.*sin((x+gate*300.)*.008)+12.*sin(x*.02+gate);
  float u=y-level;
  float trim=gaus((u+4.*sin(.019*x+u*.015))/41.);
  float line=inkline(sin(u*.871+sin(x*.038+u*.016)),.08);
  col=mix(col,vec3(.048,.184,.193)*(.49+.51*rough),.84*trim);
  col+=brass*(.41+.4*fibre)*trim*line*.71+brass*.58*gaus((abs(u)-34.)/1.6);
  col+=vec3(.168,.038,.011)*symbol*gaus(width/98.);
  col+=brass*gaus(x/2.2)*(.07+.72*smoothstep(11.21,12.,t));
  col+=vec3(.31,.089,.019)*running*.49;
 }else if(mat==3.){
  col=vec3(.263,.019,.018)*(.51+light)*(.77+.43*rough)+brass*(.24*streak+.037*fleck);
  if(part==2.)col=vec3(.395,.024,.015)*(.7+rough*.38);
 }else if(mat==4.){
  col=vec3(.025,.248,.235)*(.73+.48*rough)+vec3(.063,.076,.06)*light;
 }else{
  float vary=.45+.32*light+.36*(fibre-.5)+.24*(rough-.5)+.11*cos((y-x)*.046+m);
  float gloss=.21*fleck+.81*streak+.07+running*.5;
  col=engrave(vary,gloss)*(.42+.68*light+.34*fleck+.37*streak);
  if(part==2.&&mat==1.)col=mix(col,engrave(.95,light*.75),.49);
  if(mat==2.)col*=vec3(.53,.386,.295);
  if(mat==5.)col=mix(brass,cream,.56+.29*cos((x+y)*.062-2.*m))*(.86+.26*rough)+vec3(.11)*streak;
  if(part==2.)col+=brass*reveal*.42;
  col+=brass*.31*gateBloom;
 }
 if(abs(part)==1.)col*=1.-.72*hinge(gate);
 if(part==2.)col+=cream*gaus((j-.0024*width-.0014*x)/.082)*.66;
 col+=brass*(1.-a)*.56;
 col*=.945+.113*grain;
 frag=vec4(col,a);
}
