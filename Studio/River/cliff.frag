in vec3 w,n,rock;
out vec4 frag;
void main(){
 float d=length(w-eye);
 vec3 normal=normalize(n);
 vec2 ink=w.xz+vec2(-.51,.35)*w.y;
 float roll=fbn(ink*.82);
 float wash=fbn(vec2((ink.x+.51*ink.y)*5.3+roll*2.3,(ink.y*.71-w.y)*1.74));
 float scratch=fbn(vec2(ink.x*12.+ink.y*8.5+2.76*roll,ink.y*4.1+w.y*.42));
 float brushed=sat(.5+1.5*(wash-.52)+.85*(scratch-.45));
 vec3 key=normalize(vec3(.61,.61,.51));
 float litSide=sat(.33+.62*dot(normal,key)+.51*(roll-.5)+.51*(wash-.5));
 float dark= .26+.67*litSide;
 vec3 green=mix(vec3(.008,.039,.084),vec3(.046,.354,.327),sat(dark*.82+rock.y*.51-.31));
 vec3 col=green*(.69+.54*brushed)*(.34+.64*dark);
 float rim=1.-sat(dot(normal,normalize(eye-w)));
 float glint=pow(rim,6.)*smoothstep(.05,.68,litSide);
 float gild=pow(sat(.87*scratch+.32*brushed+.3*roll-.27),7.);
 col+=champagne*(.58*gild+.245*glint)*(.16+.84*rock.x);
 float vein=6.283*(w.y*2.4+.63*roll+.26*wash);
 float edge=pow(wave(vein),5.)*(1.-smoothstep(.65,3.4,fwidth(vein)));
 col+=vec3(.054,.079,.065)*edge*(.44*rock.x+.063);
 col*=.56+.44*smoothstep(-.24,.95,w.y);
 col+=bronze*.22*exp(-abs(rock.z)*.75)*(.34+brushed)*smoothstep(1.,2.8,t);
 col=vapour(w,col,d);
 frag=vec4(form(col,screen(w)),d);
}
