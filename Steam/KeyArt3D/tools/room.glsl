// A clay arena on the microscope slide, seen by a tilted orthographic camera.
#define PI 3.14159265
const vec2 AH=vec2(15.,8.2);                          // arena half-size (world units)
float hash(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
float hash3(vec3 p){return fract(sin(dot(p,vec3(127.1,311.7,74.7)))*43758.5453);}
float noise(vec3 x){vec3 i=floor(x),f=fract(x);f=f*f*(3.-2.*f);
  return mix(mix(mix(hash3(i),hash3(i+vec3(1,0,0)),f.x),mix(hash3(i+vec3(0,1,0)),hash3(i+vec3(1,1,0)),f.x),f.y),
             mix(mix(hash3(i+vec3(0,0,1)),hash3(i+vec3(1,0,1)),f.x),mix(hash3(i+vec3(0,1,1)),hash3(i+vec3(1,1,1)),f.x),f.y),f.z);}
float smin(float a,float b,float k){float h=clamp(.5+.5*(b-a)/k,0.,1.);return mix(b,a,h)-k*h*(1.-h);}
float sdRR(vec2 p,vec2 b,float r){vec2 q=abs(p)-b+r;return length(max(q,0.))+min(max(q.x,q.y),0.)-r;}
float sdRC(vec3 p,vec3 a,vec3 b,float r1,float r2){vec3 ba=b-a;float l2=dot(ba,ba);float rr=r1-r2;float a2=l2-rr*rr;float il2=1./l2;
  vec3 pa=p-a;float y=dot(pa,ba);float z=y-l2;vec3 xv=pa*l2-ba*y;float x2=dot(xv,xv);float y2=y*y*l2;float z2=z*z*l2;float k=sign(rr)*rr*rr*x2;
  if(sign(z)*a2*z2>k)return sqrt(x2+z2)*il2-r2;if(sign(y)*a2*y2<k)return sqrt(x2+y2)*il2-r1;return (sqrt(x2*a2*il2)+y*rr)*il2-r1;}
float grid(vec2 p){p+=.12*(vec2(noise(vec3(p*.6,2.)),noise(vec3(p*.6,8.)))-.5);vec2 g=abs(fract(p/4.+.5)-.5)*4.;return min(g.x,g.y);}
float floorH(vec2 p){
  float h=.16*(noise(vec3(p*.3,1.))-.5)+.05*(noise(vec3(p*1.4,5.))-.5);
  float rr=sdRR(p,AH,2.6);
  h-=.07*smoothstep(.16,.02,grid(p))*step(rr,.5);     // the slide grid, pressed into the clay
  h+=smoothstep(1.5,6.,rr)*(.5*noise(vec3(p*.22,9.))-.1);  // lumpy ground outside the arena
  return h;}
vec3 gPeb;                                             // colour seed of the pebble we hit
vec2 map(vec3 p){
  float rr=sdRR(p.xz,AH,2.6);
  vec2 r=vec2((p.y-floorH(p.xz))*.75,1.);
  // the membrane wall: a hand-rolled roll of clay round the arena
  vec2 w=vec2(rr-1.,p.y-.7);
  float wall=length(max(abs(w)-vec2(.38,.7),0.))-.5;
  wall+=.2*(noise(p*.8)-.5)+.07*(noise(p*2.4)-.5);
  if(wall<r.x)r=vec2(wall,2.);
  // cilia standing on the wall
  if(p.y>.6){
    float ix=floor((p.x+1.5)/3.);float sx=p.x-ix*3.;float hx=hash(vec2(ix,sign(p.z)));
    if(abs(p.x)<AH.x-1.6){float zc=sign(p.z)*(AH.y+1.);float c=sdRC(vec3(sx,p.y,p.z-zc),vec3(0.,1.2,0.),vec3(.5*(hx-.5),2.2+.7*hx,sign(p.z)*.45),.4,.16);
      c=smin(c,wall,.3);if(c<r.x)r=vec2(c,2.);}
    float iz=floor((p.z+1.5)/3.);float sz=p.z-iz*3.;float hz=hash(vec2(iz,sign(p.x)+7.));
    if(abs(p.z)<AH.y-1.6){float xc=sign(p.x)*(AH.x+1.);float c=sdRC(vec3(p.x-xc,p.y,sz),vec3(0.,1.2,0.),vec3(sign(p.x)*.45,2.2+.7*hz,.5*(hz-.5)),.4,.16);
      c=smin(c,wall,.3);if(c<r.x)r=vec2(c,2.);}
  }
  if(rr>2.6){vec2 c0=floor(p.xz/6.);
    for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){vec2 c=c0+vec2(float(i),float(j));
      if(hash(c+50.)>.45){vec2 o=(c+.5)*6.+(vec2(hash(c+57.),hash(c+63.))-.5)*3.;float rad=.9+1.3*hash(c+53.);
        if(sdRR(o,AH,2.6)>2.6+rad*.6){float pb=length(vec3(p.x-o.x,(p.y-rad*.25)*1.15,p.z-o.y))-rad;pb+=.12*(noise(p*1.2)-.5);
          if(pb<r.x){r=vec2(pb,4.);gPeb=vec3(hash(c+21.),hash(c+33.),rad);}}}}}
  // pebbles and bubbles pressed into the floor
  if(p.y<.6&&rr<-.8){vec2 c0=floor(p.xz/3.);
    for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++){vec2 c=c0+vec2(float(i),float(j));float hs=hash(c);
      if(hs>.62){vec2 o=(c+.5)*3.+(vec2(hash(c+7.),hash(c+13.))-.5)*1.7;float rad=.14+.26*hash(c+3.);
        if(sdRR(o,AH,2.6)<-1.2){float pb=length(vec3(p.x-o.x,(p.y+rad*.3)*1.25,p.z-o.y))-rad;
          if(pb<r.x){r=vec2(pb,3.);gPeb=vec3(hash(c+21.),hash(c+33.),rad);}}}}}
  return r;}
