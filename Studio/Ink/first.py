"""三羊开泰 pressure curves. Run python Studio/Ink/first.py [--check].
Coordinates use a 100-unit square, with pressure measured across the nib.
No font extraction, textures or runtime Python dependencies.
"""
from pathlib import Path
from math import hypot
import struct
import sys


def bake():
    strokes = []

    def pen(*points):
        # Same pressure-aware Catmull-Rom sampling as brush.py, using the standard library.
        pts = (points[0], *points, points[-1])
        line = []
        for a, b, c, d in zip(pts, pts[1:], pts[2:], pts[3:]):
            n = max(3, round(hypot(c[0]-b[0], c[1]-b[1])*1.22))
            for i in range(n):
                t = i/n
                line.append(tuple(y + .5*t*((z-x) + t*((2*x-5*y+4*z-w)
                                  + t*(-x+3*y-3*z+w))) for x, y, z, w in zip(a,b,c,d)))
        line.append(points[-1])
        strokes.append((letter, line))

    # 三. The three pen tips are the actual roots of the moving silk bundles.
    letter = 0
    pen((10,22,.15),(18,23,7.7),(32,20,7.8),(58,16,7.2),(76,13,9.4),(82,14,9.5),(89,17,.16))
    pen((16,51,.15),(24,52,7.6),(41,49,7.2),(62,45,7.8),(72,44,9.3),(81,47,.14))
    pen((-1,84,.15),(8,86,10.2),(26,83,9.5),(48,80,8.3),(73,78,8.8),(87,78,11.1),(95,81,9.6),(101,85,.17))

    # 羊. Pair of opposing flourishes above a strong, tapered centre.
    letter = 1
    pen((19,4,.18),(29,7,6.6),(36,13,10.7),(38,19,8.6),(37,24,.18))
    pen((69,1,.18),(72,7,10.4),(66,14,9.1),(58,21,5.6),(52,25,.1))
    pen((8,31,.15),(17,32,7.8),(42,29,6.5),(68,25,6.9),(82,23,8.7),(92,26,.12))
    pen((16,51,.1),(24,52,6.6),(43,49,6.6),(66,46,6.8),(76,45,8.3),(84,47,.13))
    pen((1,73,.12),(11,74,8.2),(30,71,7.3),(56,68,6.7),(81,65,7.2),(91,66,9.3),(100,70,.18))
    pen((45,27,.3),(51,33,10.8),(51,46,9.3),(50,71,9.5),(49,88,8.9),(47,96,5.2),(45,102,.1))

    # 开. Balance the curving sweep on the left with a firmer right upright.
    letter = 2
    pen((7,18,.1),(17,20,8.8),(37,17,7.5),(64,13,7.2),(78,10,9.5),(91,14,.16))
    pen((-1,51,.1),(8,53,9.2),(31,49,7.6),(57,46,7.1),(80,43,7.6),(91,43,10.4),(100,47,.1))
    pen((26,18,.15),(34,24,10.8),(33,42,9.2),(31,60,9.3),(25,74,8.1),(16,85,5.6),(2,94,.1))
    pen((60,14,.15),(67,21,10.8),(66,36,9.6),(66,65,10.1),(66,86,9.6),(64,95,5.3),(62,100,.1))

    # 泰. Leave a wedge of air on both sides of the lower water radical.
    letter = 3
    pen((14,17,.1),(22,18,5.8),(50,15,5.9),(73,12,6.8),(82,14,.1))
    pen((19,30,.16),(25,31,5.3),(55,27,5.4),(70,26,6.6),(78,27,.1))
    pen((5,44,.12),(16,45,6.1),(46,41,5.6),(76,38,5.9),(87,38,7.2),(94,40,.16))
    pen((44,0,.1),(51,5,9.7),(49,16,8.1),(43,33,7.5),(35,48,7.1),(21,61,6.2),(1,70,.1))
    pen((57,39,.1),(64,45,5.4),(74,52,7.1),(88,58,10.4),(101,59,.12))
    pen((44,48,.16),(51,53,8.5),(51,72,7.7),(50,89,8.1),(47,95,8.3),(34,86,.12))
    pen((28,61,.14),(36,63,6.8),(39,68,6.9),(39,71,.16))
    pen((12,84,.12),(20,85,9.3),(29,81,7.6),(44,73,.1))
    pen((68,57,.1),(70,62,7.4),(64,68,6.2),(55,72,.16))
    pen((55,73,.13),(68,77,5.8),(80,83,9.2),(86,90,8.6),(88,94,.1))

    out = bytearray(struct.pack('<i', len(strokes)))
    for char, line in strokes:
        out.extend(struct.pack('<ii', char, len(line)))
        for x, y, pressure in line:
            py = (50-y)*3.85 + (12, 15, 14, 14)[char]
            px = (x-50)*3.59 + (-625,-210,205,614)[char] + py*.034
            out.extend(struct.pack('<fff', px, py, max(.08,pressure)*3.78))
    return out


if __name__ == '__main__':
    path = Path(__file__).resolve().parents[2]/'Assets/Resources/FirstBrush.bytes'
    data = bake()
    if '--check' in sys.argv:
        if path.read_bytes() != data:
            raise SystemExit('FirstBrush.bytes differs from the pressure curves')
    else:
        path.write_bytes(data)
    print('FirstBrush.bytes', len(data), 'bytes')
