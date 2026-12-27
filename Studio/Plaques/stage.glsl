uniform mat4 model[10];
uniform float floorY;
uniform int reflected;
const vec3 brass=vec3(1.,.606,.215),cream=vec3(1.,.841,.498);
float wave(float q){return .5+.5*cos(q);}
float settle(){return smoothstep(8.94,11.29,t);}
float breath(){return sin(clockS);}
float pulse(float x){return exp(-x*x);}
float movement(){return min(t,16.5)+.5*sin(clockS);}
float focus(){return mix(345.,635.,smoothstep(5.12,7.81,t))+840.*smoothstep(6.56,9.24,t);}
vec4 project(vec3 p){
 return vec4(p.xy*1450.*2./RES,1.012*p.z-142.,p.z);
}
float gate(float id){return t-12.50-.215*mod(id,5.)-1.54*floor(id/5.);}
float fleck(vec2 q){
 return .45*noise(q)+.35*noise(q*3.42+7.)+.2*noise(q*10.12-12.);
}
vec3 metal(vec3 n,vec3 view,float angle,float patina){
 // Long, moving studio strips reflected by the rolled gold.
 vec3 r=reflect(-view,n);
 float u=.33*sin(angle*.74)+.07*cos(angle*1.6);
 float a=gaus((r.x*.59+r.y*.96+.44*r.z-u)*5.);
 float b=gaus((r.y-.52*r.x+.24*r.z+.41+.19*u)*21.);
 float c=gaus((r.x+.41*r.y-.5*r.z-u)*10.);
 float d=gaus((r.y-.22*r.x-.74+.28*u)*8.);
 float edge=1.-sat(dot(view,n));
 float glow=sat(.27-.47*n.y-.23*n.x+.22*cos(r.x*11.+angle)+patina);
 vec3 base=mix(vec3(.45,.176,.053),vec3(1.,.74,.339),glow);
 return base*(.87+.32*a)+cream*(.27*a+1.07*b+.66*c+.55*d+.19*edge)+vec3(.36,.31,.284)*(b+.68*c+.41*d);
}
