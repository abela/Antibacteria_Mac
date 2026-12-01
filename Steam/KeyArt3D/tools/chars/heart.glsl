// A clay heart for the HUD.
const vec3 BODY=vec3(.95,.14,.24);const vec3 BODY2=vec3(1.);const vec3 EMIS=vec3(1.);
vec2 mapC(vec3 p){vec3 a=vec3(abs(p.x),p.y,p.z*1.5);
  float d=sdSph(a-vec3(.36,.24,0.),.5);
  d=smin(d,sdRC(a,vec3(.3,.1,0.),vec3(0.,-.74,0.),.42,.1),.25);
  return vec2(d*.7,1.);}
void matC(vec3 q,float m,inout Mat M){M.spec=.7;M.gloss=50.;M.sss=.8;}
