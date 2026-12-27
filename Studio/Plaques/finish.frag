uniform sampler2D image;
uniform float shutter;
in vec2 uv;
out vec4 frag;
void main(){
 vec2 p=uv*RES;
 vec4 center=textureLod(image,uv,0.);
 float blur=center.a*2.74;
 vec2 smear=vec2(0);
 if(center.a>.86 && t<8.44 && p.y>541.){
    smear=(noise(p*vec2(.03,1.57))-.5)*vec2(.003,.014);
    blur=1.6+smoothstep(811.,1061.,p.y)*1.22;
 }
 vec3 c=textureLod(image,uv+smear,blur).rgb;
 vec3 aura=vec3(0);
 for(int j=0;j<5;j++){
    vec3 halo=textureLod(image,uv,float(j+2)).rgb;
    aura+=max(halo-vec3(.82,.52,.34),vec3(0.))*.105;
 }
 c+=aura;
 float shade=1.-.16*dot(uv-.5,uv-.5);
 c*=shade;
 c=mix(c,vec3(.894)+.106*(1.-exp(-max(vec3(0.),c-.894)*9.434)),step(vec3(.894),c));
 frag=vec4(c+(h21(floor(p))-.5)*.008,1.)*shutter;
}
