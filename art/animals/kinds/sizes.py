"""The measures of each animal. No Blender is necessary to read them, so the tests of the movements use them too."""

from shapes.measures import Measures

STAG = Measures(height=1.20, legs=1.05, neck=0.96, neck_thick=1.22, throat=0.045, depth=1.05, width=1.06, haunch=1.03, head=1.0, bone=0.99, ear=0.86, muzzle=1.04)
DOE = Measures(legs=1.08, bone=0.92)
# A young animal has long legs and a short neck.
FAWN = Measures(height=0.68, length=0.84, legs=1.18, neck=0.76, neck_thick=0.96, head=1.12, bone=1.20, ear=1.28, width=0.98, haunch=0.88, depth=0.92)

EWE = Measures(height=0.70, length=0.92, legs=0.86, neck=0.74, head=1.08, bone=1.25, haunch=1.0, ear=0.95, muzzle=1.05, tail=2.4, cut=(0.47, 0.42), knee=(0.60, 0.40), breast=0.455, chin=True, grain=1.05)
RAM = Measures(height=0.78, length=0.95, legs=0.84, neck=0.76, head=1.08, bone=1.35, width=1.04, haunch=1.0, ear=0.90, muzzle=1.12, tail=2.4, cut=(0.47, 0.42), knee=(0.60, 0.40), breast=0.455, chin=True, grain=1.05)
LAMB = Measures(height=0.44, length=0.80, legs=1.04, neck=0.72, head=1.28, bone=1.50, width=0.80, haunch=0.9, depth=0.82, ear=1.25, muzzle=0.95, tail=2.4, cut=(0.47, 0.42), knee=(0.60, 0.40), breast=0.455, chin=True, grain=0.95)
