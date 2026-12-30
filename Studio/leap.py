"""Three Suns only. Pose the original loft rings in local 3D before projection.

The camera faces +Z, +Y points down. Leg angles are degrees from downwards,
positive towards the rump. Absolute film seconds keep the score and silk cues.
"""
import numpy as np


class Track:
    """C1 monotone Hermite channels. No reversal or overshoot between poses."""
    def __init__(self, rows):
        self.t, self.values = np.split(np.asarray(rows, float), [1], axis=1)
        self.t = self.t.ravel()
        self.tangent = np.zeros_like(self.values)
        slope = np.diff(self.values, axis=0) / np.diff(self.t)[:, None]
        a, b = slope[:-1], slope[1:]
        np.divide(2*a*b, a+b, out=self.tangent[1:-1], where=a*b > 0)

    def __call__(self, t):
        i = min(max(self.t.searchsorted(t)-1, 0), len(self.t)-2)
        span = self.t[i+1] - self.t[i]
        s = np.clip((t-self.t[i])/span, 0, 1)
        start, end = self.values[i:i+2]
        v0, v1 = self.tangent[i:i+2]
        return start + (end-start)*s*s*(3-2*s) + span*s*(1-s)*((1-s)*v0-s*v1)


# Body centre, scale, pitch, yaw, neck, arch of the back, tail.
# The two attendants keep travelling inwards as the camera draws back.
BODY = [
    Track([
        (7.18, 52,301,.210, .12, .08,-.10, 3, .18),
        (7.63, 61,284,.222, .31, .12, .13, 5, .06),
        (8.27, 81,205,.255, .34, .21, .03,-6,-.34),
        (9.12, 98,150,.282, .12, .25,-.04,-3,-.10),
        (9.68,104,144,.287,-.02, .23, .02, 0, .08),
        (11.5,110,165,.276,-.12, .13, .17, 3, .18),
        (13.7,115,183,.267,-.07, .05, .12, 0,-.10),
        (16.9,119,186,.265,-.04, .10, .06,-1, .02)]),
    Track([
        (8.55,781,293,.212, .10,-.04,-.15, 4, .18),
        (9.12,769,263,.228, .34,-.10, .04, 5, .10),
        (9.87,751,175,.270, .29,-.17,-.05,-6,-.29),
        (10.9,736,110,.310, .07,-.21,-.06,-3,-.10),
        (11.6,731,100,.317,-.02,-.18, .06, 0, .06),
        (12.9,726,113,.309,-.09,-.10, .12, 2, .16),
        (14.8,720,127,.300,-.06,-.13, .01, 0,-.12),
        (17.0,716,130,.297,-.05,-.15,-.04,-1,-.06)]),
    Track([
        (9.86,536,306,.352, .08, .12,-.14, 3, .19),
        (10.52,521,304,.392, .22, .17, .11, 6, .10),
        (11.16,497,261,.462, .32, .12, .14,-3,-.19),
        (11.98,467,215,.554, .22, .05,-.06,-6,-.31),
        (12.97,442,191,.678, .11,-.06, .00,-2,-.10),
        (13.84,431,184,.751, .06,-.08, .07, 1, .11),
        (15.02,423,193,.783, .035,.00, .09, 0,-.08),
        (17.0,419,198,.786, .02, .035,.06,-1, .03)])
]

# Forearm, cannon, hoof for the far and near legs. Each leap reads differently:
# the left collects, the right reaches, the principal ram opens above the sun.
FORE = [
    Track([
        (7.25,-31, 11, 31,  -61, 10, 28),
        (8.08,-77, 20, 48,  -98,  4, 18),
        (8.85,-94,-28, -4, -105,-48,-28),
        (9.84,-69,  5, 29,  -88,-57,-39),
        (11.6,-52, 10, 30,  -78,-29,-15),
        (13.9,-64, 19, 35,  -99,-37,-17),
        (17.0,-69, 13, 29, -102,-43,-24)]),
    Track([
        (8.60,-48,  3, 18,  -26,-10, 16),
        (9.43,-81,  0, 18,  -60, 18, 35),
        (10.3,-98,-53,-29,  -90,-14,  8),
        (11.3,-81,-46,-26, -101,-73,-54),
        (12.7,-61,-29,-15,  -86,-71,-53),
        (14.8,-56,-43,-31,  -81,-69,-56),
        (17.0,-58,-46,-34,  -78,-65,-52)]),
    Track([
        (9.90,-24, -9,  9,  -50,  6, 24),
        (10.7,-61, 21, 37,  -89,  6, 19),
        (11.4,-91,-10, 17, -104, -2, 16),
        (12.2,-94,-56,-39, -110,-31,-12),
        (13.3,-78,-12, 11, -107,-67,-48),
        (14.5,-73, 24, 42, -105,-54,-39),
        (16.9,-77, 19, 38, -100,-50,-33)])
]

