in vec2 vertex;
out vec2 offset;
flat out int index;
void main(){
 index=gl_InstanceID;
 vec2 p=star(index,phase(index));
 offset=vertex*vec2(232.,290.);
 gl_Position=vec4((p+offset)*2./RES-1.,0.,1.);
}
