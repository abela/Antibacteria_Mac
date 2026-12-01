// Background: inside a vessel at night. Lamp pool, light shafts, drifting cells out of focus.
float hash(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
float vn(vec2 x){vec2 i=floor(x),f=fract(x);f=f*f*(3.-2.*f);return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y);}
float fbm(vec2 p){float a=.5,s=0.;for(int i=0;i<5;i++){s+=a*vn(p);p=p*2.03+7.1;a*=.5;}return s;}
void main(){
  vec2 uv=(gl_FragCoord.xy-.5*R)/R.y;float asp=R.x/R.y;
  vec2 c=uv-vec2(CX,CY);float r=length(c*vec2(.75,1.));
  vec3 col=mix(vec3(.022,.034,.075),vec3(.04,.07,.165),smoothstep(-.5,.55,uv.y));
  col+=vec3(.06,.13,.36)*exp(-r*r*4.5)*POOL;
  col+=vec3(.28,.08,.3)*exp(-r*r*11.)*.3*POOL;
  // shafts of lamp light from above
  vec2 src=vec2(CX+.05,1.25);vec2 d=uv-src;float an=atan(d.x,-d.y);
  float sh=pow(vn(vec2(an*9.+SEED,1.3)),2.)*.6+pow(vn(vec2(an*23.+SEED,7.7)),3.)*.5;
  col+=vec3(.12,.24,.6)*sh*smoothstep(1.9,.5,length(d))*.5*POOL;
  // far cells, out of focus
  for(int i=0;i<34;i++){float fi=float(i)+SEED*13.;
    vec2 pos=vec2((hash(vec2(fi,1.))-.5)*asp*1.1,hash(vec2(fi,2.))-.5);
    float rad=.02+.07*pow(hash(vec2(fi,3.)),2.);float dd=length(uv-pos);
    float disc=smoothstep(rad,rad*.7,dd);float ring=smoothstep(rad,rad*.86,dd)*smoothstep(rad*.72,rad*.95,dd);
    vec3 bc=mix(vec3(.2,.34,.8),vec3(.5,.22,.6),step(.7,hash(vec2(fi,4.))));
    col+=bc*(disc*.12+ring*.14)*(.4+.6*hash(vec2(fi,5.)));}
  // the vessel wall closing in at the edges
  vec2 wv=uv*vec2(1.25/asp,1.3);float wd=length(wv)+.22*(fbm(uv*2.2+SEED)-.5)+.08*fbm(uv*4.+3.);
  float w=smoothstep(.5,.72,wd);
  vec3 wall=vec3(.014,.022,.05)+vec3(.02,.035,.09)*fbm(uv*3.5+SEED)*(1.-smoothstep(.72,1.,wd));
  col=mix(col,wall,w*.92);
  col+=vec3(.1,.2,.55)*smoothstep(.46,.53,wd)*(1.-smoothstep(.53,.66,wd))*.16*fbm(uv*5.+SEED*3.);
  // specks
  for(int i=0;i<70;i++){float fi=float(i)+SEED*31.;vec2 pos=vec2((hash(vec2(fi,7.))-.5)*asp,hash(vec2(fi,8.))-.5);
    col+=vec3(.55,.72,1.)*smoothstep(.004,.0,length(uv-pos))*.5*hash(vec2(fi,9.));}
  O=vec4(clamp(col,0.,1.),1.);
}
