uniform sampler2D silkLamp;
in vec2 offset;
flat in int index;
out vec4 frag;
void main(){
 float u=phase(index),age=t-chime(index);
 float appear=smoothstep(-.24,-.045,age);
 if(appear<.001)discard;
 float j=float(index);
 float rise=smoothstep(-.23,.56,age);
 float size=mix((.54+.053*j)*(.29+.71*rise),.9,u);
 float swing=sin(age*4.2+2.87*j);
 float breeze=1.-smoothstep(.39,.98,u);
 vec2 p=turn(breeze*(.077*swing+.041*sin(age*1.73-j)))*offset/size;
 p.x-=max(0.,p.y-78.)*breeze*(.15*sin(age*5.1+j*2.87-.8)-.07*swing);
 vec2 st=(p+vec2(128.,120.))/vec2(256.,320.);
 vec4 art=texture(silkLamp,st);
 float flame=lit(index);
 float strike=gaus((age-.093)/.175);
 float heat=flame*(.96+breeze*(.04*sin(age*4.17+j*2.4)+.42*strike));
 vec3 c=art.rgb*mix(vec3(.55,.38,.36),vec3(.99,.97,.94),heat);
 float radius=length(p*vec2(.91,1.));
 c+=vec3(.115,.184,.054)*heat*gaus(radius/54.)*breeze;
 vec3 halo=vec3(.91,.307,.059)*(.19*gaus(radius/109.)+.33*gaus(radius/67.))*heat;
 halo*=1.-smoothstep(139.,192.,radius);
 frag=vec4(c*art.a+halo*(1.-art.a),art.a)*appear;
}
