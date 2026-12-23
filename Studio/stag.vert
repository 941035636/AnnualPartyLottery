in vec3 pos,axis,uvr;
in vec2 style;
out vec3 norm, st, local;
flat out int kind;
void main(){
 norm=axis; st=uvr;kind=int(style.x+.1);local=pos;
 vec3 wp=arrange(pos,int(style.y+.1));
 gl_Position=vec4(2.*wp.xy/page-1.,wp.z,1.);
}
