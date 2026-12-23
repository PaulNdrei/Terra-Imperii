"""The movements of direct combat, for a sword, a spear and a bow."""


def clips():
    from . import attacks, bow, guard, steps, wounds

    return [*guard.clips(), *steps.clips(), *attacks.clips(), *wounds.clips(), *bow.clips()]
