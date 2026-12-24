"""The measures of each animal. No Blender is necessary to read them, so the tests of the movements use them too."""

from shapes.measures import Measures

STAG = Measures(height=1.20, legs=1.05, neck=0.96, neck_thick=1.22, throat=0.045, depth=1.05, width=1.06, haunch=1.03, head=1.0, bone=0.99, ear=0.86, muzzle=1.04)
DOE = Measures(legs=1.08, bone=0.92)
# A young animal has long legs and a short neck.
FAWN = Measures(height=0.68, length=0.84, legs=1.18, neck=0.76, neck_thick=0.96, head=1.12, bone=1.20, ear=1.28, width=0.98, haunch=0.88, depth=0.92)
