in vec3 w,wavelet;
out vec4 frag;
float filament(float a,float b){
 float k=fwidth(a);
 return mix(pow(wave(a),b),.153,smoothstep(.96,5.,k));
}
void main(){
 float u=wavelet.x,s=wavelet.y;
 float d=length(eye-w);
 float r=smoothstep(.46,3.31,t);
 float flow=s-t*(4.4+2.4*smoothstep(2.,5.,t));
 float l=u+.041*sin(3.8*u+.47*s+t*1.24)+.018*cos(9.*u+.27*s+t*1.15);
 float striation=noise(vec2(l*57.+.2*sin(flow*.41+l*71.),s*.38));
 float rough=fbn(vec2(l*76.+striation,flow*1.83));
 float bar=fbn(vec2(l*13.,flow*.33));
 float drizzle=fbn(vec2(l*98.,flow*7.1));
 float glint=pow(sat(bar*.53+rough*.69+drizzle*.48-.42),5.);
 float pulse=sq(wave(3.43*l+.43*flow))*sq(wave(8.9*l-.53*flow));
 float filament1=filament(l*493.+3.2*striation+flow*.063,8.);
 float filament2=filament(l*136.+flow*.26+2.9*cos(l*4.+s*.31),6.);
 float thread=filament1*.68+filament2*.38;
 float key=.093+.47*bar+.26*rough+.29*striation+.28*thread+.076*sin(l*55.+s*.38);
 float red=l+.37*sin(.119*s-.34*t)+.173*cos(.28*s+.58*t)+.071;
 float ribbon=1.-smoothstep(.036,.128,abs(red));
 float dark=gaus((abs(red)-.102)*41.);
 vec3 color=mix(vec3(.33,.106,.021),vec3(.96,.534,.163),sat(1.69*key-.55));
 color=mix(color,vec3(1.,.857,.541),sat(1.6*key-.97+.37*thread));
 color*=.82+.49*thread+.16*pulse;
 color=mix(color,vec3(.53,.012,.015)+vec3(.394,.067,.014)*(.46+.53*thread+.34*sin(red*87.)),ribbon*.92);
 color+=champagne*(.194*thread+.262*pulse+1.52*glint+.23*dark);
 float border=abs(u);
 color+=ivory*.21*gaus((border-.936)*109.);
 color*=.79+.16*bar+.12*gaus((l+.26)*5.);
 color+=vec3(.216,.21,.164)*gaus((l-.38*cos(.293*s+.47*t))/.29);
 color*=1.-.47*smoothstep(.71,1.,border);
 float drop=smoothstep(.59,1.,border)*(.85-.38*striation);
 color=mix(color,vec3(.083,.169,.168),drop);
 float glitter=gaus((u+.56*sin(.18*s+.37*t)-.05)*4.)*pow(wave(.26*flow+17.*l),2.);
 color+=ivory*(.23*glitter+.31*glitter*thread);
 if(t>=8.18){
  for(int i=0;i<8;i++){
    vec2 offset=w.xz-buoy[i];
    float h=length(offset);
    float x=offset.x-offset.y*(eye.x-w.x)/(eye.z-w.z);
    float shimmer=gaus((x+.26*(rough-.49))/.49)*gaus(h/1.55);
    color+=vec3(.95,.225,.044)*lit(i)*(.46*gaus(h/1.08)+(.48+.93*thread)*shimmer);
  }
 }
 color=mix(color,vec3(.633,.474,.296),.53*smoothstep(48.,150.,d));
 if(t<3.64){
  float emerge=smoothstep(.5,2.39,t-.89*abs(u)-.32*wave(l*42.)-.0035*abs(s));
  color=mix(velvet(screen(w)),color,emerge);
 }
 frag=vec4(color,d);
}
