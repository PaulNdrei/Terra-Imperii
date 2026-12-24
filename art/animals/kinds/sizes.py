"""The measures of each animal. No Blender is necessary to read them, so the tests of the movements use them too."""

from shapes.measures import Measures

STAG = Measures(height=1.20, legs=1.05, neck=0.96, neck_thick=1.22, throat=0.045, depth=1.05, width=1.06, haunch=1.03, head=1.0, bone=0.99, ear=0.86, muzzle=1.04)
DOE = Measures(legs=1.08, bone=0.92)
# A young animal has long legs and a short neck.
FAWN = Measures(height=0.68, length=0.84, legs=1.18, neck=0.76, neck_thick=0.96, head=1.12, bone=1.20, ear=1.28, width=0.98, haunch=0.88, depth=0.92)

EWE = Measures(height=0.70, length=0.92, legs=0.86, neck=0.74, head=1.08, bone=1.25, haunch=1.0, ear=0.95, muzzle=1.05, tail=2.4, cut=(0.47, 0.42), knee=(0.60, 0.40), breast=0.455, chin=True, grain=1.05)
RAM = Measures(height=0.78, length=0.95, legs=0.84, neck=0.76, head=1.08, bone=1.35, width=1.04, haunch=1.0, ear=0.90, muzzle=1.12, tail=2.4, cut=(0.47, 0.42), knee=(0.60, 0.40), breast=0.455, chin=True, grain=0.89)
LAMB = Measures(height=0.44, length=0.80, legs=1.04, neck=0.72, head=1.28, bone=1.50, width=0.80, haunch=0.9, depth=0.82, ear=1.25, muzzle=0.95, tail=2.4, cut=(0.47, 0.42), knee=(0.60, 0.40), breast=0.455, chin=True, grain=0.95)

# A rabbit that stands on straight legs. It nearly never does: it sits with a round back and hops.
_RABBIT = {
    "Hips": (0, 0.330, 0.760), "Loin": (0, 0.150, 0.790), "Spine": (0, -0.010, 0.790), "Chest": (0, -0.160, 0.760),
    "Neck": (0, -0.380, 0.760), "NeckTop": (0, -0.500, 0.900), "Head": (0, -0.585, 1.030), "Jaw": (0, -0.620, 0.955),
    "Tail": (0, 0.535, 0.780), "Tail2": (0, 0.560, 0.800), "Tail3": (0, 0.585, 0.815), "Tail4": (0, 0.610, 0.830),
    "Ear": (0.036, -0.580, 1.070), "FShoulder": (0.055, -0.300, 0.800), "FUpper": (0.090, -0.390, 0.600), "FLower": (0.085, -0.245, 0.455),
    "FCannon": (0.072, -0.270, 0.180), "FToe": (0.070, -0.280, 0.055), "HUpper": (0.095, 0.350, 0.790), "HLower": (0.130, 0.150, 0.530),
    "HCannon": (0.100, 0.490, 0.300), "HToe": (0.100, 0.240, 0.060),
}  # fmt: skip
RABBIT = Measures(height=0.25, length=0.84, head=1.32, hops=True, cut=(0.36, 0.36), knee=(0.62, 0.40), grain=0.8, apart=0.022, moved=_RABBIT)
KIT = Measures(height=0.17, head=1.55, length=0.78, ear=0.82, hops=True, cut=(0.36, 0.36), knee=(0.62, 0.40), grain=0.8, apart=0.022, moved=_RABBIT)
