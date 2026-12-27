in vec3 hue;in float across;out vec4 frag;
void main(){frag=vec4(hue*gaus(across*1.95),0.);}
