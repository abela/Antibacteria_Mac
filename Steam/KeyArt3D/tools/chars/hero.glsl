// The hero: a white blood cell with a toy blaster. The pose comes from defines (hand, blaster direction, feet, bob, squash,
// and for the couch scene: GUN 0 = empty hand, MUG 1 = a mug in the other hand, BLINK 0..1 = eyelids, LKX/LKY = where he looks,
// MOUTH 0 = shut (a rolled strip of clay with one corner up; 1 = the open grin of the game), BROW 0..1 = brows from set to at rest).
const vec3 BODY=vec3(.97,.91,.8);const vec3 BODY2=vec3(.2,.27,.5);const vec3 EMIS=vec3(.45,.8,1.);
const vec3 LOOK=normalize(vec3(LKX,LKY,1.));         // where the eyes look (the couch poses glance aside)
const vec3 EL=vec3(-.34,.2,.72);const vec3 ER=vec3(.36,.2,.7);
const vec3 GH=vec3(HX,HY,HZ);                      // the blaster hand
const vec3 GD=normalize(vec3(GDX,GDY,GDZ));        // where the blaster points
const vec3 MC=vec3(.03,-.22,.9);
const vec3 UPB=vec3(0.,BOB,0.);                    // the body bobs; the feet stay on the ground
float mouthD(vec3 p){float d=sdEll(p-MC,vec3(.25,.21,.26));return smax(d,p.y-MC.y-.045-.14*(p.x-MC.x),.03);}
vec3 onB(float x,float y){return vec3(x,y,.95*sqrt(max(1.-x*x-y*y/.8836,0.))-.012);}      // a point just under the skin of his face
float smileD(vec3 p){vec3 a=onB(-.2,-.215),b=onB(-.09,-.265),c=onB(.05,-.275),d=onB(.17,-.245),e=onB(.25,-.185);
  return min(min(sdCap(p,a,b,.045),sdCap(p,b,c,.045)),min(sdCap(p,c,d,.045),sdCap(p,d,e,.045)));}
float bodyD(vec3 p){
  vec3 q=p-UPB;vec3 b=vec3(q.x*(1.+SQ*.5),q.y/(1.+SQ),q.z*(1.+SQ*.5));
  float d=sdEll(b,vec3(1.,.94,.95));
  d+=.014*sin(5.*q.x+1.)*sin(4.*q.y+2.)*sin(5.*q.z);
  vec3 fist=vec3(AFX,AFY,AFZ);vec3 elb=mix(vec3(-.8,-.1,.2),fist,.5)+vec3(-.3,.08,-.07);
  d=smin(d,sdCap(q,vec3(-.8,-.1,.2),elb,.125),.15);
  d=smin(d,sdCap(q,elb,fist+vec3(-.02,.04,-.05),.115),.06);
  d=smin(d,sdSph(q-fist,.18),.07);
  d=smin(d,sdCap(q,vec3(.78,-.08,.3),GH-vec3(.06,.02,.04),.125),.15);
  d=smin(d,sdSph(q-GH,.19),.07);
  vec3 fl=vec3(-.54,-1.19+FLY,.32+FLZ),fr=vec3(.55,-1.15+FRY,.48+FRZ);
  d=smin(d,sdCap(p,vec3(-.38,-.74+BOB,.12),fl+vec3(.04,.11,-.12),.155),.15);
  d=smin(d,sdEll(p-fl,vec3(.23,.125,.3)),.08);
  d=smin(d,sdCap(p,vec3(.38,-.74+BOB,.18),fr+vec3(-.05,.11,-.14),.155),.15);
  d=smin(d,sdEll(p-fr,vec3(.23,.125,.3)),.08);
  return MOUTH>.5?smax(d,-mouthD(q),.035):d;
}
vec2 gunS(vec3 p){vec3 g=p-(GH+vec3(0.,.2,0.)-GD*.06);float ax=dot(g,GD);return vec2(ax,length(g-GD*ax));}
float gunD(vec3 p){vec2 s=gunS(p);
  float d=length(s-vec2(clamp(s.x,-.12,.26),0.))-.17;
  d=smin(d,length(s-vec2(clamp(s.x,.2,.66),0.))-.085,.05);
  d=smin(d,length(s-vec2(clamp(s.x,.62,.76),0.))-mix(.085,.16,clamp((s.x-.62)/.14,0.,1.)),.03);
  d=smax(d,-(length(s-vec2(.87,0.))-.125),.02);
  d=smin(d,sdSph(p-(GH+vec3(0.,.2,0.)-GD*.2+vec3(-.02,.15,0.)),.085),.08);
  d=smin(d,sdCap(p,GH+vec3(0.,.12,0.),GH-vec3(0.,.1,0.),.08),.04);
  return d;}
