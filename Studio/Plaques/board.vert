in vec3 vertex,normal;
in float surface;
out vec3 world,local,N;
flat out float id,kind;
void main(){
    int i=gl_InstanceID;
    id=float(i);kind=surface;
    local=vertex;
    world=(model[i]*vec4(vertex,1.)).xyz;
    N=mat3(model[i])*normal;
    if(reflected!=0)world.y=2.*floorY-world.y;
    gl_Position=project(world);
}
