in float s,light;
out vec4 frag;
void main(){
 frag=vec4(mix(brass,cream,.41)*light*gaus(1.9*s),0.);
}
