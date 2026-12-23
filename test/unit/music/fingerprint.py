"""Prints a hash of a tiny piece and of each recipe. `test_rebuild.py` runs it in two processes."""

import hashlib

import support  # noqa: F401  (it finds the synthesizer)

from perform import perform
from recipes import RECIPES
from score import parse

SCORE = """output x
mode d dorian
tempo 160
tail .5
part lyre lyre
part pipe aulos
part choir choir
part drum drum
part bronze cymbala
part rings sistrum
part block knock
part low harp
part small kinnor
part reed long-flute
part twins clarinet
part three voices
part hands hands
phrase tune
  d4:1 e4:.5 f4:.5 g4:1
section one 3
  lyre tune~
  pipe tune
  choir d3+a3:3
  drum dum:1 tek:2
  bronze touch:3
  rings shake:3
  block wood:1 stone:2
  low tune
  small tune
  reed tune
  twins tune
  three d4:3
  hands clap:1 pat:2
"""

if __name__ == "__main__":
    print("score", hashlib.sha256(perform(parse(SCORE)).tobytes()).hexdigest())
    for name, cook in RECIPES.items():
        print(name, hashlib.sha256(b"".join(sound.tobytes() for sound in cook())).hexdigest())
