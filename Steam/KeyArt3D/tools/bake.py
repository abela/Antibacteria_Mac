"""Turn a code-made 3D model into a real low-poly mesh: coarse body + fine details, with colours, smooth normals and baked AO."""
import os, sys, math, base64, io, re, subprocess, tempfile, struct, numpy as np
from scipy import ndimage as ndi
from PIL import Image
import r3d
RANGE = 0.3

def volume(char, box, cell, SET, passes=(10, 11, 12), **kw):
    (x0, y0, z0), (x1, y1, z1) = box
    nx, ny, nz = [int(math.ceil((b - a) / cell)) + 1 for a, b in ((x0, x1), (y0, y1), (z0, z1))]
    tx = int(math.ceil(math.sqrt(nz))); ty = int(math.ceil(nz / tx))
    out = {}
    for ps in passes:
        im = r3d.render(char, None, size=(nx * tx, ny * ty), ss=1, MAIN='bake.glsl', PASS=ps, SET=SET, NX=nx, NY=ny, TX=tx,
                        CELL=cell, BX=x0, BY=y0, BZ=z0, RANGE=RANGE, **kw)
        a = np.flipud(np.asarray(im)).astype(np.float32)
        v = a.reshape(ty, ny, tx, nx, 4).transpose(0, 2, 1, 3, 4).reshape(ty * tx, ny, nx, 4)[:nz]
        out[ps] = v
    r = dict(origin=np.array([x0, y0, z0], np.float32), cell=cell)
    if 10 in out: r['d'] = ((out[10][..., 0] * 256 + out[10][..., 1]) / 65535 - .5) * 2 * RANGE
    if 11 in out: r['alb'] = (out[11][..., :3] / 255) ** 2
    if 12 in out: r['aux'] = out[12][..., :3] / 255
    return r

def sample(vol, arr, pos, order=1):
    c = ((pos - vol['origin']) / vol['cell'])[:, ::-1].T                 # -> (z,y,x)
    if arr.ndim == 3: return ndi.map_coordinates(arr, c, order=order, mode='nearest')
    return np.stack([ndi.map_coordinates(arr[..., i], c, order=order, mode='nearest') for i in range(arr.shape[-1])], 1)

def surface_nets(vol):
    d = vol['d']; nz, ny, nx = d.shape; neg = d < 0
    def corner(a, i, j, k): return a[i:nz - 1 + i, j:ny - 1 + j, k:nx - 1 + k]
    cnt = sum(corner(neg, i, j, k).astype(np.int8) for i in (0, 1) for j in (0, 1) for k in (0, 1))
    active = (cnt > 0) & (cnt < 8)
    vid = -np.ones(active.shape, np.int64); vid[active] = np.arange(int(active.sum()))
    acc = np.zeros(active.shape + (3,), np.float32); num = np.zeros(active.shape, np.float32)
    C = [(0, 0, 0), (0, 0, 1), (0, 1, 0), (0, 1, 1), (1, 0, 0), (1, 0, 1), (1, 1, 0), (1, 1, 1)]
    for a in C:
        for b in C:
            if b <= a or sum(abs(x - y) for x, y in zip(a, b)) != 1: continue
            da, db = corner(d, *a), corner(d, *b); m = (da < 0) != (db < 0)
            t = np.where(m, da / (da - db + 1e-12), 0)
            pa, pb = np.array(a[::-1], np.float32), np.array(b[::-1], np.float32)
            acc += m[..., None] * (pa + t[..., None] * (pb - pa)); num += m
    zz, yy, xx = np.nonzero(active)
    pos = (np.stack([xx, yy, zz], 1) + acc[active] / num[active][:, None]) * vol['cell'] + vol['origin']
    quads = []
    for ax in range(3):                                                    # edges along x, y, z
        sl0 = [slice(1, nz - 1), slice(1, ny - 1), slice(1, nx - 1)]; sl1 = list(sl0)
        a3 = 2 - ax                                                        # array axis of this direction
        sl0[a3] = slice(0, d.shape[a3] - 1); sl1[a3] = slice(1, d.shape[a3])
        m = neg[tuple(sl0)] != neg[tuple(sl1)]
        idx = list(np.nonzero(m))
        for o in range(3):
            if o != a3: idx[o] = idx[o] + 1
        o1, o2 = [o for o in range(3) if o != a3]
        def cell(du, dv):
            i = [idx[0].copy(), idx[1].copy(), idx[2].copy()]; i[o1] -= du; i[o2] -= dv
            return vid[i[0], i[1], i[2]]
        quads.append(np.stack([cell(1, 1), cell(0, 1), cell(0, 0), cell(1, 0)], 1))
    q = np.concatenate(quads)
    q = q[(q >= 0).all(1)]
    return pos.astype(np.float32), q

