// The matching landscape is painted by the same functions as FirstSunrise.
uniform sampler2D embroidery;
void main(){
 vec2 p=uv*RES;
 float y=p.y,x=abs(p.x-960.);
 float gather=smoothstep(.16,1.65,t);
 vec2 paper=(p-vec2(960.,811.))*(1.+gather*.064)+vec2(960.,811.);
 float fiber=noise(p*.37)*.53+h21(floor(p))*.47;
 vec2 q=uv*page;
 float ink=fbn(q*.005+fiber*.025);
 float wind=sin(clockS);
 float wave=sin(.017*q.x-.014*q.y+ink*4.+.34*wind);
 vec3 c=mix(vec3(.122,.004,.012),vec3(.543,.024,.024),sat(.21+.55*ink+.14*wave+.22*uv.y));
 c+=vec3(.154,.024,.009)*gaus(length((q-vec2(48,0))/vec2(273,168)));
 c+=vec3(.079,.012,.01)*gaus(length((q-vec2(380,245))/vec2(348,144)));
 c*=.84+.28*fiber;
 float mist=fbn(vec2(.009*q.x+.23*wind,.118*q.y+2.*ink));
 if(t<3.15){
   c=sunDisc(c,paper,vec2(179,863),69.,1.-gather*.8,fiber,mist);
   c=sunDisc(c,paper,vec2(1679,786),149.,1.-gather*.86,fiber,mist);
 }
 float unroll=smoothstep(1.42,3.29,t);
 float edge=x-1004.*unroll;
 float inside=(1.-smoothstep(-6.,3.,edge))*smoothstep(1.39,1.57,t);
 vec3 die=texture(embroidery,uv).rgb;
 float d=length((p-vec2(960.,337.)));
 float base=gaus(length((p-vec2(960.,358.))/vec2(843.,578.)));
 vec3 cinnabar=vec3(.153,.007,.019)+vec3(.28,.012,.012)*base;
 cinnabar+=vec3(.115,.017,.001)*(.6*ink+.28*wave+.5*gaus((y-155.)/154.));
 cinnabar*=1.-.24*gaus((y-788.)/112.);
 cinnabar*=.90+.19*fiber;
 // Receding, embroidered drapery at both edges.
 float hem=960.-x-173.*exp(-y*.0044)-54.*exp(-(1080.-y)*.0046);
 float pleat=.051*hem+.9*sin(hem*.024+y*.007)+.46*cos(clockS+.006*y);
 float lobe=.15+.85*sq(.5+.5*sin(pleat));
 vec3 satin=mix(vec3(.16,.003,.012),vec3(.75,.032,.034),lobe);
 satin+=vec3(.176,.028,.01)*pow(lobe,7.);
 satin*=.81+.29*fiber;
 cinnabar=mix(cinnabar,satin,.88*(1.-smoothstep(4.,106.,hem)));
 cinnabar+=gilt*(.71*gaus((hem+9.)/1.1)+.32*gaus((hem+15.)/.93)+.13*gaus((hem+10.)/9.));
 // A lacquer sun with gilt rays, centered behind the calligraphy.
 float sun=smoothstep(3.44,4.55,t);
 float rise=d+(1.-sun)*32.;
 float a=atan(y-337.,p.x-960.);
 float hot=.45+.35*cos(clockS*2.+a*3.)+.12*wave;
 float rays=.38+.56*pow(.5+.5*cos(a*162.),6.);
 float shadow=boxcar(197.,209.,371.,432.,y);
 cinnabar+=vec3(.29,.048,.012)*sun*(.48*gaus(rise/235.)+.54*gaus((rise-129.)/87.)+.39*(1.-smoothstep(145.,146.,rise)));
 cinnabar+=gilt*sun*shadow*(.34+.5*hot)*(.58*gaus((rise-146.)/.95)+.22*gaus((rise-155.)/.95)
    +.34*rays*exp(-abs(rise-153.)*.029)+.05*gaus((rise-146.)/24.));
 // Silk lines taper out from below the rams; quiet gaps keep the names readable.
 float dist=abs(x-450.);
 for(int j=0;j<2;j++){
   float f=float(j);
   float v=y-400.+.00079*sq(x-438.)+34.*sin(x*.011+f*.55-.4*wind)+f*28.;
   float tail=boxcar(261.,456.,824.,991.,x);
   float flow=.5+.5*cos(.016*x+3.*f+.12*v-clockS*2.);
   float band=gaus(v/16.)*(.078+.19*lace(v*.23,.037));
   cinnabar+=gilt*tail*(band+.52*gaus(v/.93)+.18*gaus(v/4.))*(.26+.93*flow)*sun;
 }
 float streak=gaus((x-728.*smoothstep(2.92,4.56,t))/125.);
 float glint=.5+.5*cos(clockS*2.+p.x*.009+y*.019);
 float field=smoothstep(2.88,3.85,t)*die.x*(.7+.2*glint+streak*.7);
 float entry=y<409.?3.8:y<610.?4.85:5.82;
 field+=die.y*smoothstep(entry,entry+.66,t)*(.74+.26*glint);
 float contract=gaus((x-421.-115.*cos(clockS))/166.);
 cinnabar+=mix(bronze,gilt,.63*glint+.34)*die.z*(.54+.29*contract);
 cinnabar+=mix(gilt,flare,.4*glint)*field;
 c=mix(c,cinnabar,inside);
 // Mountain foothills. Keep the original skyline at first and settle it beneath the roll.
 if(y>674.){
  float drape=(.4*gather+.6*unroll);
  for(int i=0;i<8;i++){
   vec4 bed=strata(q.x,float(i));
   bed.x+=drape*(17.+18.*gaus((q.x-222.)/124.)+17.*gaus((x-747.)/135.)-18.*pow(x/960.,6.));
   float z=q.y-bed.r;
   if(z< -1.)continue;
   vec3 stone=silkRock(bed,q,i,fiber,movement(),0.);
   c=mix(c,stone,smoothstep(-.41,.37,z));
  }
  float v=y-1041.+113.*pow(x/960.,4.)+17.*sin(p.x*.009+.42*wind);
  float glow=.6+.4*cos(p.x*.008+clockS*2.+.086*v);
  c+=gilt*unroll*(.08*gaus(v/18.)+.92*gaus(v/1.27)+.34*gaus((v-6.)/.91)+.19*gaus(v/8.)*lace(.42*v,.082))*(.45+.77*glow);
 }
 float rods=boxcar(1.11,1.48,3.15,3.31,t);
 float bar=abs(edge);
 vec3 bevel=mix(bronze,flare,.5+.5*cos(edge*.42-1.02));
 c+=gilt*(.4*gaus(edge/51.)+.2*gaus(edge/16.))*rods;
 c=mix(c,bevel*(.87+.17*fiber),rods*(1.-smoothstep(8.,9.,bar)));
 c+=flare*rods*(.85*gaus((bar-11.)/.8)+.91*gaus((y-487.+.36*edge)/72.)*gaus(edge/39.));
 c*=1.-.16*sq(length(uv-.5)*1.44);
 frag=vec4(c,1.);
}
