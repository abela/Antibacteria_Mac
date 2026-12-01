"""Prototype of ClayArm (ClayHouse.cs): move the mug arm of a baked sitting mesh smoothly. python3 arm.py -> /tmp/arm.png"""
import sys, numpy as np
from PIL import Image
from pv import load
import bake
S = np.array([-.8, -.1, .2]); OFF = np.array([-.3, .08, -.07])
F0 = np.array([-.8, -.42, .98]); M0 = np.array([-.59, -.32, 1.21]); E0 = (S + F0) / 2 + OFF
M1 = np.array([-.06, -.1, 1.22]); F1 = F0 + (M1 - M0); E1 = (S + F1) / 2 + OFF; TILT = .62
def seg(p, a, b):
    pa = p - a; ba = b - a; h = np.clip((pa @ ba) / (ba @ ba), 0, 1); return np.linalg.norm(pa - h[:, None] * ba, axis=1), h
def sstep(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def rig(m):
    q = m['pos'] - np.array([0, 1.32, 0])
    k0 = np.linalg.norm(q / np.array([1., .94, .95]), axis=1)
    d1, h1 = seg(q, S, E0); d2, h2 = seg(q, E0, F0); df = np.linalg.norm(q - F0, axis=1)
    ml = q - M0; rad = np.hypot(ml[:, 0], ml[:, 2])
    mug = (np.abs(ml[:, 1]) < .28) & ((rad < .29) | ((ml[:, 0] < 0) & (np.abs(ml[:, 2]) < .1) & (rad < .46))) & (k0 > 1.04)
    fore = ((d2 < .17) | (df < .24)) & ~mug & (k0 > 1.03)
    upper = (d1 < .23) & ~fore & ~mug
    return dict(mug=mug, fore=fore, upper=upper, h1=h1 * sstep(.23, .15, d1), h2=h2)
def pose(m, r, u):
    e = u * u * (3 - 2 * u); a = TILT * e * e
    E = E0 + (E1 - E0) * e; F = F0 + (F1 - F0) * e; M = M0 + (M1 - M0) * e + np.array([0, .05, .05]) * np.sin(np.pi * e)
    pos = m['pos'].copy(); nrm = m['nrm'].copy()
    pos[r['upper']] += (r['h1'][r['upper']])[:, None] * (E - E0)
    h2 = r['h2'][r['fore']][:, None]; pos[r['fore']] += (E - E0) * (1 - h2) + (F - F0 + (M - (M0 + (M1 - M0) * e))) * h2
    c, s = np.cos(a), np.sin(a)
    def R(v): o = v.copy(); o[:, 1] = c * v[:, 1] + s * v[:, 2]; o[:, 2] = -s * v[:, 1] + c * v[:, 2]; return o
    q = pos[r['mug']] - np.array([0, 1.32, 0]) - M0
    pos[r['mug']] = M + R(q) + np.array([0, 1.32, 0]); nrm[r['mug']] = R(nrm[r['mug']])
    return dict(m, pos=pos, nrm=nrm)
if __name__ == '__main__':
    m = load('out/meshes/hero_sit_0.claymesh'); r = rig(m)
    print('verts', len(m['pos']), 'mug', r['mug'].sum(), 'fore', r['fore'].sum(), 'upper', r['upper'].sum())
    us = [0., .35, .7, 1.]; S_ = 420
    sh = Image.new('RGB', (S_ * len(us), S_ * 2), (9, 14, 28))
    for i, u in enumerate(us):
        mm = pose(m, r, u)
        for j, (yaw, pit) in enumerate(((.1, .2), (-.75, .25))):
            im = bake.preview(mm, S_, yaw=yaw, pitch=pit, tx=0., ty=-.35, scale=.4); sh.paste(im, (i * S_, j * S_), im)
    sh.save('/tmp/arm.png'); print('saved')
