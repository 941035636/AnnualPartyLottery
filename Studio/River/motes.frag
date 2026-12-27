in vec3 tint;in vec2 coord;flat in float flakeType;out vec4 frag;
void main(){
 vec2 p=abs(coord);
 float r=length(p);
 float a=gaus(r*2.77);
 if(flakeType==1.)a=gaus(r*7.66)+.59*(gaus(p.x*22.)*gaus(p.y*1.82)+gaus(p.y*29.)*gaus(p.x*2.19))+.15*gaus(r*2.4);
 if(flakeType==2.)a=1.-smoothstep(.58,1.,r);
 frag=vec4(tint*a,0.);
}
