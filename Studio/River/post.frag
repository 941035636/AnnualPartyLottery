uniform float exposure;uniform sampler2D image;in vec2 uv;out vec4 frag;
void main(){
 vec2 p=uv*RES;
 vec4 pixel=textureLod(image,uv,0.);
 vec3 c=pixel.rgb;
 float dist=pixel.a;
 float fringe=textureLod(image,uv-vec2(.00019,.00121),0.).a;
 float arc=textureLod(image,uv-vec2(.00012,.005),1.).a;
 float gold=smoothstep(.71,2.94,fringe-dist)+smoothstep(1.9,4.88,arc-dist)*.175;
 float ore=noise(p*.082);
 c+=smoothstep(1.38,3.28,t)*(1.-smoothstep(10.98,11.38,t))*gold*champagne*(.24+.48*ore)*(1.-smoothstep(39.,128.,dist));
 vec3 haze=vec3(0.);
 for(int i=2;i<=6;i++){
  vec3 glow=textureLod(image,uv,float(i)).rgb;
  haze+=max(vec3(0.),glow-vec3(.73,.48,.27))*.092;
 }
 c+=haze;
 c*=1.06-.21*dot(uv-.5,uv-.5)*2.2;
 c=mix(c,vec3(.897)+.102*(1.-exp(-max(vec3(0.),c-.897)*10.)),step(vec3(.897),c));
 c+=(h21(floor(p))-.5)*.011;
 frag=vec4(c,1.)*exposure;
}
