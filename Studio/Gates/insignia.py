"""Relief drawings for the five door centres. All contours are in design pixels."""
from math import cos, sin, pi, hypot

def _path(spec):
    """Single contour with straight, quadratic and cubic segments."""
    commands = iter(spec.split())
    def xy():
        return float(next(commands)), float(next(commands))
    result = [xy()]
    for token in commands:
        p = result[-1]
        a = xy()
        if token == "L":
            result.append(a)
            continue
        if token == "Q":
            q = xy()
            b = tuple((j + 2*k)/3 for j,k in zip(q,a))
            a = tuple((j + 2*k)/3 for j,k in zip(p,a))
        elif token == "C":
            b, q = xy(), xy()
        else:
            raise ValueError(token)
        arc = sum(hypot(u[0]-v[0], u[1]-v[1]) for u,v in ((a,p),(b,a),(q,b)))
        n = max(4, min(24, int(arc/3.2+.5)))
        for i in range(1, n+1):
            t = i/n
            s = 1-t
            result.append(tuple(s*s*s*j + 3*t*s*(s*k+t*l) + t*t*t*m for j,k,l,m in zip(p,a,b,q)))
    return result

def draw(index, stroke, fill):
    gold, ruby, brass, jade, light = range(5)

    def shape(pts, paint=None, width=0, edge=gold):
        if paint is not None:
            if pts[-1] == pts[0]:
                pts = pts[:-1]
            fill(pts, paint)
            pts = pts + [pts[0]]
        if width:
            stroke(pts, width, edge)

    def line(spec, width=2, edge=gold):
        shape(_path(spec), None, width, edge)

    def panel(spec, paint=brass, width=2, edge=gold):
        shape(_path(spec), paint, width, edge)

    def dot(x,y,r,paint=light, width=0, edge=gold):
        n = 14 if r < 4 else 24
        shape([(x+r*cos(i*2*pi/n), y+r*sin(i*2*pi/n)) for i in range(n)],paint,width,edge)

    def glint(x,y,r):
        pts = [(x+r*.73*cos(a)**3,y+r*sin(a)**3) for a in (i*pi/12 for i in range(24))]
        shape(pts,light)

    def plum(x,y,r,paint=gold,angle=0):
        pts = []
        for i in range(50):
            t = i*pi/25+angle
            rad = r*(.78+.22*sin(5*(t-angle)))
            pts.append((x+rad*cos(t),y+rad*sin(t)))
        shape(pts,paint,1.35,light)
        dot(x,y,.26*r,ruby)
        if r >= 8:
            dot(x,y,.115*r,light)

    if index == 0:
        # The main bank folds back over two narrower strands of mist.
        panel("-65 25 C -42 33 -40 14 -19 17 C 4 22 21 42 43 27 C 48 42 29 47 18 43 C 2 36 -4 31 -18 32 C -44 37 -55 37 -65 25",jade,2.4)
        line("-55 30 C -40 35 -24 20 -7 26 C 8 30 24 46 36 36",1.7,light)
        panel("71 -14 C 66 2 57 13 38 15 C 22 17 22 26 5 26 C -19 26 -20 11 -37 14 C -55 20 -68 12 -68 -1 C -68 -13 -58 -21 -46 -20 C -47 -31 -35 -39 -25 -36 C -14 -55 18 -53 24 -30 C 35 -36 53 -32 54 -16 C 55 -6 48 -2 44 -1 C 53 2 65 -6 71 -14",brass,3.35,light)
        line("-59 11 C -71 -5 -54 -21 -42 -13 C -35 -8 -38 4 -46 5 C -55 6 -57 -5 -49 -6",3.1,light)
        line("-42 -15 C -42 -30 -28 -33 -22 -27",2.3)
        line("-34 8 C -17 8 -9 22 7 20 C 23 18 22 6 38 8 C 49 9 57 5 60 2",2.3,light)
        panel("13 3 C 3 17 -23 6 -24 -13 C -25 -37 -9 -48 9 -40 C 23 -34 26 -19 20 -11 C 13 -3 3 -3 -3 -10 C 2 -7 11 -9 11 -19 C 11 -28 -6 -30 -10 -19 C -15 -5 0 7 13 3",gold,1.45,light)
        line("21 -26 C 33 -34 48 -26 48 -16 C 48 -6 34 -5 33 -13 C 32 -19 40 -21 41 -16",2.65,light)
        line("-31 0 C -27 -8 -29 -17 -34 -18",1.8)
        line("-6 -12 C -8 -18 -2 -23 3 -20",2.2,light)
        line("-40 45 C -21 30 -9 43 9 49 C 24 54 37 54 46 44",2.45)
        line("-27 49 Q -20 43 -4 52",1.65,light)
        glint(-37,-46,8)
        glint(40,-42,6)
        dot(49,-39,1.55)
        dot(13,58,1.6)
    elif index == 1:
        # A bent ceremonial wand with a braided cord, jade handle and lingzhi head.
        line("-41 35 C -62 41 -71 21 -59 15 C -48 11 -45 28 -55 28 C -63 29 -67 14 -62 5",2.7)
        line("-59 17 C -52 15 -53 9 -56 6",1.6,light)
        panel("-62 9 C -70 3 -74 -11 -66 -26 C -66 -12 -56 -10 -58 5",ruby,2.05)
        line("-61 5 C -60 -6 -67 -6 -67 -18",1.7,light)
        dot(-60,9,4.2,jade,1.8)
        panel("-44 26 C -27 32 -14 15 -11 -2 C -8 -16 0 -23 17 -21 L 21 -6 C 4 -9 4 1 0 14 C -5 36 -20 45 -39 50 Q -53 48 -44 26",jade,3,light)
        line("-37 35 C -17 30 -12 25 -6 4 Q -2 -13 9 -14",2.35)
        line("-34 44 C -17 41 -7 28 -4 21",1.75,light)
        panel("-32 25 C -36 29 -31 44 -25 46 Q -27 55 -43 51 Q -54 46 -49 31 Q -48 24 -32 25",brass,2.5,light)
        dot(-41,38,6.5,jade,2)
        dot(-42,36,2)
        line("-25 29 Q -26 37 -20 42",3.2,light)
        line("-5 -11 Q -3 -4 6 -3",3.1)
        def head(spec,paint=None,width=2,edge=gold):
            shape([(23+.813*x-.582*y,-32+.582*x+.813*y) for x,y in _path(spec)],paint,width,edge)
        head("-4 33 Q -11 20 -26 17 C -45 14 -45 -13 -24 -15 C -21 -39 20 -39 24 -15 C 43 -14 46 13 25 17 Q 11 20 4 33 Q 0 38 -4 33",brass,3.25,light)
        head("0 27 Q -6 15 -25 11 C -40 7 -37 -12 -18 -9 C -15 -31 15 -31 18 -9 C 37 -12 40 7 24 11 Q 7 15 0 27",jade,2.6)
        head("-23 10 C -35 2 -24 -7 -19 1 C -15 8 -5 8 0 19 C 5 8 15 8 19 1 C 24 -7 35 2 23 10",None,2.3,light)
        head("0 10 C -1 5 -16 1 -11 -11 C -7 -20 8 -20 11 -10 C 14 0 2 6 0 10",gold,1.55,light)
        dot(26,-37,5.1,ruby,1.5,brass)
        dot(25,-39,1.75)
        glint(-22,-35,9)
        glint(33,23,9)
        dot(21,34,2.6)
    elif index == 2:
        # A curling peach tip and the long crease between its two lobes.
        panel("-29 29 Q -56 28 -67 -15 Q -57 -8 -46 -8 Q -32 -4 -29 29",jade,2.35)
        line("-60 -6 Q -53 10 -36 19",1.7)
        panel("32 34 Q 62 27 67 -15 Q 60 -5 48 -4 Q 28 -2 32 34",jade,2.35)
        line("60 -4 Q 56 10 36 23",1.7)
        panel("6 -64 C 7 -43 43 -39 49 -10 C 57 25 28 47 -1 47 C -33 47 -57 24 -49 -7 C -42 -35 -11 -31 6 -64",brass,3.4,light)
        panel("5 -57 C 6 -42 38 -36 42 -11 C 45 3 42 18 34 22 C 37 4 16 -5 9 -12 C 6 -17 4 -24 7 -30 C -11 -19 -28 -13 -39 6 C -44 -18 -12 -22 5 -57",gold,0)
        panel("5 -53 C 6 -42 27 -35 32 -26 C 10 -36 8 -36 -6 -29 Q 2 -38 5 -53",ruby,0)
        line("6 -41 C -23 -19 17 -7 13 13 Q 12 25 3 31",3,light)
        line("1 -28 C -4 -12 22 -10 19 9",1.7,brass)
        line("-39 13 C -51 -18 -19 -18 -13 -27",2.65,light)
        line("44 -11 Q 46 -1 43 6",2.2,light)
        for x,y,r in [(-29,4,2.8),(-21,-4,2),(-18,6,1.3),(24,-17,1.8),(31,-9,2.4),(35,-16,1.6)]:
            dot(x,y,r)
        panel("-1 41 C -17 17 -35 24 -63 12 C -52 36 -32 58 -1 41",jade,2.6,light)
        line("-53 22 Q -25 39 -4 40",1.8)
        panel("-5 42 C 23 14 45 38 64 18 Q 36 69 -5 42",jade,2.7,light)
        line("52 29 Q 31 42 -5 42",2.1)
        panel("4 41 Q -12 44 -28 58 Q -24 65 -20 62 Q -10 48 4 47",brass,2.2)
        glint(-44,-33,8)
        dot(-36,-40,1.65)
        glint(47,-32,6)
    elif index == 3:
        # The magpie's sharply swept paired tail crosses behind a plum bough.
        panel("-18 2 Q -49 15 -70 9 C -54 26 -37 21 -18 14",jade,2.1)
        panel("-19 8 Q -39 27 -63 31 C -45 41 -32 33 -9 14",jade,2.5,light)
        line("-21 13 Q -36 27 -51 30",1.6)
        panel("-45 52 Q -21 34 0 35 C 32 37 38 24 65 21 Q 48 28 39 32 Q 32 38 15 38 Q -16 37 -38 56",brass,2.1)
        line("28 35 Q 42 40 52 50",2.3)
        line("31 34 Q 55 18 54 2 Q 58 12 49 21",2.7)
        line("52 14 L 65 3",1.65,light)
        line("1 10 L -4 32 Q -9 32 -11 38",2.7)
        line("-5 32 Q 1 32 1 37",2.1,light)
        line("8 11 L 16 31 Q 12 32 11 36",2.7)
        line("15 31 Q 22 30 22 35",2.1,light)
        # Beak, head, white breast, mantle and primary feathers.
        panel("30 -41 Q 43 -40 56 -48 L 42 -35 L 32 -33",gold,1.8,light)
        panel("-29 9 C -19 -1 -16 -29 -1 -31 C 2 -56 28 -59 36 -42 C 37 -35 32 -32 35 -23 C 45 12 10 37 -29 9",jade,2.75,light)
        panel("-13 14 C 4 16 13 -14 23 -13 C 29 -12 32 -17 34 -21 C 41 12 9 27 -13 14",light,0)
        line("31 -29 C 24 -24 18 -22 13 -24",1.75)
        dot(24,-41,5.7,gold)
        dot(24.8,-41,3.7,ruby)
        dot(26,-42.5,1.6)
        line("7 -42 Q 10 -49 20 -49",1.8,light)
        panel("6 -23 C -11 -27 -23 2 -46 9 C -26 15 -4 9 8 -6 Q 16 -19 6 -23",jade,2.25)
        panel("2 -19 C -7 -19 -13 -10 -21 -3 C -1 -4 5 -9 2 -19",light,0)
        line("6 -14 Q 0 -1 -28 5",2)
        line("-1 0 Q -9 8 -27 9",1.55,light)
        plum(56,4,11,gold,.18)
        plum(39,39,9,ruby,.55)
        dot(64,19,4.1,ruby,1.5)
        dot(26,47,3.4,gold)
        line("-60 -10 Q -43 -18 -21 -52",2.5)
        line("-45 -22 L -46 -40",1.85,light)
        plum(-44,-34,11,ruby,.24)
        plum(-23,-49,8,gold,.69)
        dot(-60,-14,3.1,gold)
    elif index == 4:
        # A sycee with a domed centre, folded lips and chased floral sides.
        for x,y,r in [(-45,-43,9),(46,-43,9),(-13,-55,8),(13,-55,8)]:
            glint(x,y,r)
        line("-29 -38 L -36 -49",2.5,light)
        line("29 -38 L 36 -49",2.5,light)
        dot(0,-65,2.5)
        panel("-68 -20 C -65 -34 -32 -8 0 -12 C 28 -9 66 -37 68 -20 C 68 0 44 16 0 16 C -44 16 -68 0 -68 -20",ruby,3,light)
        panel("-39 4 C -39 -53 39 -53 39 4 Q 0 20 -39 4",gold,3.1,light)
        panel("-34 6 Q 10 0 21 -22 C 28 -15 31 -10 34 4 Q 6 22 -34 6",brass,0)
        line("-25 -9 C -20 -24 -9 -30 0 -30",3.6,light)
        dot(-26,-3,1.8)
        panel("-68 -20 C -57 -5 -20 4 0 4 C 20 4 57 -5 68 -20 Q 61 13 43 27 Q 34 33 36 41 Q 0 59 -36 41 Q -34 33 -43 27 Q -61 13 -68 -20",brass,3.45,light)
        line("-58 -4 C -30 15 30 15 58 -4",3.35)
        line("-38 33 Q 0 50 38 33",2.7,light)
        for s in (-1,1):
            def ornament(spec,w=2.3,ink=gold):
                shape([(x*s,y) for x,y in _path(spec)],None,w,ink)
            ornament("49 8 C 37 21 32 10 23 18 C 15 25 27 34 32 26 Q 35 19 28 22",2.4,light)
            ornament("16 24 Q 14 39 36 32 Q 46 28 48 17",1.9)
        dot(0,23,16,brass,2.5,light)
        dot(0,23,12.5,ruby,1.5)
        plum(0,23,10)
        line("-24 56 Q 0 64 24 56",1.95)
        dot(-33,54,1.9)
        dot(33,54,1.9)
    else:
        raise ValueError(index)