float ringD(vec3 p){vec2 s=gunS(p);return min(length(s-vec2(.4,.1))-.04,length(s-vec2(.52,.1))-.035);}
float tipD(vec3 p){vec2 s=gunS(p);return length(s-vec2(.87,0.))-.115;}
float nucD(vec3 p){vec3 q=p-(vec3(-.05,.0,.0)+LOOK*.1);
  float d=sdEll(q,vec3(.5,.42,.42));d=smin(d,sdSph(q-vec3(.3,.2,.05),.3),.18);return smin(d,sdSph(q-vec3(-.32,-.15,.08),.28),.18);}
// the couch poses: a mug in the free hand (MUG 1), at MUGX/Y/Z, tipped back toward the mouth by MUGT
vec3 mugQ(vec3 p){vec3 q=p-vec3(MUGX,MUGY,MUGZ);q.yz=rot(MUGT)*q.yz;return q;}
float mugD(vec3 p){vec3 q=mugQ(p);
  float d=max(length(q.xz)-.2,abs(q.y)-.19)-.03;
  d=smax(d,-max(length(q.xz)-.155,-(q.y+.1)),.02);
  vec3 h=q-vec3(-.26,0.,0.);return smin(d,length(vec2(length(h.xy)-.11,h.z))-.042,.03);}
float teaD(vec3 p){vec3 q=mugQ(p);return max(length(q.xz)-.165,abs(q.y-.07)-.03);}
vec2 mapC(vec3 p){
  vec3 q=p-UPB;
  vec2 r=vec2(1e5,0.);U(r,bodyD(p),1.);
  U(r,min(sdSph(q-EL,.25),sdSph(q-ER,.25)),2.);
  U(r,min(lid(q,EL,.25,vec3(.42,1.,.3),mix(.68,-1.3,BLINK)),lid(q,ER,.25,vec3(-.3,1.,.3),mix(.74,-1.3,BLINK))),1.25);
  U(r,min(sdCap(q,vec3(-.56,.53-.05*BROW,.78),vec3(-.17,.43+.075*BROW,.94),.048),sdCap(q,vec3(.19,.47+.075*BROW,.93),vec3(.56,.6-.05*BROW,.77),.048)),3.);
  if(MOUTH>.5){float tt=sdCap(q,MC+vec3(-.17,.03,.03),MC+vec3(.17,.08,.03),.055);U(r,max(tt,mouthD(q)-.01),8.);
    U(r,sdEll(q-(MC+vec3(.01,-.15,-.05)),vec3(.15,.07,.15)),9.);}
  else U(r,smileD(q),4.);
  if(GUN>.5){U(r,gunD(q),5.);U(r,ringD(q),7.);U(r,tipD(q),6.);}
  if(MUG>.5){U(r,mugD(q),10.);U(r,teaD(q),3.);}
  return r;}
void matC(vec3 w,float m,inout Mat M){
  vec3 q=w-UPB;
  if(m<1.5){
    if(MOUTH>.5&&mouthD(q)<.03){M=Mat(vec3(.36,.06,.12),.1,10.,.3,0.,vec3(0.),.1);return;}
    M.spec=.5;M.gloss=55.;M.sss=.7;M.wrap=.38;
    float blush=smoothstep(.2,.0,min(length(q-vec3(-.58,-.06,.76)),length(q-vec3(.6,-.06,.74))));
    M.alb=mix(M.alb,vec3(1.,.62,.6),blush*.5);
    float dens=0.;vec3 s=w+gRdO*.03;
    for(int k=0;k<26;k++){s+=gRdO*.05;float nd=nucD(s-UPB);dens+=.05*smoothstep(.12,-.2,nd)*2.2;if(bodyD(s)>0.)break;}
    M.alb=mix(M.alb,vec3(.6,.55,.9),clamp(dens*.8,0.,.3));
    M.alb*=mix(.9,1.,smoothstep(-1.,.3,q.y));
  }else if(m<2.5){
    float ir=max(pup(q,EL,LOOK,.72),pup(q,ER,LOOK,.72));float pu=max(pup(q,EL,LOOK,.5),pup(q,ER,LOOK,.5));
    M.alb=mix(M.alb,vec3(.2,.42,.85),ir);M.alb=mix(M.alb,vec3(.03,.04,.09),pu);shine(q,q.x<0.?EL:ER,LOOK,M);
  }else if(m>6.5&&m<7.5){M.spec=1.;M.gloss=60.;
  }else if(m>9.5){M.alb=vec3(.78,.17,.12);M.spec=.9;M.gloss=60.;M.sss=.2;}
}
