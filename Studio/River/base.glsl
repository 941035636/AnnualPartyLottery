#version 330
#define PI 3.141592654
#define TAU 6.283185307
uniform float t;
uniform float clockS;
const vec2 RES=vec2(1920.,1080.);
const vec3 amb=vec3(1.,.33,.058);
const vec3 honey=vec3(1.,.56,.13);
const vec3 silk=vec3(1.,.78,.36);
const vec3 white=vec3(1.,.91,.65);
float sat(float a){return clamp(a,0.,1.);}
float sq(float q){return q*q;}
float gaus(float d){return exp(-d*d);}
float curve(float a,float b,float c){return smoothstep(a,b,c);}
float boxcar(float a,float b,float c,float d,float x){return smoothstep(a,b,x)*(1.-smoothstep(c,d,x));}
float rnd(float a){return fract(sin(a*18.193+27.31)*32547.13);}
mat2 turn(float a){return mat2(cos(a),sin(a),-sin(a),cos(a));}
vec2 radial(float a){return vec2(cos(a),sin(a));}
float h21(vec2 p){
 vec3 k=fract(p.xyx*vec3(.1031,.103,.0973));k+=dot(k,k.yzx+33.33);
 return fract((k.x+k.y)*k.z);
}
float noise(vec2 p){
 vec2 l=floor(p);vec2 q=fract(p);q=q*q*(3.-2.*q);
 return mix(mix(h21(l),h21(l+vec2(1,0)),q.x),mix(h21(l+vec2(0,1)),h21(l+1.),q.x),q.y);
}
float fbn(vec2 p){
 return noise(p)*.57+noise(p*2.43+30.4)*.24+noise(p*6.31+20.8)*.13+noise(p*14.6+100.)*.06;
}

