in vec2 uv;out vec4 frag;
vec3 sunDisc(vec3 bg,vec2 p,vec2 pos,float radius,float pop,float tex,float clouds){
 vec2 q=p-pos;
 float d=length(q)-radius;
 float h=q.y/radius*.5+.5;
 float ref=pow(sat(h),1.33);
 vec3 pigment=mix(vec3(.513,.046,.039),vec3(.97,.325,.102),sat(.085+ref*.84+.18*clouds));
 pigment*=.86+.22*tex+.09*clouds;
 bg+=vec3(.167,.039,.006)*gaus(d/(radius*.74))*pop;
 return mix(bg,pigment,pop*(1.-smoothstep(-.39,.43,d)))+gilt*.26*gaus(d/.34)*pop;
}
vec3 silkRock(vec4 bed,vec2 p,int layer,float paper,float time,float stamp){
 float f=float(layer);
 float dz=p.y-bed.r;
 float x=sampleX(p.x,f);
 float y=max(0.,dz);
 // "Axe cut" grain catches an oblique warm light. Finer, broken threads follow the grain.
 float thickness=mix(1.,.54,cameraPull());
 float mineral=exp(-y/(thickness*95.));
 float roll=noise(vec2(.026*x+f,y*.011));
 float twist=(roll-.5)*min(y,49.)*.72;
 float slope=bed.g*.86+bed.b*.14;
 float z=x+twist+y*.098+3.3*noise(vec2(x*.077,p.y*.045));
 vec2 fibres=vec2(z-f*39.,p.y);
 float vein=fbn(fibres*vec2(.063,.013));
 float crack=fbn(fibres*vec2(.165,.031)+vein);
 float stone=(vein*.65+.35*crack);
 float key=sat(.47+.28*slope+1.26*(stone-.52)+.16*roll);
 float face=.51+.59*key+.46*(stone-.4);
 const vec3 inks[8]=vec3[8](vec3(.452,.144,.096),vec3(.248,.153,.137),vec3(.054,.203,.226),
 vec3(.012,.184,.185),vec3(.007,.111,.135),vec3(.025,.116,.134),vec3(.334,.121,.043),vec3(.358,.012,.024));
 vec3 c=inks[layer]*face*(1.32+.12*crack)*(.59+.64*mineral);
 if(layer>1&&layer<6)c+=vec3(.008,.061,.044)*smoothstep(.51,.71,crack);
 c+=vec3(.044,.008,.012);
 float glint=.5+.5*sin(.022*x-1.8*f-.8*time+.9*bed.g+.035*y);
 float erode=fbn(vec2(x*.16,p.y*.108));
 float dust=pow(sat(.34*key+.51*erode+.28*paper),6.);
 float cut=lace(.39*z+.44*crack,.063);
 float crossing=lace(y*.755+twist*.39+noise(vec2(x*.013,y*.02))*4.,.078);
 float edging=exp(-y/(5.+20.*glint));
 float thread=max(.019,.057*glint)*cut+.41*dust;
 c+=mix(bronze,flare,key)*thread*(.64+1.45*edging);
 c+=gilt*edging*(.23*crossing+.091*key+.08*cut)*(.7+.41*glint);
 if(layer>=6){
   c+=mix(bronze,flare,glint)*(.29*crossing+.31*dust+.13)*exp(-y/24.)*(layer==6?1.25:.46);
   c*=vec3(1.,.93,.86);
 }
 if(layer>4){
   float weft=y*.55+smoothstep(0.,46.,y)*9.*sin(.049*x+f*3.+y*.04)+.8*erode;
   c+=mix(bronze,gilt,key)*lace(weft,.067)*(.41+.61*glint)*exp(-y/23.);
 }
 c*=.8+.31*paper;
 // Wisps of cloud silk are held between the near and far planes.
 float mist=1.-smoothstep(1.8,5.5,f);
 float bank=fbn(vec2(.014*x+.28*time,.114*p.y+f*.22));
 float breathe=exp(-sq((p.y-mix(209.+f*32.,344.+f*11.,cameraPull())+31.*(bank-.5)+12.*sin(x*.019-f*.8))/(22.+f*2.1)));
 vec3 haze=mix(vec3(.795,.388,.19),vec3(.598,.473,.352),sat(f*.45));
 c=mix(c,haze,mist*sat(.047+smoothstep(9.,129.,y)*.25+(.135+.77*bank)*breathe));
 float hair=gaus((dz-.23*paper)/(.37+.2*key));
 float top=gaus(dz/2.44);
 float light=(.21+.52*key+.31*glint)*(.54+.54*paper);
 c+=mix(gilt,flare,glint)*hair*light + bronze*(.08+.25*stamp)*top;
 return c;
}
void main(){
 vec2 p=uv*page;
 float time=movement();
 float grain=h21(floor(p*2.45));
 vec2 rough=vec2(noise(p*.46),noise(p*.73));
 float tex=.4*grain+.37*rough.x+.23*rough.y;
 float brush=fbn(.005*p+rough*.035);
 float open=mode==1?1.:smoothstep(.5,4.7,t);
 float side=sin(.017*p.x-.014*p.y+brush*4.+.34*sin(time));
 vec3 col=mix(vec3(.122,.004,.012),vec3(mode==1?.543:.378,.024,.024),sat(.21+.55*brush+.14*side+.22*uv.y));
 col+=vec3(.154,.024,.009)*gaus(length((p-vec2(48,0))/vec2(273,168)))*float(mode);
 col+=vec3(.079,.012,.01)*gaus(length((p-vec2(380,245))/vec2(348,144)));
 col*=.84+.28*tex;
 float paint=mode==1?0.:boxcar(3.5,6.,6.7,10.3,t);
 float cloud=fbn(vec2(.009*p.x+.23*time,.118*p.y+2.*brush));
 float sky=gaus((p.y-175.-28.*(brush-.5))/125.);
 col+=vec3(.375,.157,.046)*sky*paint*(.42+.76*cloud);
 if(mode==1){
  col=sunDisc(col,p,vec2(78.,376.),30.,1.,tex,cloud);
  col=sunDisc(col,p,vec2(731.,342.),65.,1.,tex,cloud);
 }else{
  float sun=smoothstep(6.47,9.1,t);
  float dawn=smoothstep(8.14,11.1,t);
  float peak=smoothstep(9.9,14.68,t);
  col=sunDisc(col,p,vec2(141.-42.*flight(),mix(352.,246.+48.*flight(),sun)),49.,sun*.87,tex,cloud);
  col=sunDisc(col,p,vec2(721.,mix(398.,277.,dawn)),62.,dawn*.79,tex,cloud);
  col=sunDisc(col,p,vec2(440.+35.*peak,mix(517.,192.,peak)),112.+44.*peak,peak,tex,cloud);
 }
 float vapor=fbn(vec2(.007*p.x-.16*time,.095*p.y+2.*brush));
 if(mode==0){
   float fog=gaus((p.y-mix(200.,311.,cameraPull())+16.*brush)/34.);
   col+=vec3(.33,.131,.044)*fog*(.16+vapor*cloud)*smoothstep(3.6,5.9,t);
 }
 for(int i=0;i<8;i++){
  float f=float(i),a=unfurl(p.x,f);
  if(a<.012) continue;
  vec4 bed=strata(p.x,f);
  float d=p.y-bed.r;
  if(d< -1.0)continue;
  float stroke=mode==1?0.:boxcar(.02,.32,.44,.96,a);
  float appear=smoothstep(.06,.86,a)*smoothstep(-.41,.37,d)*smoothstep(.04,.97,a+.53-d*.0026);
  vec3 painted=silkRock(bed,p,i,tex,time,stroke);
  col=mix(col,painted,appear);
  if(i==2||i==4){
   float drift=p.x+(i==2?time:-time)*7.;
   float depth=mix(266.+(f-2.)*34.,355.+(f-2.)*21.,cameraPull());
   float height=p.y-depth+7.*sin(drift*.021+f)+7.*(cloud-.45);
   float cloudBank=gaus(height/(9.+10.*vapor))*smoothstep(.29,.74,fbn(vec2(.01*drift+f,.11*p.y)));
   col=mix(col,vec3(.82,.581,.34),.36*cloudBank*appear*(1.-.58*cameraPull()));
  }
 }
 if(mode==0){
  float x=(t-2.87)*336.-41.;
  float d=length((p-vec2(x,ribbon(x)))*vec2(.45,1.));
  col+=gilt*(.27*exp(-d*.039)+.64*exp(-d*.48))*(1.-unfurl(x,1.));
  col+=vec3(.135,.042,.008)*(1.-open)*gaus((p.y-ribbon(p.x))/39.);
 }
 col*=1.-.205*sq(length(uv-.5)*1.44);
 frag=vec4(col,1.);
}
