"""The movements of the animals with four legs."""

from . import calm, gait, rest

MOVES = (calm.stand, calm.listen, calm.lower, calm.eat, calm.raise_, gait.walk, gait.gallop, gait.leap, rest.lie_down, rest.rest, rest.stand_up)


def all_clips(skeleton):
    return [move(skeleton) for move in MOVES]
