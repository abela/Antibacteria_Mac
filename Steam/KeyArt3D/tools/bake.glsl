// Bake a model's shape into a tiled volume image: PASS 10 distance+material, 11 colour, 12 glow/gloss.
vec3 gradC(vec3 q){const vec2 e=vec2(1.,-1.)*.004;return normalize(e.xyy*mapC(q+e.xyy).x+e.yyx*mapC(q+e.yyx).x+e.yxy*mapC(q+e.yxy).x+e.xxx*mapC(q+e.xxx).x);}
void main(){
  vec2 fc=floor(gl_FragCoord.xy);
  float tx=floor(fc.x/NX),ty=floor(fc.y/NY);
  vec3 idx=vec3(fc.x-tx*NX,fc.y-ty*NY,ty*TX+tx);
  vec3 q=vec3(BX,BY,BZ)+idx*CELL;
  vec2 h=mapC(q);
#if PASS==10
  float v=clamp(h.x/RANGE*.5+.5,0.,1.)*65535.;float hi=floor(v/256.);
  O=vec4(hi/255.,(v-hi*256.)/255.,h.y*20./255.,1.);
#else
  vec3 s=q-gradC(q)*h.x;s-=gradC(s)*mapC(s).x;
  float m=mapC(s).y;
  gRdO=vec3(0.,0.,-1.);
  Mat M=Mat(BODY,.35,40.,.32,.5,vec3(0.),1.);
  if(m>1.5&&m<2.5) M=Mat(vec3(.96,.96,1.),.9,120.,.2,.15,vec3(0.),.5);
  else if(m>2.5&&m<3.5) M=Mat(vec3(.07,.05,.1),.7,70.,.1,0.,vec3(0.),.5);
  else if(m>3.5&&m<4.5) M=Mat(vec3(.3,.05,.1),.1,10.,.3,0.,vec3(0.),.15);
  else if(m>4.5&&m<5.5) M=Mat(vec3(1.,.6,.13),1.3,70.,.15,0.,vec3(0.),1.);
  else if(m>5.5&&m<6.5) M=Mat(EMIS,0.,10.,.5,0.,EMIS*1.6,0.);
  else if(m>6.5&&m<7.5) M=Mat(BODY2,.35,40.,.45,.5,vec3(0.),1.);
  else if(m>7.5&&m<8.5) M=Mat(vec3(.98,.95,.86),.5,60.,.35,.2,vec3(0.),.5);
  else if(m>8.5) M=Mat(vec3(.95,.42,.5),.5,40.,.4,.5,vec3(0.),.4);
  matC(s,m,M);
#if PASS==11
  O=vec4(sqrt(clamp(M.alb,0.,1.)),1.);
#else
  O=vec4(clamp(max(M.emis.r,max(M.emis.g,M.emis.b))*.5,0.,1.),clamp(M.spec*.5,0.,1.),M.sss,1.);
#endif
#endif
}
