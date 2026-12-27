in vec2 uv;
out vec4 frag;
void main(){
 vec2 p=uv*RES, q=(p-RES*.5)/540.;
 float pause=settle(),u=movement();
 float movement=sin(clockS);
 float backdrop=boxcar(4.8,5.5,8.16,10.85,t);
 float f=fbn(vec2(1.6*q.x,2.77*q.y)+.14*movement);
 vec3 base=mix(vec3(.102,.004,.025),vec3(.392,.019,.028),.5+.5*sin(.79*q.x-.89*q.y+f));
 base*=.58+.42*gaus(.98*q.y+.63);
 float light=q.x+.235*q.y+.18*sin(2.8*q.y+.2*movement);
 float folds=.6*wave(9.*light)+.16*wave(15.*light+.46)+.16*wave(19.*light+2.);
 base+=vec3(.29,.048,.021)*folds*gaus(abs(q.x)-1.23)*(.25+backdrop+.45*pause);
 base+=vec3(.366,.081,.039)*gaus((q.y+.32)*1.2)*gaus(q.x+.54)*backdrop;
 base+=vec3(.347,.048,.021)*gaus((abs(q.x)-1.64)/.38)*(.16+pause*.82);
 base+=vec3(.215,.02,.013)*gaus(q.x*.9)*gaus((q.y+.7)*3.)*pause;
 base+=brass*.028*f;
 // The timber stage recedes into the red cyc.
 float plan=1450.*floorY/max(1.,p.y-540.);
 float wood=smoothstep(539.,665.,p.y)*(1.-smoothstep(8.04,9.34,t));
 vec2 stripe=vec2(q.x*130.,q.y*2270.);
 float grain=fbn(stripe);
 float a=.17+.34*noise(vec2(.002*plan,.93))+.26*noise(stripe*.053);
 vec3 surface=vec3(.225,.034,.026)*(.76+.59*grain);
 surface+=vec3(.56,.163,.047)*(.78+.45*a)*gaus((abs(q.x)-1.43)*2.1)*gaus(q.y*3.);
 surface+=brass*gaus((q.x+.86)*4.1)*gaus(q.y*5.2)*.52;
 surface+=vec3(.25,.06,.022)*gaus(q.x*1.3-.7)*a;
 if(wood>.0){
   for(int i=0;i<10;i++){
     vec3 c=model[i][3].xyz;
     vec2 footprint=vec2(q.x*540.*plan/1450.-c.x,plan-c.z);
     float dist=length(footprint/vec2(245.,139.));
     surface*=1.-.84*gaus(dist*1.57)*exp(-max(0.,floorY-c.y-144.)*.016);
     surface+=brass*gaus(dist)*.19*gaus((footprint.y+89.)/55.);
   }
 }
 base=mix(base,surface,wood);
 base+=vec3(.20,.038,.022)*gaus((q.y-1.1)*4.)*pause;
 base*=.98-.175*length(q*.64);
 if(t<3.)base*=.74+.26*smoothstep(1.,3.,t);
 frag=vec4(base,0.);
}
