"""Preview baked .claymesh files as a sheet: python3 pv.py out.png name [name ...] [yaw=.3 pitch=.3 size=420 scale=.36 ty=0 cols=4 dir=out/meshes]"""
import sys, struct, numpy as np
from PIL import Image, ImageDraw
import bake

def load(path):
    b = open(path, 'rb').read(); nv, ni = struct.unpack('<ii', b[4:12]); o = 12
    pos = np.frombuffer(b, '<f4', nv * 3, o).reshape(nv, 3).copy(); o += nv * 12
    nrm = np.frombuffer(b, '<f4', nv * 3, o).reshape(nv, 3).copy(); o += nv * 12
    col = np.frombuffer(b, np.uint8, nv * 4, o).reshape(nv, 4).astype(np.float32) / 255; o += nv * 4
    uv = np.frombuffer(b, '<f4', nv * 2, o).reshape(nv, 2).copy(); o += nv * 8
    tri = np.frombuffer(b, '<u4', ni, o).reshape(-1, 3).astype(np.int64)
    pos[:, 0] *= -1; nrm[:, 0] *= -1
    q = np.stack([tri[:, 0], tri[:, 2], tri[:, 1], tri[:, 1]], 1)
    aux = np.zeros((nv, 3), np.float32); aux[:, :2] = uv
    return dict(pos=pos, nrm=nrm, col=col[:, :3] ** 2, ao=col[:, 3], aux=aux, quads=q)

if __name__ == '__main__':
    out = sys.argv[1]; names = [a for a in sys.argv[2:] if '=' not in a]
    kw = dict(yaw=.3, pitch=.3, size=420, scale=.36, ty=-.35, tx=0., cols=4, dir='out/meshes')
    for a in sys.argv[2:]:
        if '=' in a:
            k, v = a.split('='); kw[k] = v if k == 'dir' else float(v)
    S = int(kw['size']); cols = int(kw['cols']); rows = (len(names) + cols - 1) // cols
    sh = Image.new('RGB', (S * min(cols, len(names)), (S + 18) * rows), (9, 14, 28)); d = ImageDraw.Draw(sh)
    for i, n in enumerate(names):
        m = load('%s/%s.claymesh' % (kw['dir'], n))
        im = bake.preview(m, S, yaw=kw['yaw'], pitch=kw['pitch'], tx=kw['tx'], ty=kw['ty'], scale=kw['scale'])
        x, y = (i % cols) * S, (i // cols) * (S + 18)
        sh.paste(im, (x, y), im); d.text((x + 6, y + S + 2), '%s  %d tris' % (n, len(m['quads'])), fill=(230, 230, 200))
    sh.save(out); print('saved', out, sh.size)
