in vec2 l;in vec3 tint;out vec4 frag;void main(){frag=vec4(tint*exp(-4.2*dot(l,l)),1.);}
