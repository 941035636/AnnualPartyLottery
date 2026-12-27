in vec4 section;in float along;
out vec3 hue;out float across;
void main(){
 float i=float(gl_InstanceID);
 float j=rnd(i+141.), k=rnd(i+1.43), h=rnd(i+52.8);
 float u=(j-.5)*2.18;
 float s=section.w,width=section.z;
 float side=sign(u);
 float rate=mix(4.,10.,k);
 float a=sin(s*.32-t*.39+7.*k);
 float drift=sin(s*.203+t*.69+i*.14);
 float fly=i>=142.?1.:0.;
 if(fly>.5)u=side*(1.04+.224*drift+.079*a+.092*j);
 float bend=u+braid(u,s)+.087*a+.074*sin(.32*s+27.*k-.73*t);
 float x=section.x+width*bend;
 float height=.071+.084*drift+.084*wave(s*.73+t*.38+3.5*h);
 height+=fly*(.29+.24*drift+.107*a+.416*wave(s*.24+side+1.3*t+.52*k));
 height+=boxcar(.7,1.58,2.34,3.42,t)*((k-.5)*1.54+.21*sin(s*.35+h*3.));
 vec4 px=project(vec3(x,height,section.y));
 float hot=gaus((fract((s-t*rate)*.038+j*3.12)-.5)*13.);
 float flow=.42*wave(.96*s-.55*t*rate+4.*k)+.52*wave(.37*s+t*2.3+17.*j);
 float rise=smoothstep(.31,1.23,t-k*.94);
 float a0=(.076+.78*hot)*(.275+flow)*rise*(.55+h*.69);
 a0*=.78-.63*smoothstep(23.,75.,px.w);
 vec3 c=mix(bronze,ivory,h);
 if(i>179.){ c=vec3(.976,.153,.031);a0*=.77;}
 hue=c*a0;
 float size=clamp((.65+h*.95)*23./max(px.w,1.),.81,2.91);
 if(i>194.)size*=3.;
 across=along;
 px.y+=along*size*px.w*2./1080.;
 gl_Position=px;
}
