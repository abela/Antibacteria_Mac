"""Render one 3D character (a raymarched signed-distance model) to a PNG with alpha, in headless Chrome."""
import subprocess, base64, os, io, sys, re, tempfile
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__))
DEF = dict(YAW=0.0, PITCH=0.0, DIST=9.0, CAMY=0.3, FOC=2.4, TAX=0.0, TAY=0.0, TAZ=0.0, KEYWARM=0.35, KEYINT=1.15, RIM2=0.6, GDX=.8, GDY=.62, GDZ=.5, HX=1.14, HY=.02, HZ=.78, AFX=-1., AFY=-.58, AFZ=.55,
           FLY=0., FLZ=0., FRY=0., FRZ=0., BOB=0., SQ=0., PH=0., PASS=0,
           GUN=1., MUG=0., MUGX=0., MUGY=0., MUGZ=0., MUGT=0., BLINK=0., LKX=.28, LKY=.08, MOUTH=1., BROW=0.)
HTML = '''<!DOCTYPE html><html><body><canvas id="c"></canvas><script id="fs" type="x">%s</script><script>
const c=document.getElementById('c');c.width=%d;c.height=%d;
const gl=c.getContext('webgl2',{preserveDrawingBuffer:true,antialias:false,premultipliedAlpha:false});
let err='';
function sh(t,s){const o=gl.createShader(t);gl.shaderSource(o,s);gl.compileShader(o);if(!gl.getShaderParameter(o,gl.COMPILE_STATUS))err+=gl.getShaderInfoLog(o);return o;}
const p=gl.createProgram();
gl.attachShader(p,sh(gl.VERTEX_SHADER,'#version 300 es\\nin vec2 a;void main(){gl_Position=vec4(a,0,1);}'));
gl.attachShader(p,sh(gl.FRAGMENT_SHADER,document.getElementById('fs').textContent.trim()));
gl.linkProgram(p);gl.useProgram(p);
const b=gl.createBuffer();gl.bindBuffer(gl.ARRAY_BUFFER,b);gl.bufferData(gl.ARRAY_BUFFER,new Float32Array([-1,-1,3,-1,-1,3]),gl.STATIC_DRAW);
gl.enableVertexAttribArray(0);gl.vertexAttribPointer(0,2,gl.FLOAT,false,0,0);
gl.uniform2f(gl.getUniformLocation(p,'R'),c.width,c.height);
gl.drawArrays(gl.TRIANGLES,0,3);gl.finish();
document.body.innerHTML='<pre id="o">'+(err?('ERR '+err.replace(/</g,'(')):c.toDataURL('image/png'))+'</pre>';
</script></body></html>'''

def shader(char, kw):
    d = dict(DEF); d.update(kw)
    s = '#version 300 es\nprecision highp float;\nuniform vec2 R;\nout vec4 O;\n'
    main = d.pop('MAIN', 'main.glsl')
    for k, v in d.items():
        s += '#define %s %s\n' % (k, v if isinstance(v, str) else (('%d' % v) if k in ('PASS', 'SET') else ('(%.5f)' % v)))
    for f in ('common.glsl', 'chars/%s.glsl' % char, main):
        s += open(os.path.join(HERE, f)).read() + '\n'
    return s

def render(char, out, size=1000, ss=2, raw=None, **kw):
    """size = output px (square or (w,h)); ss = supersampling."""
    w, h = (size, size) if isinstance(size, int) else size
    src = raw if raw is not None else shader(char, kw)
    tmp = tempfile.mkdtemp(prefix='r3d_')
    page = os.path.join(tmp, 'p.html')
    open(page, 'w').write(HTML % (src, w * ss, h * ss))
    r = subprocess.run(['google-chrome', '--headless=new', '--no-sandbox', '--use-angle=swiftshader', '--enable-unsafe-swiftshader',
                        '--virtual-time-budget=900000', '--dump-dom', 'file://' + page],
                       capture_output=True, text=True, timeout=900)
    m = re.search(r'<pre id="o">(.*?)</pre>', r.stdout, re.S)
    if not m:
        raise RuntimeError('no output: ' + r.stdout[:300] + r.stderr[-300:])
    t = m.group(1)
    if t.startswith('ERR'):
        raise RuntimeError(char + ': ' + t[:1500])
    im = Image.open(io.BytesIO(base64.b64decode(t.split(',', 1)[1]))).convert('RGBA')
    if ss > 1:
        im = im.resize((w, h), Image.LANCZOS)
    if out:
        im.save(out)
    return im

if __name__ == '__main__':
    ch = sys.argv[1]
    kw = {k.upper(): float(v) for k, v in (a.split('=') for a in sys.argv[3:])}
    size = int(kw.pop('SIZE', 600)); ss = int(kw.pop('SS', 2))
    if 'PASS' in kw: kw['PASS'] = int(kw['PASS'])
    render(ch, sys.argv[2], size=size, ss=ss, **kw)
    print('ok', sys.argv[2])
