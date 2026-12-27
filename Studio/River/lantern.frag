// Silk palace lantern worked in stage points. Straight alpha is kept so that
// the flight and the live, saved-name reveal can use exactly the same silk.
in vec2 uv;
out vec4 frag;
vec4 paint=vec4(0.);
const vec3 deep=vec3(.39,.024,.019);
const vec3 ruby=vec3(.95,.069,.033);
const vec3 gilt=vec3(1.,.72,.28);

float fill(float d){return 1.-smoothstep(-.34,.34,d);}
float edge(float d,float w){return fill(abs(d)-w);}
void lay(vec3 col,float opacity){
 float a=clamp(opacity,0.,1.);
 paint=vec4(col*a+paint.rgb*(1.-a),a+paint.a*(1.-a));
}
vec3 metal(float h,float light){
 float gleam=.36+.32*cos(1.67*h)+.27*light+.19*cos(2.3*h);
 return mix(vec3(.68,.265,.039),vec3(1.22,.90,.38),sat(gleam))+white*.44*pow(sat(gleam),6.);
}
void tassel(vec2 p,float w,float span){
 float h=p.y/span;
 if(h<-.36||h>1.14||abs(p.x)>w*1.64)return;
 float x=(p.x-.058*p.y*sin(h*3.7))/(w*(.62+.48*h));
 float str=sin(31.*x+.73*sin(14.*x)+2.*h);
 float mask=fill((abs(x)-1.)*w)*fill(-p.y)*fill(p.y-span+.87*str+2.*x*x);
 vec3 yarn=mix(deep,ruby,.56+.24*str+.39*cos(x*4.+h));
 yarn+=vec3(.18,.059,.005)*sq(sin(22.*x+3.*h));
 yarn+=honey*.74*smoothstep(.87,1.,sin(13.*x+h))*smoothstep(.35,.9,h);
 lay(yarn,mask);
 lay(metal(p.y,.55+.45*sin(.74*p.x)),mask*max(edge(p.y-4.,2.),edge(p.y-8.,.6)));
}
void pearl(vec2 p,float r,vec3 ink){
 vec2 q=p/r;
 float l=length(q);
 float f=gaus(length(q+vec2(.36,.4))*3.8);
 lay(ink*(.78+.35*sqrt(sat(1.-l*l))+.12*sin(4.*q.x))+white*(f*.73+.5*gaus((l-.86)*12.)),fill((l-1.)*r));
}
void main(){
 vec2 p=uv*vec2(256.,320.)-vec2(128.,120.);
 float x=p.x,y=p.y,X=abs(x);
 float grain=h21(floor(p*3.));
 float glint=.5+.5*sin(x*.29);
 // Braided handle, knot and two short chains at the outer ring.
 float hook=length((p+vec2(0,87))*vec2(1.,.87))-13.;
 lay(deep,edge(hook,2.4));
 lay(metal(hook,glint),edge(hook,1.43));
 lay(gilt,edge(X,1.17)*edge(y+78.,7.));
 for(int i=0;i<2;i++){
    float side=i==0?-1.:1.;
    vec2 tail=vec2(x*side-53.,y-36.);
    tail.x-=2.*sin(tail.y*.062);
    lay(gilt,edge(tail.x,.73)*edge(tail.y-19.,22.));
    pearl(tail-vec2(0,28),3.1,gilt);
    pearl(tail-vec2(0,35),4.15,ruby);
    tassel(tail-vec2(0,38),4.4,29.);
 }
 lay(gilt,edge(x,1.11)*edge(y-93.,24.));
 float knot=abs(x)+abs(y-94.);
 lay(deep,fill(knot-10.));
 lay(metal(knot,glint),edge(knot-9.,1.47));
 lay(gilt,edge(knot-3.,1.28));
 pearl(p-vec2(0,109.),4.5,gilt);
 tassel(p-vec2(0,113),10.7,53.);
 pearl(p-vec2(0,113.),5.,ruby);
 // Rounded red gauze, on a lathed bamboo cage. Longitude compresses at
 // the silhouette; embroidered bands dip across the front of the volume.
 float v=y/67.;
 float radius=86.*sqrt(sat(1.-pow(abs(v),2.34)));
 float theta=asin(clamp(x/max(.01,radius),-.999,.999));
 float u=theta*16.;
 float belly=.5+.5*cos(u);
 float border=X-radius+1.7*(1.-belly);
 float silk=fill(border)*fill(abs(y)-61.);
 float bright=sqrt(sat(1.-sq(x/87.)-.61*v*v));
 float weave=.026*sin(x*3.1)+.023*cos(y*3.24)+.025*grain;
 float hot=gaus((y+1.4)/37.)*gaus(x/67.);
 vec3 fabric=mix(vec3(.39,.011,.025),vec3(1.,.047,.006),sat(.12+.85*bright+.14*belly));
 fabric+=vec3(.19,.217,.021)*hot+vec3(.024,.32,.08)*pow(hot,4.);
 fabric+=vec3(.125,.052,.022)*gaus((x+49.+v*9.)/11.);
 fabric*=.85+.15*belly+weave;
 float rib=abs(fract(u/TAU)-.5)*min(31.,radius*.38*cos(theta));
 fabric*=1.-.23*gaus(rib/1.76);
 fabric+=vec3(.47,.30,.074)*gaus(rib/.64)*(.4+.6*bright);
 float band=abs(y-3.6*cos(theta))-(46.+4.*cos(theta)-1.7*belly);
 float festoon=band+8.2*belly;
 vec3 trim=metal(y+theta*.85,glint);
 fabric=mix(fabric,trim,max(edge(band,1.16),edge(band-3.7,.49)));
 fabric=mix(fabric,gilt,.83*edge(festoon+4.4,.67));
 fabric+=honey*.92*gaus((festoon+8.)/1.65)*pow(belly,46.);
 fabric+=gilt*.67*gaus(border/1.06);
 lay(fabric,silk);
 // Paper-cut plum blossom within a double circular filigree. No characters
 // are baked here, in particular no guesses about a winner's identity.
 vec2 q=vec2(theta*85.,y-2.);
 float a=atan(q.y,q.x)+PI*.5;
 float r=length(q);
 float floral=cos(5.*a);
 float disk=r-26.;
 lay(vec3(.73,.034,.006),.73*fill(disk));
 lay(white,edge(disk,1.05));
 lay(gilt,edge(disk+3.,.58));
 float petal=r-(14.6+4.65*floral);
 lay(honey,fill(petal)*.49);
 lay(vec3(1.,.94,.62),edge(petal,1.19));
 lay(white,.94*edge(r-4.,1.03));
 lay(gilt,fill(r-1.8));
 lay(white,.91*pow(sat(.5+.5*floral),8.)*edge(r-10.,1.44));
 lay(gilt,.79*pow(sat(.5-.5*floral),33.)*edge(r-17.,2.));
 // Two embossed brass galleries and their repeating open-work diamonds.
 for(int k=0;k<2;k++){
    float s=k==0?-1.:1.;
    float end=s*y-60.;
    float z=end-s*3.8*sqrt(sat(1.-sq(x/42.)));
    float w=37.8-3.4*smoothstep(0.,13.,z);
    float cap=fill(X-w)*fill(-z-1.5)*fill(z-15.);
    float grid=abs(fract(asin(clamp(x/w,-.99,.99))*3.2)-.5)*14.8+abs(z-6.7);
    vec3 cinnabar=mix(deep,ruby,.36+.28*glint);
    lay(cinnabar,cap);
    lay(gilt,edge(grid-4.,.76)*cap);
    lay(metal(z,glint),max(edge(z,2.61)*fill(X-41.),edge(z-14.,2.26)*fill(X-37.)));
    lay(gilt,edge(z-10.94,.64)*fill(X-w));
    lay(metal(z,glint),fill(X-20.)*edge(z-17.,1.38));
    pearl(vec2(x,s*y-81.),4.8,gilt);
 }
 frag=vec4(paint.rgb/max(paint.a,.0001),paint.a);
}
