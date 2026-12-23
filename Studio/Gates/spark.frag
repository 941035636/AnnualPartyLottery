in vec2 v;in vec3 hue;flat in float kind;out vec4 frag;
void main(){
 vec2 q=abs(v);float r=length(v);
 float a=.84*gaus(r/.45)+.16*gaus(r/.791);
 if(kind==1.)a=.83*(1.-smoothstep(.64,1.,q.y+q.x*.38));
 if(kind==2.)a=.63*(1.-smoothstep(.54,.89,r));
 if(kind==3.)a=gaus(r/.114)+.67*gaus(q.x/.031)*gaus(q.y/.62)+.67*gaus(q.y/.031)*gaus(q.x/.84)+.28*gaus(r/.42);
 frag=vec4(hue*a,1.);
}
