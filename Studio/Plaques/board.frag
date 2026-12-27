in vec3 local,world,N;
flat in float id,kind;
uniform sampler2D emblem,tapestry,cartouche;
out vec4 frag;

float boxDist(vec2 p,vec2 r,float f){
 vec2 q=abs(p)-r+f;return min(max(q.x,q.y),0.)+length(max(q,vec2(0.)))-f;
}
void main(){
 vec3 n=normalize(N);
 vec2 p=local.xy;
 if(local.z>0.)p.x=-p.x;
 float wi=movement();
 float roll=wi+.32*id+.29*breath();
 float rot=gate(id);
 float glow=gaus((rot-.55)*7.4);
 vec2 v=(p+vec2(143.,148.))/vec2(286.,296.);
 vec2 screen=world.xy*1450./world.z+RES*.5;
 vec3 view=normalize(-world);
 float grain=noise(2.12*p);
 float tiny=fbn(p*.3);
 float bump=.26*(grain-.5)+.39*(tiny-.5);
 vec3 color;
 float edge=-boxDist(p,vec2(143.,148.),20.);
 vec3 rim=metal(n,view,roll,bump);
 if(kind>0.){
    color=kind<1.5?rim:kind>2.5?vec3(.318,.013,.019)*(.57+.65*tiny):rim*vec3(.57,.37,.25);
    color+=cream*.79*glow;
    color*=.89+.18*grain;
 }else{
    bool front=local.z>0.;
    float incidence=max(dot(view,n),0.);
    float ripple=fbn(vec2(p.x*.021,p.y*.093)+4.*id);
    float spot=gaus((p.x-.44*p.y-122.*sin(roll*.92))/73.);
    float sweep=gaus((p.x-.49*p.y+211.-428.*sat((rot-.275)*1.4))/31.);
    float waveFront=gaus((t-10.64-.00083*abs(screen.x-960.)-.00028*(screen.y-220.))/.195);
    float l=clamp(.47-.27*p.y/148.+.15*spot+.155*ripple+.26*bump,0.,1.);
    vec3 shade=mix(vec3(.265,.008,.022),vec3(.816,.041,.021),l);
    float f=gaus((edge-10.)/10.);
    color=shade*(.75+.19*incidence+.15*tiny-.23*f)+vec3(.15,.034,.013)*spot;
    // Lacquer dust and a subtle brocade ground below the relief.
    vec2 q=p*vec2(.098,.159);
    float motif=abs(sin(q.x+q.y)*sin(q.x-q.y));
    color+=vec3(.07,.03,.01)*smoothstep(.961,1.,1.-motif)*(.24+.57*spot);
    color+=brass*.14*smoothstep(.84,.93,grain)*wave(p.y*2.67-2.*roll);
    float joint=gaus((edge-12.7)/.61)+.6*gaus((edge-15.)/.38);
    float finial=gaus((edge-18.)/.67)*step(110.,abs(p.y))*smoothstep(66.,117.,abs(p.x));
    float line=sat(joint+finial);
    color=mix(color,rim,line*.84);
    float illumination=1.;
    vec4 cel;
    vec2 full=(p+vec2(320.*(mod(id,5.)-2.),330.*(floor(id/5.)-.5)))/vec2(1566.,626.)+.5;
    if(front){
       cel=texture(cartouche,v);
       color*=.75+.22*gaus((p.y+68.)/74.);
       color+=brass*(.19*sweep+.098*glow);
       illumination=.76;
    }else{
       float bloom=smoothstep(9.34,10.66,t-.00073*abs(screen.x-960.)-.00021*screen.y);
       full=(p+vec2(292.*(mod(id,5.)-2.),302.*(floor(id/5.)-.5)))/vec2(1454.,598.)+.5;
       vec4 crest=texture(emblem,v),mural=texture(tapestry,full);
       cel=mix(crest,mural,bloom);
       cel.a*=1.-.88*sin(bloom*PI);
       // A relief casts onto the enamel even when lit from the back.
       float sh=mix(texture(emblem,v-vec2(.005,.011)).a,texture(tapestry,full-vec2(.0015,.005)).a,bloom);
       color*=1.-.5*(1.-cel.a)*sh*abs(cos(bloom*PI));
       color+=brass*(.093*waveFront+.10*gaus((t-6.5+(p.x-.18*p.y)/306.)/.17));
       illumination+=waveFront*.58;
    }
    if(cel.a>.005) {
       vec2 grad=cel.xy*2.-1.;
       vec3 nn=normalize(mat3(model[int(id)])*vec3(grad.x*(front?-1.:1.),grad.y,
          (front?1.:-1.)*sqrt(max(.02,1.-dot(grad,grad)))));
       float chisel=.32*bump+.08*cos(p.y*.67+p.x*.52);
       vec3 m=metal(nn,view,roll+chisel,chisel+.04);
       float ink=cel.b/max(.001,cel.a);
       m*=.68+.55*ink;
       m=mix(vec3(.021,.173,.187)+.24*m,m,smoothstep(.07,.20,ink));
       color=mix(color,m*illumination,cel.a);
    }
    color+=vec3(.23,.107,.066)*gaus((p.y-.63*p.x-154.*cos(roll*.74))/13.)*(.21+.44*spot);
    color*=mix(.83,1.,smoothstep(0.,52.,edge));
    color+=vec3(.082,.027,.013)*gaus((p.y-.44*p.x-64.*sin(roll*.74))/47.);
    color+=vec3(.20,.096,.051)*pow(1.-incidence,2.);
 }
 color*=.51+.49*smoothstep(0.,.28,dot(n,view));
 float fade=smoothstep(2100.,4210.,world.z)*(1.-smoothstep(7.15,9.2,t));
 color=mix(color,vec3(.34,.067,.052),.58*fade);
 if(reflected!=0){
   float h=(world.y-floorY)*1450./world.z;
   color*=.023+.399*exp(-max(h,0.)*.012);
   color+=vec3(.105,.019,.022);
 }
 float dof=abs(world.z-focus())/world.z;
 dof=clamp(dof*1.73,0.,1.)*(1.-smoothstep(6.24,8.9,t));
 float hot=gaus((screen.x-screen.y*.26-1320.+728.*(t-6.1))/21.);
 color+=cream*hot*gaus((edge-4.)*.26)*.9;
 frag=vec4(color,dof);
 if(reflected!=0)frag.a=(1.-smoothstep(7.04,8.42,t))*.875;
}