# Stifle, hock, fetlock and toe. The far hind pushes first and the other
# follows it out of compression. The hooves trail the release of the hocks.
HIND = [
    Track([
        (7.20,-44,48,-12, 3, -53,43,-29, 3),
        (7.82, -8,44,  3,23, -35,52,-19,18),
        (8.44, 37,70, 50,61,  19,55, 31,43),
        (9.33, 29,77, 45,64,  27,64, 34,51),
        (10.9,  5,68,  6,26, -31,57,-34,-4),
        (12.8, 23,69, 30,47, -15,57,-13, 9),
        (16.9, 28,71, 36,52,  -4,58,  2,19)]),
    Track([
        (8.55,-36,53,-19, 2, -51,48,-29, 0),
        (9.44,  9,48, 11,26, -17,44, -6,11),
        (10.1, 41,71, 52,63,  25,60, 36,52),
        (11.2, 47,82, 62,73,  31,71, 43,62),
        (12.6, 28,78, 40,60,  -8,60,  3,25),
        (14.8, 44,83, 59,70,  13,63, 25,41),
        (17.0, 40,80, 56,67,  18,66, 32,44)]),
    Track([
        (9.86,-36,55,-11,10, -41,48,-23, 5),
        (10.6,-44,49,-23, 9, -56,47,-34, 1),
        (11.2,  8,56, 12,31, -22,51,-13, 8),
        (11.9, 43,77, 57,69,  24,59, 33,47),
        (12.8, 48,82, 61,76,  32,71, 44,59),
        (13.9, 37,76, 49,59,   6,63, 19,40),
        (15.3, 38,79, 53,65,  22,70, 35,49),
        (17.0, 34,77, 50,62,  24,68, 33,46)])
]

# Longitudinal ring coordinates from loom.sculpt(), not a spatial test: the
# folded far foreleg can put its hoof back on the shoulder side of the wrist.
# Facets, muscle attachment points, joint stations, lengths and original hoof axis.
LIMBS = [
    (28, [(309,180),(291,206)],          [0,1/8,.50,1],    [ 96,66],    (251,269),(21,15)),
    (30, [(340,184),(311,201),(293,209)],[0,1/9,2/9,.64,1],[103,59],   (151,230),(-7,25)),
    (28, [(441,214),(478,232)],          [0,1/9,3/9,5/9,1],[ 62,66,70], (651,364),(25,23)),
    (32, [(431,244),(475,241)],          [0,.2,.4,.6,1],   [ 61,62,67], (605,385),(18,21))
]


class Limb:
    def __init__(self, mesh, index):
        sides, roots, stations, lengths, ankle, toe = LIMBS[index]
        self.roots = np.array(roots)
        self.length = np.array(lengths)[:, None]
        self.ankle = ankle
        self.roll = np.arctan2(*toe)
        mask = mesh[:,10] == index+1
        self.ids = np.flatnonzero(mask & (mesh[:,9] == 0))
        self.foot = np.flatnonzero(mask & (mesh[:,9] == 3))
        rings = mesh[self.ids].reshape(-1, sides+1, 11)
        self.depth = rings[:,:,2]
        self.offset = (rings[:,:,8]*np.cos(rings[:,:,7]))[:,:,None]
        # Round the junctions with a quadratic blend, leaving the shafts rigid.
        u = rings[:,0,6]
        ramps = [u]
        for j in range(1, len(stations)-1):
            d = u - stations[j]
            w = min(.11, .48 * min(np.diff(stations[j-1:j+2])))
            ramps.append(np.maximum(d,0) + np.maximum(w-abs(d),0)**2 / (4*w))
        ramps.append(np.zeros_like(u))
        self.weights = -np.diff(np.stack(ramps,axis=1),axis=1)/np.diff(stations)

    def pose(self, v, angles):
        a = np.radians(angles)
        links = np.stack([np.sin(a[:-1]),np.cos(a[:-1])],axis=1)*self.length
        knots = np.vstack([self.roots, self.roots[-1]+links.cumsum(axis=0)])
        centre = knots[0] + self.weights @ np.diff(knots,axis=0)
        dx,dy = np.gradient(centre,axis=0).T
        side = np.stack([-dy,dx],axis=1)/np.hypot(dx,dy)[:,None]
        surface = np.dstack([centre[:,None,:]+side[:,None,:]*self.offset, self.depth])
        # Recompute the normals so the fine gilded relief turns with the muscles.
        span = surface[:,:-1]
        dv = np.roll(span,-1,axis=1) - np.roll(span,1,axis=1)
        normal = np.cross(np.concatenate([dv,dv[:,:1]],axis=1),np.gradient(surface,axis=0))
        normal /= np.maximum(1e-6,np.linalg.norm(normal,axis=2)[:,:,None])
        v[self.ids,:3] = surface.reshape(-1,3)
        v[self.ids,3:6] = normal.reshape(-1,3)
        # A hoof is a single rigid shell, including its tip.
        angle = self.roll-a[-1]
        c,s = np.cos(angle),np.sin(angle)
        rotation = np.array([[c,s],[-s,c]])
        v[self.foot,:2] = (v[self.foot,:2]-self.ankle) @ rotation + knots[-1]
        v[self.foot,3:5] = v[self.foot,3:5] @ rotation


class Leap:
    def __init__(self, mesh):
        self.mesh = mesh
        self.legs = [Limb(mesh,k) for k in range(4)]

    def sample(self, actor, t):
        shape = self.mesh.copy()
        for legs, controls in ((self.legs[:2],FORE),(self.legs[2:],HIND)):
            for leg, angles in zip(legs, controls[actor](t).reshape(2,-1)):
                leg.pose(shape, angles)
        pose = BODY[actor](t)
        return shape, tuple(pose[:4]), tuple(pose[4:])
