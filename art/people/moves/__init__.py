"""All the animations, in the order of the file."""


def all_clips():
    from . import combat, daily, farm, work

    return [*daily.clips(), *work.clips(), *farm.clips(), *combat.clips()]
