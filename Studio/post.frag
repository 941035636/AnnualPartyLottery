uniform sampler2D image;in vec2 uv;out vec4 frag;
void main(){
 vec3 c=textureLod(image,uv,0.).rgb;
 vec3 haze=vec3(0.);
 for(int j=0;j<5;j++){
  vec3 sampleC=textureLod(image,uv,float(j+2)).rgb;
  haze+=max(sampleC-vec3(.84,.54,.28),0.)*.064;
 }
 c+=haze;
 c=mix(c,vec3(.9)+.099*(1.-exp(-max(vec3(0.),c-.90)*10.)),step(vec3(.90),c));
 c+=(h21(floor(uv*RES))-.5)*.009;
 frag=vec4(c,1.);
}
