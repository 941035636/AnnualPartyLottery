uniform int mode;
uniform int actor;
uniform sampler2D relief;
const vec2 page=vec2(836.,470.25);
const vec3 bronze=vec3(.64,.285,.085);
const vec3 gilt=vec3(1.0,.658,.30);
const vec3 flare=vec3(1.0,.85,.61);
const vec3 garnet=vec3(.55,.041,.052);
const vec3 lacquer=vec3(.225,.012,.019);
float flight(){return smoothstep(10.35,14.84,t);}
float movement(){return mode==1?1.1*sin(clockS): t*.81;}
float born(){return actor==0?7.18:actor==1?8.55:9.86;}
float build(){return mode==1?1.:smoothstep(born(), born()+(actor==0?1.29:actor==1?1.59:2.12),t);}
float ribbon(float x){return (615.+65.*sin(x*2.29665/248.+.6*t))*.43542;}
float unfurl(float x,float f){
 if(mode==1)return 1.;
 float beat=3.36+.67*x/page.x+.102*f;
 return smoothstep(beat,beat+1.85+.047*f,t);
}
float cameraPull(){return mode==1?1.:smoothstep(6.18,11.60,t);}
float sampleX(float x,float f){
 float slide=mode==1?sin(clockS+f)*1.55: (38.-72.*smoothstep(3.7,10.4,t)-27.*flight());
 return x+slide*(.27+.112*f);
}
vec4 strata(float x,float f){
 float u=sampleX(x,f);
 vec4 terrain=textureLod(relief,vec2((u+155.125)/1150.25,(f+.5)/8.),0.);
 float d=cameraPull();
 float near=f/7.;
 float side=gaus(x/152.)+.87*gaus((x-836.)/174.);
 float y=mode==1?411.+.178*(terrain.r-185.)-19.*side+f*1.86:
  mix(mix(terrain.r,241.,.134),332.+.356*(terrain.r-185.)-32.*side+f*3.68,d);
 if(mode==0)y+=flight()*(27.-19.*side);
 // Allow ink and gilt to cross over. Offset the lower, scarlet folds from the more distant peaks.
 float shift=gaus((x-555.)/121.)-gaus((x-217.)/141.);
 y+=(f==6.?23.:f==7.?-14.:f==5.?-18.:0.)*shift*mix(1.,.65,d);
 y-=f==7.?11.*gaus((x-763.)/95.):0.;
 float crease=gaus((x-318.)/85.)-gaus((x-605.)/141.);
 y+= (f==4.?13.:f==6.?-21.:f==7.?18.:0.)*crease*mix(1.,.61,d);
 y+= (f==4.?-20.:f==5.?-23.:0.)*gaus((x-753.)/90.)*d;
 y+= f==1.?-42.*gaus((x-240.)/65.)*d:0.;
 float a=unfurl(x,f);
 terrain.r=mix(ribbon(x),y,a);
 terrain.gb*=a*mix(1.,mode==1?.21:.48,d);
 return terrain;
}
vec3 pose(){
 if(mode==1) return vec3(685.,349.+1.25*cos(clockS),.298);
 float u=t-born(), k=flight();
 if(actor==0){
  // A compact uphill bound on the near left bank. The chest rises before the hips.
  float rise=smoothstep(-.16,2.64,u), drift=smoothstep(1.54,5.93,u);
  return vec3(46.+119.*rise-43.*drift,312.-154.*rise-55.*sin(PI*rise)+22.*drift+2.3*cos(1.45*u),.212+.094*rise-.025*k);
 }
 if(actor==1){
  float rise=smoothstep(-.29,2.91,u), gliding=smoothstep(1.89,6.56,u);
  return vec3(783.-128.*rise+65.*gliding,285.-166.*rise-66.*sin(PI*rise)+5.*gliding+2.5*sin(1.68*u),.225+.126*rise-.038*k);
 }
 float up=smoothstep(-.23,3.15,u);
 return vec3(538.-92.*up-29.*k,314.-117.*up-29.*sin(PI*up)+2.5*cos(u*1.3),.36+.198*up+.239*k);
}
#ifdef THREE_SUNS
// Only the first-prize opening drives the live 3D lofts. The same root and
// spine transform is applied to the mesh, its silk filaments and wind trails.
uniform vec4 placement;  // page centre, scale, pitch
uniform vec4 carriage;   // yaw, neck, arch, tail
vec3 leapPose(vec3 p,int bone){
 float neck=1.-smoothstep(115.,190.,p.y);
 if(bone==0){
  float tail=boxcar(511.,548.,573.,615.,p.x)*boxcar(183.,210.,242.,264.,p.y);
  p.xy=vec2(513.,235.)+turn(carriage.w*tail)*(p.xy-vec2(513.,235.));
  p.xy=vec2(298.,153.)+turn(carriage.y*neck)*(p.xy-vec2(298.,153.));
  // Keep the two attendants' smaller horn silhouettes.
  if(actor==0)p.xy=mix(p.xy,vec2(302,69)+(p.xy-vec2(302,69))*.79,neck*smoothstep(301.,357.,p.x));
  if(actor==1)p.xy=mix(p.xy,vec2(299,65)+(p.xy-vec2(299,65))*vec2(.85,.97),neck*smoothstep(302.,364.,p.x));
 }
 p.y+=carriage.z*boxcar(311.,391.,391.,476.,p.x)*(1.-neck);
 p.xy-=vec2(391,215);
 p.xz=turn(carriage.x)*p.xz;
 p.xy=turn(placement.w)*p.xy*placement.z*(1190./(1190.-p.z));
 if(actor==0)p.x=-p.x;
 p.xy+=placement.xy;
 p.z=clamp(.61-float(actor)*.12-p.z*.0019,.02,.99);
 return p;
}
#endif
vec3 arrange(vec3 p,int bone){
#ifdef THREE_SUNS
 if(mode==0)return leapPose(p,bone);
#endif
 float j=t-born(), k=flight();
 bool looped=mode==1;
 float u=smoothstep(.04,actor==0?2.66:actor==1?3.24:3.9,j);
 float sweep=sin(u*PI);
 float floatPhase=sin(j*1.66+float(actor)*1.33);
 float live=looped?.0:1.;
 // Curved spine and graduated neck turn. The mesh and its loose silk share this deformation.
 float neck=1.-smoothstep(91.,177.,p.y);
 float angle=actor==0?.156-.21*sweep:actor==1?-.115+.146*sweep:.065+.195*sweep;
 p.xy=vec2(301,132)+turn((angle+.024*floatPhase)*neck*live)*(p.xy-vec2(301,132));
 if(actor==0)p.xy=mix(p.xy,vec2(302,69)+(p.xy-vec2(302,69))*.79,neck*smoothstep(301.,357.,p.x));
 if(actor==1)p.xy=mix(p.xy,vec2(299,65)+(p.xy-vec2(299,65))*vec2(.85,.97),neck*smoothstep(302.,364.,p.x));
 if(bone!=0){
  bool front=bone<3;
  vec2 joint=front?vec2(306,199):vec2(477,244);
  vec2 elbow=bone==1?vec2(199,223):bone==2?vec2(190,176):bone==3?vec2(590,306):vec2(555,328);
  vec4 arm=actor==0?vec4(-.41,.16,.145,.335):actor==1?vec4(-.72,-.43,-.35,-.16):vec4(-.04,.14,-.065,-.029);
  vec4 knee=actor==0?vec4(-.4,-.62,.75,.32):actor==1?vec4(-.64,.3,.06,.49):vec4(-.19,-.17,-.09,.11);
  vec4 arc=vec4(.41,-.47,.46,-.57);
  float a=arm[bone-1]+arc[bone-1]*(.071*floatPhase+sweep*.86)+(.67-u)*.19;
  float bend=knee[bone-1]+arc[bone-1]*(.13*floatPhase+.65*sweep);
  float lower=smoothstep(-7.,16.,dot(p.xy-elbow,normalize(elbow-joint))+.58*(p.y-elbow.y));
  float rootWeight=smoothstep(24.,front?76.:83.,length(p.xy-joint));
  if(looped){a=.012*cos(clockS);bend=.015*sin(clockS);}
  p.xy=elbow+turn(bend*lower)*(p.xy-elbow);
  p.xy=joint+turn(a*rootWeight)*(p.xy-joint);
 }
 p.xy-=vec2(391,215);
 float yaw=looped?.03*sin(clockS):(.14*floatPhase+.24*sweep)*(1.-.93*k)+(actor==0?.17:actor==1?-.29:0.);
 p.xz=turn(yaw)*p.xz;
 float tilt=looped?.003*sin(clockS):(actor==0?.25-.38*u:actor==1?.28-.54*u:.14-.118*u)+.11*sin(2.*PI*u)+.012*floatPhase;
 vec3 off=pose();
 p.xy=turn(tilt)*p.xy*off.z*(1190./(1190.-p.z));
 if(actor==0)p.x=-p.x;
 p.xy+=off.xy;
 p.z=clamp(.61-float(actor)*.12-p.z*.0019,.02,.99);
 return p;
}
float crackle(vec2 p){
 return .45*noise(p*2.5)+.38*noise(p*1.15)+.17*noise(p*.45);
}
float lace(float a,float width){
 float aa=max(.03,fwidth(a));
 float val=1.-smoothstep(max(0.,width-aa*.34),width+aa*.46,abs(fract(a)-.5));
 return mix(val,width*2.,smoothstep(.38,1.,aa));
}
