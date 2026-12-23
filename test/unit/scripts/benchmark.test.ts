import { expect, test } from "bun:test";
import { benchmarkResult, movieSteps } from "../../../scripts/lib/benchmark.ts";

test("the result is the JSON of the line that the game prints", () => {
  expect(benchmarkResult('Godot\r\nBENCHMARK {"fps":71.5}\r\nend')).toEqual({ fps: 71.5 });
  expect(benchmarkResult("Godot\nERROR: no card")).toBeNull();
});

test("a movie has even frames, and ffmpeg makes the small file", () => {
  const steps = movieSteps("C:/a/trip.mp4", "C:/temp/trip.avi", ["--language=es"]);
  expect(steps.godot).toEqual([
    ...["--write-movie", "C:/temp/trip.avi", "--fixed-fps", "30"],
    ...["--", "--benchmark=1", "--size=1920x1080", "--language=es"],
  ]);
  expect(steps.ffmpeg.at(-1)).toBe("C:/a/trip.mp4");
});
