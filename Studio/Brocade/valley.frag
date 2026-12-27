// Four plates use this same sky. The blue and ochre rocks share the scroll's relief.
uniform sampler2D pattern;
uniform bool guide;
void main(){
 vec2 p=uv*RES,q=uv*page;
 float x=abs(p.x-960.),y=p.y,side=x/960.;
 float fiber=.6*h21(floor(p*2.))+.4*noise(p*.48);
 float ink=fbn(.0038*p+.16*fiber);
 float bolt=sin(ink*5.+p.y*.014+p.x*.006);
 float cloth=.62*ink+.11*bolt+.27*fiber;
 float head=gaus(length((p-vec2(960,67))/vec2(621,216)));
 float stage=gaus((y-496.)/340.);
 float dusk=gaus(length((p-vec2(955,845))/vec2(689,233)));
 vec3 c=vec3(.131,.009,.023)+vec3(.103,.015,.012)*cloth;
 c+=vec3(.363,.032,.005)*head*(.74+.41*cloth);
 c+=vec3(.107,.014,.003)*dusk+vec3(.058,.005,.005)*stage*(1.-side*.86);
 float r=length((p-vec2(960.,127.))*vec2(.48,1.));
 float angle=atan(y-127.,p.x-960.);
 float sun=gaus((r-85.)/120.);
 c+=vec3(.082,.011,.006)*sun;
 c+=gilt*.024*sun*pow(.5+.5*cos(angle*109.),7.)*smoothstep(58.,153.,r);
 // Tone-on-tone lozenges in the silk towards the two upper selvedges.
 vec2 fret=abs(fract((p-vec2(0.,12.))/vec2(48.,40.))-.5);
 float weave=gaus((fret.x+fret.y-.49)/.029)+.44*gaus((fret.x+fret.y-.32)/.032);
 c+=vec3(.038,.008,.003)*weave*smoothstep(490.,885.,x)*(1.-smoothstep(80.,405.,y));
 // Pleats fade before the outermost name lanes.
 float hem=960.-x-242.*exp(-y*.0085);
 float edge=1.-smoothstep(5.,172.,hem);
 float fold=sin(.047*hem+.27*sin(y*.019)+.64*cos(.015*hem));
 float lobe=.5+.5*fold;
 c+=vec3(.342,.028,.008)*edge*(.31+.69*lobe*lobe)*(1.-smoothstep(100.,485.,y));
 c+=vec3(.145,.011,.008)*gaus((y-115.)/154.)*(.3+.7*side)*cloth;
 float arc=y-16.-.00028*sq(820.-x)+.24*(820.-x);
 c+=gilt*edge*.095*(.86*gaus(arc/1.5)+gaus((arc+9.)/.85));
 if(y<315.){
   float clouds=texture(pattern,vec2(uv.x,y/315.)).r;
   float depth=.60+.29*sin(.02*y+.008*x)+.20*ink;
   c+=mix(bronze,gilt,depth)*clouds*(.20+.36*depth)*(1.-smoothstep(201.,272.,y));
 }
 float sky=1.,tracer=0.;
 if(y>578.){
   float vapor=fbn(p*vec2(.004,.044)+ink);
   float air=gaus((y-934.+146.*pow(side,2.)+13.*sin(.009*p.x)+34.*(vapor-.55))/88.);
   c+=vec3(.135,.038,.009)*air*(vapor+.29);
   // Recede in three pairs of foothills, losing their highlights towards the text.
   for(int j=0;j<3;j++){
     vec4 bed=strata(q.x,mod(float(j)*3.+2.,7.));
     float v=y-829.-float(j)*39.-76.*(1.-side)+(397.-bed.x)*(3.4-float(j)*.42);
     float mist=.3+.46*vapor;
     c=mix(c,vec3(.39,.069,.049)*(.74+.87*ink+.12*bed.y),smoothstep(-2.,2.,v)*mist*.44);
     c+=vec3(.101,.047,.016)*gaus(v/1.3)*mist;
   }
   for(int i=0;i<8;i++){
      float f=float(i);
      vec4 bed=strata(q.x,f);
      bed.x+=19.+24.*gaus((x-22.)/385.)-10.*pow(side,4.);
      bed.x+=(bed.x-440.)*.21*(.83+.17*side);
      float z=q.y-bed.x;
      if(z< -1.)continue;
      vec3 rock=silkRock(bed,q,i,fiber,.76,.09);
      float layer=smoothstep(-.35,.51,z);
      float hold=mix(.57,1.,smoothstep(795.,957.,y));
      float bank=gaus((z-7.-vapor*10.)/12.);
      if(i<2)rock=rock*vec3(.99,.69,.57)+vec3(.096,-.012,.003);
      if(i>=2&&i<=5)rock*=vec3(.94,1.,.99);
      if(i==7)rock=rock*vec3(1.22,.59,.87);
      c=mix(c,rock,hold*layer);
      tracer=mix(tracer,.78*gaus(z/.89)+.17*gaus(z/3.6)+.099*bank,layer);
      sky=mix(sky,i<2?.48:.02,layer);
   }
   // Long, sparsely woven filaments. Leave a saddle under the host's action.
   for(int j=0;j<3;j++){
      float f=float(j);
      float crest=1043.-134.*pow(side,3.)+17.*sin(.009*p.x+.52*f)+18.*sin(.0051*p.x-.74*f);
      float v=y-crest-(f-1.)*(22.+14.*cos(.011*p.x));
      float lum=.48+.42*sin(.011*p.x+3.*f)+.21*ink;
      float braid=lace(.29*v+.31*sin(.024*p.x),.057);
      float filaments=gaus(v/16.)*(.052+.29*braid)+.18*gaus(v/3.)+.72*gaus(v/.78)+.35*gaus((v-4.)/.63);
      c+=mix(vec3(.76,.173,.024),gilt,lum)*filaments*(.28+.85*lum);
      tracer+=filaments*.82;
      float grit=h21(floor(p*.93+f));
      c+=flare*pow(grit,81.)*gaus(v/38.)*(.20+lum)*fiber*2.3;
   }
 }
 c*=.974+.052*fiber;
 frag=vec4(guide?vec3(sky,tracer,0.):c,1.);
}