def build(char, box, cell_c=.09, cell_f=.04, **kw):
    full = volume(char, box, cell_c, 0, passes=(10,), **kw)
    parts = []
    for SET, cell in ((1, cell_c), (2, cell_f)):
        v = volume(char, box, cell, SET, passes=(10,), **kw)
        cv = volume(char, box, cell_f, SET, passes=(11, 12), **kw)          # colours always at the fine resolution
        pos, q = surface_nets(v)
        g = np.stack(np.gradient(v['d'], v['cell']), -1)[..., ::-1]          # (x,y,z) gradient
        n = sample(v, g, pos); n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-9
        # consistent winding: face normals must agree with the outward gradient
        fn = np.cross(pos[q[:, 1]] - pos[q[:, 0]], pos[q[:, 2]] - pos[q[:, 0]]); ctr = pos[q].mean(1)
        bad = (fn * sample(v, g, ctr)).sum(1) < 0; q[bad] = q[bad][:, ::-1]
        if SET == 2:                                                        # drop detail faces buried inside the body
            keep = sample(full, full['d'], ctr) > -.05; q = q[keep]
            pos = pos + n * .006                                            # sit just above the coarse surface
        col = sample(cv, cv['alb'], pos); aux = sample(cv, cv['aux'], pos)
        ao = np.zeros(len(pos), np.float32)
        for h, w in ((.06, 1.), (.12, .8), (.2, .6), (.28, .45)):
            ao += w * np.clip(h - sample(full, full['d'], pos + n * h), 0, None) / h
        ao = np.clip(1 - .42 * ao, .25, 1)
        parts.append((pos, n, col, ao, aux, q))
    print('quads coarse/fine:', len(parts[0][5]), len(parts[1][5]))
    off = 0; P, N, Cc, A, X, Q = [], [], [], [], [], []
    for pos, n, col, ao, aux, q in parts:
        used = np.unique(q); remap = -np.ones(len(pos), np.int64); remap[used] = np.arange(len(used))
        P.append(pos[used]); N.append(n[used]); Cc.append(col[used]); A.append(ao[used]); X.append(aux[used]); Q.append(remap[q] + off); off += len(used)
    return dict(pos=np.concatenate(P), nrm=np.concatenate(N), col=np.concatenate(Cc), ao=np.concatenate(A), aux=np.concatenate(X), quads=np.concatenate(Q))

