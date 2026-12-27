in vec3 ink;in float across;out vec4 frag;
void main(){frag=vec4(ink*gaus(across*2.13),0.);}
