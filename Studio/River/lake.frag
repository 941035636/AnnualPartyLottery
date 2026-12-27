in vec2 uv;out vec4 frag;
// Far shoreline on a silk ground. The light is reflected through horizontal folds of the lake.
vec3 ridges(vec2 p,float fog){
 float x=p.x,y=p.y;
 float span=abs(x-960.)/960.;
 float cloud=mist(vec2(x*.00181+cos(clockS)*.063,y*.0085+sin(clockS)*.074));
 vec3 sky=mix(vec3(.012,.038,.082),vec3(.067,.192,.22),.35*cloud+.52*gaus((y-447.)/304.));
 float dawn=gaus((y-424.)/94.)*.46+.37*span*span;
 sky+=mix(vec3(.28,.062,.031),vec3(.58,.187,.081),cloud)*dawn;
 sky+=vec3(.034,.11,.126)*cloud*gaus((y-247.)/151.);
 for(int j=0;j<5;j++){
    float layer=float(j);
    float sx=x+.0;
    float d=noise(vec2(sx*.00354+layer*9.76,1.3))*.51+mist(vec2(sx*.0096,layer*7.31))*.49;
    float shoulder=pow(span,1.86)*(.45+.55*d);
    float h=404.+layer*28.-(119.-13.*layer)*d-shoulder*(456.-44.*layer);
    float edge=y-h;
    float tilt=sin(.017*sx+layer*.86)*.25;
    float misted=gaus((edge-114.)/59.)*(.26+.74*cloud);
    vec3 stone=mix(vec3(.15,.146,.172),vec3(.005,.089,.116),layer*.234);
    float face=fbn(vec2(sx*.053+tilt*edge*.082+layer*7.,edge*.013));
    stone*=.71+.38*face+.19*tilt;
    stone+=vec3(.051,.14,.12)*pow(face,2.1)*gaus(edge/121.);
    stone+=vec3(.089,.17,.186)*misted;
    float bright=gaus(edge/1.26)+.22*gaus(edge/4.29)+.071*gaus(edge/12.);
    stone+=champagne*bright*(.32+.76*cloud)*(.44+.55*span);
    stone+=champagne*.085*gaus(edge/17.)*pow(wave(edge*1.3+.5*face),3.);
    sky=mix(sky,stone,smoothstep(-.4,1.5,edge)*(.72+.061*layer));
 }
 return sky;
}
vec3 brocade(vec2 p,float side,float h){
 float u=p.x/960.;
 float roll=.29*sin(clockS)+.14*sin(clockS*2.+2.*side);
 float cord=sin(.012*p.x+side*.81+roll)+.44*sin(p.x*.024+1.+.16*cos(clockS));
 float peak=sin(p.x*.008-.38+side*2.11+.16*cos(clockS-.66));
 float height=986.+125.*u-136.*exp(-3.1*u)+peak*51.+33.*cord+.41*h;
 float width=123.+.035*p.x+44.*peak;
 float r=(p.y-height)/width;
 if(abs(r)>1.)return vec3(0.);
 float glint=sq(wave(7.*u-2.*clockS+2.*side+r));
 float pinch=1.-smoothstep(.44,.92,u);
 float silk=pow(wave(11.*r+4.*peak+cord*1.3),2.);
 float gold=wave(r*132.+peak*2.+roll+.88*sin(r*11.+cord));
 vec3 cloth=vec3(.382,.009,.014)*(.27+silk*1.13)*gaus((r+.17)/.48);
 cloth+=vec3(.57,.063,.015)*gaus((r+.36)/.052)*(.64+.36*glint);
 cloth+=champagne*(.062+.23*glint)*pow(gold,4.)*gaus((r+.074)/.61);
 cloth+=champagne*gaus((r+.55)*48.)*(.37+.84*glint);
 cloth+=bronze*.68*gaus((r+.38+.16*peak)*87.);
 cloth+=champagne*.42*gaus((r-.48*peak-.042*cord)*68.);
 cloth+=vec3(.209,.021,.0)*gaus((r+.14)*5.)*(.43+glint);
 cloth+=vec3(.189,.28,.223)*gaus((r-.46)*2.)*pow(gold,4.)*.69;
 return cloth*pinch*(1.-smoothstep(.86,1.,abs(r)));
}
void main(){
 vec2 p=uv*RES;
 float x=p.x,y=p.y;
 float side=abs(x-960.)/960.;
 float y0=529.;
 float drift=sin(clockS)+.5*cos(2.*clockS);
 float delta=max(0.,y-y0);
 float wavelet=noise(vec2(.03*x+.12*drift,.284*y+.87*cos(clockS)));
 float ripples=fbn(vec2(x*.013+.24*sin(clockS),y*.42+.97*cos(clockS)));
 float gloss=gaus(delta/174.);
 vec2 reflected=vec2(x+delta*.056*(wavelet-.5),y0-delta*.81+18.*(ripples-.5));
 vec3 body=ridges(y>y0?reflected:p,ripples);
 float fog=mist(p*vec2(.0031,.026)+.14*vec2(sin(clockS),cos(clockS)));
 if(y>y0){
    body=mix(vec3(.003,.034,.055),body,.22+.39*gloss+.17*ripples);
    body+=vec3(.023,.084,.095)*wavelet*.613;
    body+=champagne*.053*pow(wave(y*2.09+4.*fog+drift),5.)*gloss;
 }
 float ray=wave(x*.0046+.57*sin(clockS));
 body+=champagne*(.039*gaus((y-y0)/1.5)+.073*gaus((y-y0)/29.))*ray*(.55+ripples);
 body+=vec3(.089,.138,.162)*fog*gaus((y-y0)/54.);
 // Quiet center for the two rows of live typography.
 body*=1.-.62*gaus((y-396.)/94.)*(1.-.93*pow(side,6.));
 body*=1.-.49*gaus((y-695.)/132.)*(1.-.96*pow(side,6.));
 body*=1.-.42*gaus((x-960.)/464.)*gaus(y/270.);
 body+=vec3(.197,.053,.025)*gaus((x-960.)/338.)*gaus((y-115.)/141.);
 if(y>580.)body+=brocade(vec2(min(x,1920.-x),y),step(960.,x),12.*drift);
 float edge=(.36+.64*fog);
 for(int k=0;k<8;k++){
    vec2 o=p-destination(k);
    float blink=wave(clockS+float(k)*1.97);
    body+=champagne*(.15+.19*blink)*gaus(length(o/vec2(112.,1.31)));
    body+=vec3(.653,.373,.131)*gaus(length(o/vec2(168.,48.)))*(.093+.153*edge);
    float v=abs(o.x)-112.;
    body+=champagne*.52*gaus((abs(v)+abs(o.y)-2.)/1.8);
 }
 float alpha=hold>0?1.:smoothstep(.02,.89,(t-10.94)*1.15-.167*(1.-uv.y)+.14*(fog-.5));
 frag=vec4(body,alpha);
}
