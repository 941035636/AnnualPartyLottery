// Small-scale, burnished gold version of the Three Suns filigree.
in vec3 normal, st;
flat in int kind;
flat in int leg;
out vec4 frag;
uniform float touch;
void main(){
    vec3 n=normalize(normal);
    float u=st.x,b=st.y;
    float facing=clamp(abs(n.z),0.,1.);
    float rim=pow(1.-facing,2.15);
    float key=dot(n,normalize(vec3(-.32,-.87,.52)));
    float bounce=pow(sat(dot(n,normalize(vec3(.45,.86,.42)))),5.);
    float wrap=sat(.33+.62*key);
    float glint=pow(sat(dot(n,normalize(vec3(.28*cos(t*3.),-.61,.85)))),18.);
    float phase=2.*u+sin(2.6*b+u*6.0);
    float v=b+.12*sin(phase+.72*t)+.31*sin(4.*u+.38*t);
    float fine=lace(12.*v+.22*cos(9.*b+15.*u),.075);
    float strand=lace(4.8*v+.21*sin(b*5.+u*7.),.044);
    float flash=gaus((.84*gl_FragCoord.x+.38*gl_FragCoord.y-865.+462.*cos(3.72*t))/60.);
    float gleam=.55+.45*sq(.5+.5*sin(b*8.+u*17.+.33*t));
    vec3 deep=vec3(.285,.075,.012), sun=vec3(1.,.669,.123), ivory=vec3(1.,.943,.648);
    // A darker return from the red doors separates the fine gold wires.
    float band=gaus((key-.49-.16*cos(phase+t*1.46))/.18);
    vec3 c=mix(deep,sun,.10+.78*wrap+.12*bounce);
    c*=1.-.27*band;
    c+=sun*(.12*flash+.22*bounce+.15*rim);
    c+=ivory*(.24*pow(wrap,5.)+.32*glint);
    c+=ivory*(.71*fine+.56*strand)*gleam*(.35+.31*wrap+.24*flash);
    if(kind==1){
        // The grooves follow the modeled ribs of the curled horns.
        float ring=(u+.33*u*u)*25.;
        float panel=.44+.56*sq(.5+.5*cos(TAU*ring+.32));
        float reflection=pow(sat(.5-.5*cos(6.*b+1.9+sin(8.*u+.8*t))),4.);
        c=mix(deep,sun,sat(wrap+.12))*panel+ivory*(glint+.56*reflection*wrap+.43*bounce)*panel;
        c+=sun*(.62*lace(ring+.74,.082)+.27*flash+.21*fine);
    }
    if(kind==3)c=deep+sun*(.52*wrap+.39*bounce+.68*glint+.27*strand);
    c+=ivory*.72*rim;
    c+=vec3(.20,.11,.019)*touch*(.22+bounce);
    if(leg==1||leg==3)c*=vec3(.81,.75,.66);
    if(kind==2)c=vec3(.113,.028,.002);
    if(kind==4)c=ivory*1.2;
    frag=vec4(c,1.);
}
