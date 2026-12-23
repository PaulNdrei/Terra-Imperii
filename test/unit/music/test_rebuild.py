import os
import subprocess
import sys
import unittest
from pathlib import Path

import support  # noqa: F401  (it finds the synthesizer)

from build import choose, shared_outputs


class Rebuild(unittest.TestCase):
    def test_another_process_makes_the_same_samples(self):
        # Python gives each process its own hash(), so a seed from hash() changes here.
        script = str(Path(__file__).with_name("fingerprint.py"))
        runs = [
            subprocess.Popen([sys.executable, "-B", script], stdout=subprocess.PIPE, text=True,
                             env={**os.environ, "PYTHONHASHSEED": seed})
            for seed in ("1", "2")
        ]
        first, second = (run.communicate()[0].splitlines() for run in runs)
        self.assertGreater(len(first), 5)
        self.assertEqual(first, second)


class Names(unittest.TestCase):
    names = ["greek/morning", "roman/morning", "axe"]

    def test_a_short_name_means_every_civilization(self):
        self.assertEqual(choose(["morning"], self.names), ["greek/morning", "roman/morning"])
        self.assertEqual(choose(["roman/morning"], self.names), ["roman/morning"])
        self.assertEqual(choose([], self.names), self.names)
        with self.assertRaisesRegex(ValueError, "Unknown: noon"):
            choose(["noon"], self.names)

    def test_two_scores_cannot_write_the_same_file(self):
        self.assertEqual(shared_outputs({"a": "x", "b": "y"}), [])
        self.assertEqual(len(shared_outputs({"a": "x", "b": "x"})), 1)


if __name__ == "__main__":
    unittest.main()
