"""The animals. Each file has the measures, the coat and the small parts of one kind."""

from . import deer

KINDS = {"Stag": deer.stag, "Doe": deer.doe, "Fawn": deer.fawn}
LEVELS = 4


def make(name, level):
    return KINDS[name](level)
