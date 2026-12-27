in vec2 segment;
out float light;
out float s;
void main(){
 float j=float(gl_InstanceID);
 float u=segment.x;
 float x=(u-.5)*2200.;
 float n=rnd(j*.51);
 float phase=x/307.-.96*t;
 float center=60.+144.*sin(phase)-.14*x;
 float grow=smoothstep(1.45,3.34,t);
 float tilt=.89+.15*cos(phase*1.6+.2*t);
 float width=(4.+126.*grow)*tilt;
 float direction=mod(j,2.)*2.-1.;
 float far=(1.-grow)*(141.*n*n+116.*sin(phase*1.67+3.*n+1.2*t)+44.*sin(phase*1.73-3.47*t+12.*n));
 float a=wave(32.*n+phase*1.2+.94*t);
 float y=center+direction*(width+far+n*27.)+4.*a;
 float pulse=gaus((u-(t-.35-.71*n)*.4)*5.);
 s=segment.y;
 y+=s*(.47+.59*pulse+1.32*n*n);
 light=(.12+.62*pulse)*(.16+.68*a)*boxcar(.27+.68*n,1.46+.59*n,2.67+.36*n,3.56+.21*n,t);
 gl_Position=vec4(vec2(x,y)*2./RES,0.,1.);
}
