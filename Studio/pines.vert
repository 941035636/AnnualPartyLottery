in vec2 anchor, mark;
in float ink;
out vec3 shade;out float weight;
void main(){
 float f=anchor.y;
 float x=anchor.x-sampleX(0.,f);
 vec4 rock=strata(x,f);
 float scale=mix(1.,.47,cameraPull());
 vec2 p=vec2(x,rock.x)+mark*scale;
 float appear=smoothstep(.28,.91,unfurl(x,f));
 weight=appear*.89;
 for(int i=4;i<8;i++){
   if(float(i)>f)weight*=smoothstep(-.68,.35,strata(p.x,float(i)).r-p.y);
 }
 shade=mix(vec3(.026,.044,.038),vec3(.145,.211,.16),ink);
 shade+=gilt*sq(smoothstep(.42,.81,ink))*.86;
 gl_Position=vec4(2.*p/page-1.,0.,1.);
}
