"""Which bones move each point of the body."""

from .mesh import smooth
from .skeleton import INDEX, REST


def z_of(bone):
    return REST[INDEX[bone]][2]


def x_of(bone):
    return REST[INDEX[bone]][0]


HIPS, SPINE, CHEST, NECK = z_of("Hips"), z_of("Spine"), z_of("Chest"), z_of("Neck")
KNEE, ANKLE = z_of("ShinL"), z_of("FootL")
SHOULDER, ELBOW, WRIST = x_of("UpperArmL"), x_of("LowerArmL"), x_of("HandL")


def fixed(bone):
    return lambda *_: {bone: 1.0}


def torso(p, _=None):
    """From the hips to the shoulders. Near the arms the cloth follows the shoulder a little."""
    x, z = p[0], p[2]
    up, top = smooth(SPINE - 0.07, SPINE + 0.07, z), smooth(CHEST - 0.09, CHEST + 0.05, z)
    side = "L" if x > 0 else "R"
    arm = smooth(0.09, 0.17, abs(x)) * smooth(CHEST + 0.02, NECK - 0.05, z)
    return {
        "Hips": 1 - up,
        "Spine": up * (1 - top),
        "Chest": up * top * (1 - 0.6 * arm),
        "Shoulder" + side: up * top * 0.6 * arm,
    }


def hangs(hem):
    """Cloth that ends below the knee hangs from it when a person sits. Shorter cloth lies on the thighs."""
    return hem < KNEE - 0.05


def thin(hem):
    """Thin shins stay inside long clothes when the person walks."""
    return 0.72 if hem < KNEE - 0.25 else 0.8 if hangs(hem) else 1.0


def skirt(top, long=True):
    """Cloth around the legs. Each half follows its own leg fully, or the leg of a long step comes through. The middle
    follows both, so that the cloth does not open.

    Only cloth that `hangs` follows the lower legs. A tunic that ends at the knee would let the knee come through.
    """

    def weigh(p, _=None):
        x, _, z = p
        if z > top:
            return torso(p)
        leg = smooth(top, top - 0.17, z)
        left = smooth(-0.08, 0.08, x)
        low = smooth(KNEE + 0.07, KNEE - 0.14, z) if long else 0
        return {
            "Hips": 1 - leg,
            "ThighL": leg * left * (1 - low),
            "ThighR": leg * (1 - left) * (1 - low),
            "ShinL": leg * left * low,
            "ShinR": leg * (1 - left) * low,
        }

    return weigh


def arm(side):
    def weigh(p, _=None):
        x = abs(p[0])
        up, low, hand = smooth(SHOULDER - 0.05, SHOULDER + 0.05, x), smooth(ELBOW - 0.045, ELBOW + 0.045, x), smooth(WRIST - 0.02, WRIST + 0.02, x)
        return {
            "Shoulder" + side: 1 - up,
            "UpperArm" + side: up * (1 - low),
            "LowerArm" + side: low * (1 - hand),
            "Hand" + side: hand,
        }

    return weigh


def leg(side):
    def weigh(p, _=None):
        z = p[2]
        hip, low, foot = smooth(HIPS - 0.02, HIPS - 0.14, z), smooth(KNEE + 0.055, KNEE - 0.055, z), smooth(ANKLE + 0.03, ANKLE - 0.02, z)
        return {
            "Hips": 1 - hip,
            "Thigh" + side: hip * (1 - low),
            "Shin" + side: low * (1 - foot),
            "Foot" + side: foot,
        }

    return weigh


def foot(side):
    ball = REST[INDEX["ToesL"]][1]

    def weigh(p, _=None):
        toes = smooth(ball + 0.02, ball - 0.03, p[1])
        return {"Foot" + side: 1 - toes, "Toes" + side: toes}

    return weigh
