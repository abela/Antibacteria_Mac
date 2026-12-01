// Tentacle: one big eye on spiky legs. Slow, spinning, can't be killed.
const vec3 BODY=vec3(.3,.7,.28);const vec3 BODY2=vec3(.15,.4,.2);const vec3 EMIS=vec3(1.,.9,.2);
const vec3 EC=vec3(0.,0.,.26);const vec3 LOOK=normalize(vec3(-.2,-.1,1.));
float legsD(vec3 p){float l=length(p.xy);float an=atan(p.y,p.x);float seg=PI*2./9.;
  float id=floor((an+seg*.5)/seg);float a1=an-id*seg;vec3 s=vec3(l*cos(a1),l*sin(a1),p.z);
  float k=1.+.14*sin(id*2.3);
  float d=sdRC(s,vec3(.4,0.,-.1),vec3(.92*k,.05,-.34),.12,.075);
  return smin(d,sdRC(s,vec3(.92*k,.05,-.34),vec3(1.5*k,-.06,.12),.075,.012),.05);}
vec2 mapC(vec3 p){
  float d=smin(sdSph(p,.56),legsD(p),.12);
  vec2 r=vec2(d,1.);
  float e=sdSph(p-EC,.5);if(e<r.x)r=vec2(e,2.);
  float l=min(lid(p,EC,.5,vec3(.1,1.,.25),.3),lid(p,EC,.5,vec3(0.,-1.,.35),.62));if(l<r.x)r=vec2(l,1.);
  return r;}
void matC(vec3 q,float m,inout Mat M){
  if(m<1.5){M.alb=mix(M.alb,BODY2,smoothstep(.5,1.4,length(q.xy))*.8);M.alb=mix(M.alb,vec3(.6,.85,.3),smoothstep(.55,.75,noise(q*8.))*.4);M.spec=.5;M.sss=.6;}
  else if(m<2.5){vec3 d=normalize(q-EC);
    float ir=pup(q,EC,LOOK,.62);float sl=1.-smoothstep(.2,.3,length(vec2((d.x-LOOK.x)*3.4,(d.y-LOOK.y)*.9)));
    float ring=smoothstep(.5,.62,acos(clamp(dot(d,LOOK),-1.,1.)));
    M.alb=mix(M.alb,mix(vec3(1.,.85,.15),vec3(.85,.4,.05),ring),ir);M.alb=mix(M.alb,vec3(.03,.05,.03),sl);
    M.emis=vec3(1.,.8,.15)*.5*ir*(1.-sl);
    M.alb=mix(M.alb,vec3(.9,.45,.45),(1.-ir)*smoothstep(.72,.8,noise(q*vec3(14.,14.,3.)))*.5);}
}