VIEW = '''<!DOCTYPE html><html><body><canvas id="c"></canvas><script>
const W=%d,H=%d,c=document.getElementById('c');c.width=W;c.height=H;
const gl=c.getContext('webgl2',{preserveDrawingBuffer:true,antialias:false,premultipliedAlpha:false});
const f32=s=>new Float32Array(Uint8Array.from(atob(s),x=>x.charCodeAt(0)).buffer),u32=s=>new Uint32Array(Uint8Array.from(atob(s),x=>x.charCodeAt(0)).buffer);
const V=f32("%s"),I=u32("%s"),L=u32("%s");let err='';
function sh(t,s){const o=gl.createShader(t);gl.shaderSource(o,s);gl.compileShader(o);if(!gl.getShaderParameter(o,gl.COMPILE_STATUS))err+=gl.getShaderInfoLog(o);return o;}
const vs=`#version 300 es
in vec3 p;in vec3 n;in vec4 c;in vec2 u;uniform mat3 Rm;uniform vec3 T;uniform float S;uniform float push;out vec3 vn;out vec4 vc;out vec2 vu;
void main(){vec3 q=Rm*p+T;vn=Rm*n;vc=c;vu=u;gl_Position=vec4(q.x*S*float(%d)/float(%d),q.y*S,-q.z*.15-push,1.);}`;
const fs=`#version 300 es
precision highp float;in vec3 vn;in vec4 vc;in vec2 vu;uniform float wire;out vec4 O;
vec3 tone(vec3 c){vec3 pc=c*(2.51*c+.03)/(c*(2.43*c+.59)+.14);float mx=max(c.r,max(c.g,c.b));float tm=mx*(2.51*mx+.03)/(mx*(2.43*mx+.59)+.14);c=mix(c*tm/max(mx,1e-4),pc,.3);return pow(clamp(c,0.,1.),vec3(1./2.2));}
void main(){if(wire>.5){O=vec4(.05,.08,.2,1.);return;}
 vec3 n=normalize(vn),rd=vec3(0.,0.,-1.),alb=vc.rgb;float occ=vc.a,spec=vu.y*2.;
 vec3 L1=normalize(vec3(-.72,.56,.42)),C1=vec3(1.,.8,.52)*1.3,L2=normalize(vec3(.55,.6,-.58)),C2=vec3(.55,.72,1.)*2.3,L3=normalize(vec3(-.75,.1,-.65)),C3=vec3(1.,.35,.65)*.6;
 float w=.38,d1=clamp((dot(n,L1)+w)/(1.+w),0.,1.),ndv=clamp(dot(n,-rd),0.,1.);
 vec3 hemi=mix(vec3(.02,.028,.07),vec3(.065,.1,.24),n.y*.5+.5);
 vec3 col=alb*(hemi*occ*1.15+C1*d1*mix(.55,1.,occ));
 col+=.5*alb*alb*C1*.3*smoothstep(-.75,.1,dot(n,L1))*(1.-d1)*occ;
 col+=alb*C2*max(dot(n,L2),0.)*.4;float fr=pow(1.-ndv,3.);
 col+=mix(alb,vec3(1.),.5)*C2*fr*smoothstep(-.25,.5,dot(n,L2))*.9*occ;
 col+=mix(alb,vec3(1.),.3)*C3*pow(1.-ndv,2.5)*smoothstep(0.,.7,dot(n,L3));
 vec3 h1=normalize(L1-rd);float nh=max(dot(n,h1),0.);col+=C1*spec*(pow(nh,45.)+.8*pow(nh,400.))*occ;
 col+=alb*vu.x*3.;O=vec4(tone(col),1.);}`;
const pr=gl.createProgram();gl.attachShader(pr,sh(gl.VERTEX_SHADER,vs));gl.attachShader(pr,sh(gl.FRAGMENT_SHADER,fs));
['p','n','c','u'].forEach((a,i)=>gl.bindAttribLocation(pr,i,a));gl.linkProgram(pr);gl.useProgram(pr);
const vb=gl.createBuffer();gl.bindBuffer(gl.ARRAY_BUFFER,vb);gl.bufferData(gl.ARRAY_BUFFER,V,gl.STATIC_DRAW);
[[3,0],[3,12],[4,24],[2,40]].forEach((a,i)=>{gl.enableVertexAttribArray(i);gl.vertexAttribPointer(i,a[0],gl.FLOAT,false,48,a[1]);});
const yaw=%f,pit=%f,cy=Math.cos(yaw),sy=Math.sin(yaw),cp=Math.cos(pit),sp=Math.sin(pit);
gl.uniformMatrix3fv(gl.getUniformLocation(pr,'Rm'),false,[cy,sy*sp,-sy*cp, 0,cp,sp, sy,-cy*sp,cy*cp]);
gl.uniform3f(gl.getUniformLocation(pr,'T'),%f,%f,0);gl.uniform1f(gl.getUniformLocation(pr,'S'),%f);
gl.enable(gl.DEPTH_TEST);gl.clearColor(0,0,0,0);gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);
const ib=gl.createBuffer();gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER,ib);gl.bufferData(gl.ELEMENT_ARRAY_BUFFER,I,gl.STATIC_DRAW);
gl.uniform1f(gl.getUniformLocation(pr,'wire'),0);gl.uniform1f(gl.getUniformLocation(pr,'push'),0);gl.drawElements(gl.TRIANGLES,I.length,gl.UNSIGNED_INT,0);
if(%d){const lb=gl.createBuffer();gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER,lb);gl.bufferData(gl.ELEMENT_ARRAY_BUFFER,L,gl.STATIC_DRAW);
gl.uniform1f(gl.getUniformLocation(pr,'wire'),1);gl.uniform1f(gl.getUniformLocation(pr,'push'),.002);gl.drawElements(gl.LINES,L.length,gl.UNSIGNED_INT,0);}
gl.finish();document.body.innerHTML='<pre id="o">'+(err?('ERR '+err):c.toDataURL('image/png'))+'</pre>';
</script></body></html>'''

