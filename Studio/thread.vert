in vec2 grid;
uniform int pass;
out vec3 rgb;
out float fall;
void main(){
 float id=float(gl_InstanceID);
 float u=grid.x;
 float a=rnd(id), b=rnd(id+1045.), c=rnd(id+521.);
 float m=movement(), j=t-born();
 float z=.5;
 vec2 p=vec2(0);
 float width=.38+.21*a, opacity=.5;
 rgb=mix(vec3(1.,.5,.154),flare,b);
 float shine=.5+.5*cos(TAU*(u+a)+2.*m);
 float sharp=pow(shine,21.);
 float w=0.;
 if(pass==0){
  float x=mix(-24.,860.,u);
  float f=mod(id,8.);
  float landing=unfurl(x,f);
  float drift=sin(10.*u+m+b*2.7);
  float offset=(b-.5)*(.45+sq(sin(6.*u+2.33*c+.7*m)))*14.+4.*sin(11.*u+b*8.7-.85*m);
  vec4 rock=strata(x,f);
  p=vec2(x,rock.r+mix(offset, .35+(a-.3)*3.4,landing)+sin(landing*PI)*14.*drift);
  float q=3.77+.694*u+.104*f;
  float head=gaus((t-q-.86)/.246);
  float win=boxcar(1.04+a*.85,3.3+.47*u,q+.95,q+1.95,t);
  opacity=win*(.038+.07*shine+.115*sharp+.154*head)*(.42+.58*a);
  if(id<8.){opacity*=2.4;width=.63;}
  if(id>123.){opacity*=.61;rgb=mix(garnet,gilt,b);}
  rgb=mix(rgb,flare,head);
 }else if(pass==2){
  // Each bundle follows its own cubic arc over the sculpted volumes.
  float f=floor(id/24.);
  vec2 x0=vec2(242.,76.),x1=vec2(391.,63.),x2=vec2(195.,163.),x3=vec2(313.,233.);
  if(f==1.){x0=vec2(301,77);x1=vec2(347.,158.);x2=vec2(217,115);x3=vec2(269,213);}
  if(f==2.){x0=vec2(256,200);x1=vec2(362.,68.);x2=vec2(353.,330.);x3=vec2(506,257);}
  if(f==3.){x0=vec2(286,183);x1=vec2(309.,275.);x2=vec2(372.,324.);x3=vec2(510,293);}
  if(f==4.){x0=vec2(260,210);x1=vec2(466.,315.);x2=vec2(461.,96.);x3=vec2(530,306);}
  if(f==5.){x0=vec2(144,225);x1=vec2(208.,101.);x2=vec2(219.,270.);x3=vec2(350,208);}
  if(f==6.){x0=vec2(438,243);x1=vec2(559.,200.);x2=vec2(460.,357.);x3=vec2(551,326);}
  float rest=1.-u;
  vec2 q=x0*rest*rest*rest+3.*x1*rest*rest*u+3.*x2*u*u*rest+x3*u*u*u;
  q+=sin(u*PI)*(vec2(a-.5,b-.5)*vec2(31.,59.)+vec2(3.*sin(m+u*TAU),5.*cos(.4*m+f+u*4.)));
  p=arrange(vec3(q,37.+a*9.),0).xy;
  opacity=sin(u*PI)*(.135+.5*sharp)*(.28+.9*a)*smoothstep(.23+.056*f,.67+.044*f,build());
  if(f==5.)opacity*=.16;
  if(actor==0&&f==1.)opacity*=.14;
  if(mode==1||actor<2)opacity*=.69;
  width=.5;
  z=.1;
 }else{
  // Fine, independently swept strands run off the spine and continue beyond frame.
  vec3 tr=pose();
  float f=floor(id/31.);
  float group=f+6.8;
  float amp=sq(a)*.83+.21;
  float x=mix(286.+73.*a,1156.,u);
  float spread=smoothstep(.08,.71,u);
  float phase=1.23*group+.19*b+.22*c;
  float loose=cos(.0087*x+1.2*m+phase);
  float base=219.-21.*sin(x*.020+1.43*a)+10.*b;
  float delta=sin(u*14.+.42*m+phase)*(.59+.73*b)+.35*cos(1.2*m-4.*u+f);
  float wind=spread*(74.*delta + (f-4.)*37.+36.*loose+80.*(a-.5));
  float y=base+wind+13.*(b-.5)+11.*cos(.022*x+phase+m);
  if(f==2.||f==7.)y+=68.*spread;
  p=arrange(vec3(x,y,(b-.45)*45.),0).xy;
  float alpha=smoothstep(.0,.1,u);
  opacity=alpha*(.046+.33*sharp+.062*shine)*(.37+.65*cos(group)*cos(group)+.39*amp);
  if(f==6.||f==7.){rgb=vec3(1.,.042,.029);opacity*=1.42;}
  if(mod(id,31.)<1.5){opacity*=2.8;width=.62;}
  opacity*=mode==1?.96:smoothstep(.23,.92,build());
  if(actor<2){
    opacity*=.28*(1.-smoothstep(.4,.72,u));
  }else if(mode==0){
    // Keep the supporting ram's silhouette above the train of the main figure.
    float drop=smoothstep(.22,.54,u);
    p.y+=drop*(65.+22.*b);
    opacity*=.71;
  }
  opacity*=1.-smoothstep(.71,1.,u);
  width*=mode==1?.75:1.;
  z=.78;
 }
 fall=grid.y;
 p.y+=fall*width;
 rgb*=opacity;
 gl_Position=vec4(2.*p/page-1.,z,1.);
}
