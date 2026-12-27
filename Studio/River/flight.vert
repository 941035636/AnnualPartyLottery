in vec2 grid;
out vec3 ink;
out float across;
void main(){
 int i=gl_InstanceID%8;
 float k=rnd(float(gl_InstanceID)+.79);
 float j=rnd(float(gl_InstanceID)+37.2);
 float u=phase(i);
 float f=grid.x;
 float a=max(.0,u-(1.-f)*.46);
 vec2 p=star(i,a);
 p+=sin(PI*f)*vec2(31.*(.5-k),47.*(j-.5));
 ink=mix(honey,white,k)*.091*f*f*smoothstep(.0,.29,u)*(1.-smoothstep(.82,1.,u));
 across=grid.y;
 gl_Position=vec4((p+grid.y*vec2(1.,1.87)*(1.+j*2.54))*2./RES-1.,0.,1.);
}
