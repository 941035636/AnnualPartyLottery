in vec3 rgb; in float fall;
out vec4 frag;
void main(){frag=vec4(rgb*gaus(fall*1.6),1.);}
