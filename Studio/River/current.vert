in vec3 xzu;in vec2 sw;
out vec3 w;out vec3 wavelet;
void main(){
 float u=xzu.z, s=sw.x;
 float wav=sin(s*.54+u*3.07+t*.98)*.58+.42*cos(s*1.24+u*8.82+t*1.55);
 w=vec3(xzu.x+sw.y*braid(u,s),.059*wav+.03*sin(u*31.+s*.924)*wav,xzu.y);
 wavelet=vec3(u,s,sw.y);
 gl_Position=project(w);
}
