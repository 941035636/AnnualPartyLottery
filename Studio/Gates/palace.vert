in vec3 position,normal;
in vec4 attr;
out vec3 local,N;out vec2 px;
flat out float gate,part,mat;
void main(){
 mat=attr.x;part=attr.y;gate=attr.z;
 vec4 fr=frame(gate);
 vec3 p=position;
 local=p;N=normal;
 if(abs(part)==1.){
   float angle=part*(hinge(gate)*1.96 + .017*boxcar(11.41,11.99,12.,12.4,t));
   vec2 hingePoint=vec2(part*150.,0.);
   p.xz=hingePoint+turn(angle)*(p.xz-hingePoint);
   N.xz=turn(angle)*N.xz;
 }
 if(part==2.)p.y=332.+(p.y-332.)*mix(1.,fr.z/fr.w,.63);
 if(part==3.){
   // Keep the hanging seals circular. The top of the suspension stays fixed.
   if(p.y>=195.)p.y=252.+(p.y-252.)*(fr.z/fr.w);
   p.y+=16.*(1.-smoothstep(.47,1.78,t-cue(gate)));
   p.x+=1.1*sin(tempo()*1.32+gate);
 }
 float depth=1.-p.z/1990.;
 float perspective=mix(.135,.062,dolly())*(fr.x-960.);
 px=fr.xy+(p.xy*fr.zw-vec2(-perspective,540.-fr.y))/depth+vec2(-perspective,540.-fr.y);
 px.y-=(1.-dolly())*(gate-2.)*p.x*.034*(1.-(p.y/800.));
 gl_Position=vec4(px/RES*2.-1.,.5-p.z/600.,1.);
}