def preview(m, size=700, yaw=0., pitch=0., wire=False, tx=-.25, ty=.1, scale=.42, ss=2):
    v = np.concatenate([m['pos'], m['nrm'], m['col'], m['ao'][:, None], m['aux'][:, :2]], 1).astype(np.float32)
    q = m['quads']; tri = np.concatenate([q[:, [0, 1, 2]], q[:, [0, 2, 3]]]).astype(np.uint32)
    ln = np.concatenate([q[:, [0, 1]], q[:, [1, 2]], q[:, [2, 3]], q[:, [3, 0]]]).astype(np.uint32)
    b = lambda a: base64.b64encode(a.tobytes()).decode()
    W = H = size * ss
    html = VIEW % (W, H, b(v), b(tri), b(ln), H, W, yaw, pitch, tx, ty, scale, 1 if wire else 0)
    tmp = tempfile.mkdtemp(prefix='mv_'); page = os.path.join(tmp, 'p.html'); open(page, 'w').write(html)
    r = subprocess.run(['google-chrome', '--headless=new', '--no-sandbox', '--use-angle=swiftshader', '--enable-unsafe-swiftshader',
                        '--virtual-time-budget=900000', '--dump-dom', 'file://' + page], capture_output=True, text=True, timeout=600)
    t = re.search(r'<pre id="o">(.*?)</pre>', r.stdout, re.S).group(1)
    if t.startswith('ERR'): raise RuntimeError(t[:800])
    return Image.open(io.BytesIO(base64.b64decode(t.split(',', 1)[1]))).convert('RGBA').resize((size, size), Image.LANCZOS)

HERO_BOX = ((-1.6, -1.45, -1.1), (2.1, 1.1, 1.5))
if __name__ == '__main__':
    m = build('hero', HERO_BOX, KEYWARM=1.)
    np.savez_compressed('out/hero_mesh.npz', **m)
    print('verts', len(m['pos']), 'tris', len(m['quads']) * 2)
    S = 560; sheet = Image.new('RGB', (S * 3, S), (9, 14, 28))
    ref = r3d.render('hero', None, size=S, ss=2, TAX=.25, TAY=-.1, DIST=11.4, CAMY=0., KEYWARM=1., KEYINT=1.3, YAW=.5, PITCH=-.3)
    a = preview(m, S, yaw=.5, pitch=.3); w = preview(m, S, yaw=.5, pitch=.3, wire=True)
    for i, im in enumerate((ref, a, w)): sheet.paste(im, (i * S, 0), im)
    sheet.save('/tmp/mesh_hero.png'); print('saved')
