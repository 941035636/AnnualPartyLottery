in vec2 st;in vec3 ink;out vec4 frag;
void main(){
 float a=abs(st.y);
 frag=vec4(ink*(.39*gaus(1.86*a)+.74*gaus(4.48*a)),1.);
}
