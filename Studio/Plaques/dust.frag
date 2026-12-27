in vec2 cell;
flat in float type,illumination;
flat in vec3 hue;
out vec4 frag;
void main(){
 float r=length(cell);
 float l=1.52*gaus(3.07*r)+.15*gaus(r*1.11);
 if(type==1.) l=.31*gaus(r*1.92)+.14*gaus((r-.61)*7.);
 if(type==2.)l=gaus(1.09*cell.x)*gaus(cell.y*1.54)*.84;
 frag=vec4(illumination*l*hue,0.);
}
