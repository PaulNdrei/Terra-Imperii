"""The animals. Each file has the measures, the coat and the small parts of one kind."""

from . import deer

KINDS = {"Stag": (deer.STAG, deer.stag), "Doe": (deer.DOE, deer.doe), "Fawn": (deer.FAWN, deer.fawn)}
LEVELS = 4


def make(name, level):
    return KINDS[name][1](level)


def measures_of(name):
    return KINDS[name][0]
