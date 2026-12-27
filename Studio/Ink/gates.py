"""五福临门 pressure curves. Run python Studio/Ink/gates.py [--check].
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

    # 五 — the lifted second horizontal leads into the heavy foot.
    letter = 0
    pen((13,19,.15),(21,20,7.4),(44,16,6.9),(69,11,7.5),(77,12,9.3),(85,15,.15))
    pen((42,16,.25),(47,22,11),(44,35,10.6),(36,62,9.1),(28,84,7),(24,88,.12))
    pen((11,48,.16),(19,49,7.4),(40,45,6.2),(61,41,7),(70,40,10.6),
        (74,44,10.7),(70,56,10),(64,76,9),(62,82,.18))
    pen((1,87,.16),(10,88,8.3),(31,84,7.5),(66,80,7.4),(84,79,9.5),(92,81,10.4),(100,85,.15))

    # 福 — repeat the hand from the fourth award with the weight of the gate inscription.
    letter = 1
    pen((17,7,.2),(25,9,7),(29,14,8.1),(29,19,.25))
    pen((3,30,.1),(10,31,6.5),(25,26,6.2),(31,26,7.5),(28,33,8),(17,48,6.2),(2,61,.12))
    pen((19,47,.3),(22,53,7.7),(21,74,7.7),(20,88,7.4),(18,94,.25))
    pen((23,45,.1),(31,48,5.8),(35,52,6.4),(36,57,.14))
    pen((38,14,.1),(46,15,6),(66,11,5.3),(82,9,7),(90,10,.1))
    pen((45,24,.1),(49,28,6.4),(51,40,6.4),(50,45,.14))
    pen((49,26,.1),(57,25,4.8),(73,22,5.1),(79,24,8.6),(76,30,7.4),(72,39,6),(70,41,.1))
    pen((51,41,.1),(59,40,5.4),(71,38,5.3),(78,39,.15))
    pen((37,52,.1),(41,56,7.6),(43,73,7.7),(44,85,6.8),(43,91,.3))
    pen((41,54,.1),(51,53,5.4),(74,50,5.1),(84,50,6.2),(89,55,9.4),(87,72,9),(83,85,9),(79,91,.15))
    pen((60,52,.2),(64,58,7.5),(62,79,6.7),(61,83,.2))
    pen((43,69,.2),(50,68,4.5),(69,65,5.6),(80,66,.2))
    pen((43,85,.2),(52,84,5.8),(74,82,5.4),(83,83,5.1),(87,84,.1))

    # 临 — two stepped uprights, a tilted brush and an open lower enclosure.
    letter = 2
    pen((6,28,.16),(11,34,8.8),(10,57,8.2),(9,73,7.1),(7,80,.2))
    pen((19,7,.18),(26,13,10.1),(25,34,8.4),(24,65,8.9),(23,88,7.3),(21,98,.1))
    pen((48,3,.17),(53,10,10.3),(48,21,8.4),(40,33,6.6),(30,44,.1))
    pen((44,25,.12),(51,25,6.4),(67,22,6.2),(84,18,8),(93,20,.14))
    pen((54,31,.13),(63,34,6.7),(71,40,8.8),(72,46,.12))
    pen((35,50,.15),(40,55,8.2),(42,72,8.1),(43,87,8),(42,94,.18))
    pen((40,54,.18),(54,53,5.8),(73,50,5.5),(84,49,7.9),(89,53,10),(87,65,9.8),
        (84,83,9.6),(81,91,6.7),(79,94,.2))
    pen((60,53,.13),(64,59,8),(63,76,7.5),(62,85,.11))
    pen((42,88,.12),(50,87,6.2),(69,85,6.4),(81,85,7.2),(86,87,.1))

    # 门 — tall lacquer posts with a broad return at the foot of the hook.
    letter = 3
    pen((12,3,.18),(24,7,8.2),(32,14,11),(33,21,.1))
    pen((7,23,.13),(13,31,10.8),(13,54,9.5),(12,76,10.3),(10,91,7.9),(8,97,.1))
    pen((35,19,.17),(43,20,7.7),(65,16,7.4),(80,13,9.4),(87,17,12),(86,33,10.3),
        (86,62,10.4),(86,81,11.3),(83,90,11.6),(77,91,9.5),(62,79,.13))

    out = bytearray(struct.pack('<i', len(strokes)))
    for char, line in strokes:
        out.extend(struct.pack('<ii', char, len(line)))
        for x, y, pressure in line:
            py = (50-y)*3.81 + (15, 14, 14, 14)[char]
            px = (x-50)*3.59 + (-620,-201,208,617)[char] + py*.034
            out.extend(struct.pack('<fff', px, py, max(.08,pressure)*3.78))
    return out


if __name__ == '__main__':
    path = Path(__file__).resolve().parents[2]/'Assets/Resources/GateBrush.bytes'
    data = bake()
    if '--check' in sys.argv:
        if path.read_bytes() != data:
            raise SystemExit('GateBrush.bytes differs from the pressure curves')
    else:
        path.write_bytes(data)
    print('GateBrush.bytes', len(data), 'bytes')
