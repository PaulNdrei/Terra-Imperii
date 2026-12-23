"""Builds the GLB files: `bun run models [name]`. Each script beside this one is one building."""

import importlib
import sys
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.dont_write_bytecode = True

from kit.model import Model, export  # noqa: E402

OUTPUT = HERE.parents[1] / "src" / "Game" / "Buildings" / "Models"


def build(name):
    started = time.time()
    model = Model(name)
    importlib.import_module(name).build(model)
    model.finish()
    OUTPUT.mkdir(parents=True, exist_ok=True)
    export(model, OUTPUT / f"{name}.glb")
    counts = ", ".join(f"{key} {part.triangles}" for key, part in model.parts().items())
    print(f"MODEL {name}: {counts} ({time.time() - started:.1f} s)")


names = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
for one in names:
    build(one)
