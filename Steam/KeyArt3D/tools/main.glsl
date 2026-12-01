vec3 toObj(vec3 p){p.yz*=rot(PITCH);p.xz*=rot(YAW);return p;}
vec2 map(vec3 p){return mapC(toObj(p));}
vec3 nrm(vec3 p){const vec2 e=vec2(1.,-1.)*.0012;return normalize(e.xyy*map(p+e.xyy).x+e.yyx*map(p+e.yyx).x+e.yxy*map(p+e.yxy).x+e.xxx*map(p+e.xxx).x);}
float shadow(vec3 ro,vec3 rd){float res=1.,t=.04;for(int i=0;i<48;i++){float h=map(ro+rd*t).x;res=min(res,9.*h/t);t+=clamp(h,.02,.18);if(res<.002||t>5.)break;}return clamp(res,0.,1.);}
float ao(vec3 p,vec3 n){float o=0.,s=1.;for(int i=1;i<=5;i++){float h=.045*float(i);o+=(h-map(p+n*h).x)*s;s*=.72;}return clamp(1.-2.*o,0.,1.);}
vec3 tone(vec3 c){vec3 pc=c*(2.51*c+.03)/(c*(2.43*c+.59)+.14);float mx=max(c.r,max(c.g,c.b));float tm=mx*(2.51*mx+.03)/(mx*(2.43*mx+.59)+.14);
  c=mix(c*tm/max(mx,1e-4),pc,.3);return pow(clamp(c,0.,1.),vec3(1./2.2));}
void main(){
  vec2 uv=(gl_FragCoord.xy-.5*R)/R.y;
  vec3 ta=vec3(TAX,TAY,TAZ);
  vec3 ro=ta+vec3(0.,CAMY,DIST);
  vec3 ww=normalize(ta-ro),uu=normalize(cross(ww,vec3(0,1,0))),vv=cross(uu,ww);
  vec3 rd=normalize(uv.x*uu+uv.y*vv+FOC*ww);
  float t=max(DIST-4.5,0.);vec2 h=vec2(1.,0.);bool hit=false;
  for(int i=0;i<220;i++){h=map(ro+rd*t);if(h.x<.0007*t){hit=true;break;}t+=h.x*.8;if(t>DIST+5.)break;}
  if(!hit){O=vec4(0.);return;}
  vec3 p=ro+rd*t,n=nrm(p),q=toObj(p);
  gRdO=toObj(rd);
  float m=h.y;
  Mat M=Mat(BODY,.35,40.,.32,.5,vec3(0.),1.);
  if(m>1.5&&m<2.5) M=Mat(vec3(.96,.96,1.),.9,120.,.2,.15,vec3(0.),.5);
  else if(m>2.5&&m<3.5) M=Mat(vec3(.07,.05,.1),.7,70.,.1,0.,vec3(0.),.5);
  else if(m>3.5&&m<4.5) M=Mat(vec3(.3,.05,.1),.1,10.,.3,0.,vec3(0.),.15);
  else if(m>4.5&&m<5.5) M=Mat(vec3(1.,.6,.13),1.3,70.,.15,0.,vec3(0.),1.);
  else if(m>5.5&&m<6.5) M=Mat(EMIS,0.,10.,.5,0.,EMIS*1.6,0.);
  else if(m>6.5&&m<7.5) M=Mat(BODY2,.35,40.,.45,.5,vec3(0.),1.);
  else if(m>7.5&&m<8.5) M=Mat(vec3(.98,.95,.86),.5,60.,.35,.2,vec3(0.),.5);
  else if(m>8.5) M=Mat(vec3(.95,.42,.5),.5,40.,.4,.5,vec3(0.),.4);
  matC(q,m,M);
#if PASS==1
  O=vec4(clamp(M.emis,0.,1.),1.);return;
#endif
  vec3 L1=normalize(vec3(-.72,.56,.42));vec3 C1=mix(vec3(1.,.95,.88),vec3(1.,.8,.52),KEYWARM)*KEYINT;
  vec3 L2=normalize(vec3(.55,.6,-.58));vec3 C2=vec3(.55,.72,1.)*2.3;
  vec3 L3=normalize(vec3(-.75,.1,-.65));vec3 C3=vec3(1.,.35,.65)*RIM2;
  float ndv=clamp(dot(n,-rd),0.,1.);
  float occ=ao(p,n);
  float sh=shadow(p+n*.008,L1);
  float w=M.wrap;
  float d1=clamp((dot(n,L1)+w)/(1.+w),0.,1.);
  vec3 hemi=mix(vec3(.02,.028,.07),vec3(.065,.1,.24),n.y*.5+.5);
  vec3 col=M.alb*(hemi*occ*1.15+C1*d1*mix(.28,1.,sh));
  // light bleeding round the terminator (soft, saturated): the gummy look
  col+=M.sss*M.alb*M.alb*C1*.3*smoothstep(-.75,.1,dot(n,L1))*(1.-d1)*occ;
  // thin parts let the back light through
  float th=clamp(-map(p-n*.22).x/.22,0.,1.);
  col+=M.sss*M.alb*C2*.3*(1.-th)*(.6+.4*dot(n,L2));
  // back lamp: diffuse on the far edge, then two rims
  col+=M.alb*C2*max(dot(n,L2),0.)*.4;
  float fr=pow(1.-ndv,3.);
  col+=mix(M.alb,vec3(1.),.5)*C2*M.rim*fr*smoothstep(-.25,.5,dot(n,L2))*.9;
  col+=mix(M.alb,vec3(1.),.3)*C3*M.rim*pow(1.-ndv,2.5)*smoothstep(0.,.7,dot(n,L3));
  vec3 h1=normalize(L1-rd);float nh=max(dot(n,h1),0.);
  col+=C1*M.spec*(pow(nh,M.gloss)+.8*pow(nh,M.gloss*9.))*sh;
  vec3 h2=normalize(L2-rd);col+=C2*M.spec*.5*pow(max(dot(n,h2),0.),M.gloss);
  col+=M.emis;
  O=vec4(tone(col),1.);
}
