in vec3 pos,norm,strata;
out vec3 w,n,rock;
void main(){
 w=pos;n=norm;rock=strata;gl_Position=project(w);
}