vec3 nrm(vec3 p){vec3 n=vec3(0.);for(int i=0;i<4;i++){vec3 e=.5773*(2.*vec3(float(((i+3)>>1)&1),float((i>>1)&1),float(i&1))-1.);n+=e*map(p+.003*e).x;}return normalize(n);}
float shadow(vec3 ro,vec3 rd,float mx){float res=1.,t=.06;for(int i=0;i<60;i++){float h=map(ro+rd*t).x;res=min(res,7.*h/t);t+=clamp(h,.03,.4);if(res<.002||t>mx)break;}return clamp(res,0.,1.);}
float ao(vec3 p,vec3 n){float o=0.,s=1.;for(int i=1;i<=5;i++){float h=.09*float(i);o+=(h-map(p+n*h).x)*s;s*=.7;}return clamp(1.-1.4*o,0.,1.);}
vec3 tone(vec3 c){vec3 pc=c*(2.51*c+.03)/(c*(2.43*c+.59)+.14);float mx=max(c.r,max(c.g,c.b));float tm=mx*(2.51*mx+.03)/(mx*(2.43*mx+.59)+.14);
  c=mix(c*tm/max(mx,1e-4),pc,.3);return pow(clamp(c,0.,1.),vec3(1./2.2));}
void main(){
  vec2 sc=(gl_FragCoord.xy-.5*R)/R.x*VW;
  float ce=cos(ELEV),se=sin(ELEV);
  vec3 rd=vec3(0.,-se,-ce),up=vec3(0.,ce,-se);
  vec3 ro=vec3(sc.x,0.,CZ)+up*sc.y-rd*45.;
  float t=20.;vec2 h=vec2(1.,0.);bool hit=false;
  for(int i=0;i<200;i++){h=map(ro+rd*t);if(h.x<.002){hit=true;break;}t+=h.x*.85;if(t>90.)break;}
  vec3 col=vec3(.01,.015,.035);
  if(hit){
    vec3 p=ro+rd*t;vec3 seed=gPeb;vec3 n=nrm(p);
    // the thumb-worked surface of clay
    n=normalize(n+.16*(vec3(noise(p*2.2),0.,noise(p*2.2+9.1))-.5)+.1*(vec3(noise(p*11.),noise(p*11.+5.3),noise(p*11.+9.1))-.5)+.05*(vec3(noise(p*37.),noise(p*37.+2.),noise(p*37.+4.))-.5));
    float rr=sdRR(p.xz,AH,2.6);
    vec3 alb;float sheen=.12;
    if(h.y<1.5){
      float tile=hash(floor(p.xz/4.));
      alb=mix(vec3(.045,.075,.19),vec3(.055,.095,.23),tile);
      alb*=mix(.62,1.,smoothstep(.02,.2,grid(p.xz)));
      alb=mix(alb,vec3(.09,.15,.34),smoothstep(.55,.8,noise(vec3(p.xz*.5,3.)))*.5);
      if(rr>.3)alb=vec3(.02,.03,.07);
    }else if(h.y<2.5){
      alb=mix(vec3(.04,.1,.4),vec3(.08,.18,.58),noise(p*1.3));alb=mix(alb,vec3(.22,.4,.9),smoothstep(1.2,2.6,p.y));sheen=.3;
    }else if(h.y>3.5){
      alb=seed.x<.5?vec3(.16,.07,.3):(seed.x<.8?vec3(.05,.2,.26):vec3(.3,.08,.2));sheen=.3;
    }else{
      alb=seed.x<.4?vec3(.42,.22,.62):(seed.x<.7?vec3(.16,.5,.55):(seed.x<.9?vec3(.75,.3,.5):vec3(.95,.62,.16)));
      alb=mix(alb,vec3(.1,.16,.36),.25);sheen=.3;}
    vec3 L1=normalize(vec3(-.72,.56*ce+.42*se,-.56*se+.42*ce));       // the same key light the characters are lit by
    vec3 C1=vec3(1.,.88,.7)*.3;
    vec3 lp=vec3(0.,17.,1.5)-p;float ld=length(lp);lp/=ld;
    float pool=exp(-dot(p.xz,p.xz*vec2(1.,2.2))/85.);                 // the lamp's pool of light
    vec3 CL=vec3(.5,.68,1.)*(.1+.95*pool);
    float occ=ao(p,n);float sh=shadow(p+n*.02,L1,9.);
    float d1=max(dot(n,L1),0.);float dl=max(dot(n,lp),0.);
    vec3 hemi=mix(vec3(.012,.018,.045),vec3(.035,.06,.15),n.y*.5+.5);
    col=alb*(hemi*occ+C1*d1*mix(.25,1.,sh)+CL*dl*occ);
    vec3 hv=normalize(L1-rd);col+=C1*sheen*pow(max(dot(n,hv),0.),14.)*sh;
    vec3 hl=normalize(lp-rd);col+=CL*sheen*.6*pow(max(dot(n,hl),0.),20.);
    col+=vec3(.45,.65,1.)*pow(1.-max(dot(n,-rd),0.),3.)*.22*step(1.5,h.y)*occ;   // blue rim on the wall and pebbles
    if(rr>1.6)col*=exp(-(rr-1.6)*.16);                          // the world fades out past the wall
  }
  O=vec4(tone(col),1.);
}
