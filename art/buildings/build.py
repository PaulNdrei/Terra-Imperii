"""Builds the GLB files: `bun run models [name]`. Each script beside this one is one building."""

import hashlib
import importlib
import sys
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
sys.dont_write_bytecode = True

from kit.model import Model, export  # noqa: E402

OUTPUT = HERE.parents[1] / "src" / "Game" / "Buildings" / "Models"


def sources(name):
    """A mark of all scripts of one model. The test finds a file that is older than its scripts."""
    files = [HERE / f"{name}.py", HERE / "build.py", *(HERE / "kit").glob("*.py")]
    mark = hashlib.sha256()
    for file in sorted(f.relative_to(HERE).as_posix() for f in files):
        mark.update(f"{file}\n{(HERE / file).read_text(encoding='utf8')}\n".encode())
    return mark.hexdigest()


def build(name):
    started = time.time()
    model = Model(name)
    importlib.import_module(name).build(model)
    model.finish()
    OUTPUT.mkdir(parents=True, exist_ok=True)
    export(model, OUTPUT / f"{name}.glb", sources(name))
    counts = ", ".join(f"{key} {part.triangles}" for key, part in model.parts().items())
    print(f"MODEL {name}: {counts} ({time.time() - started:.1f} s)")


names = sys.argv[sys.argv.index("--") + 1 :] if "--" in sys.argv else []
for one in names:
    build(one)
