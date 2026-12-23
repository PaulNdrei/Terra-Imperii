// One picture with all results, so that an agent sees everything at once.
import { existsSync } from "node:fs";
import { join } from "node:path";
import { ffmpeg, momentsOfVideo, strip } from "./showcase-look.ts";

export interface Made {
  readonly file: string;
  /** It looks different from the file of the page. */
  readonly isNew: boolean;
  readonly note: string;
}

const wide = 1280;
const fonts = ["C:/Windows/Fonts/arial.ttf", "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"];

/** `sheet.jpg`: the pictures are in the left column, old and then new. The videos are in the right one, old over new. */
export function drawSheet(made: readonly Made[], media: string, results: string, work: string): void {
  const font = fonts.find((path) => existsSync(path));
  const rows = made.map(({ file, isNew, note }, i) => {
    const isVideo = file.endsWith(".mp4");
    const width = isVideo ? wide / momentsOfVideo : wide / 2;
    const size = isVideo ? `${wide}x${(width * 9) / 16}` : `${width}x${(width * 9) / 16}`;
    const pictures = [join(media, file), join(results, file)].map((path, side) => {
      const picture = join(work, `cell-${i}-${side}.png`);
      const from = existsSync(path)
        ? ["-i", path, "-vf", `${strip(path, width)}${isVideo ? `,tile=${momentsOfVideo}x1` : ""}`]
        : ["-f", "lavfi", "-i", `color=gray:s=${size}`];
      ffmpeg([...from, "-frames:v", "1", picture]);
      return picture;
    });
    const words = `${file}   ${note.replace("%", " percent").replace(",", " ")}   ${isNew ? "NEW" : "stays as it was"}`;
    const label =
      font === undefined
        ? ""
        : `,drawtext=fontfile='${font.replace(":", "\\:")}':text='${words}':x=8:y=5:fontsize=20:fontcolor=white`;
    const row = join(work, `row-${i}.png`);
    const direction = isVideo ? "vstack" : "hstack";
    ffmpeg([
      ...pictures.flatMap((path) => ["-i", path]),
      ...["-filter_complex", `${direction},pad=iw:ih+32:0:32:0x222222${label}`, "-frames:v", "1", row],
    ]);
    return { row, isVideo };
  });
  const columns = [false, true].flatMap((isVideo) => {
    const paths = rows.filter((item) => item.isVideo === isVideo).map((item) => item.row);
    if (paths.length === 0) return [];
    const column = join(work, `column-${isVideo}.png`);
    stack(paths, column);
    return [column];
  });
  if (columns.length === 0) return;
  const sheet = join(results, "sheet.jpg");
  if (columns.length === 1) ffmpeg(["-i", columns[0]!, "-q:v", "4", sheet]);
  else {
    // The columns do not have the same height, and only `xstack` accepts that.
    ffmpeg([
      ...columns.flatMap((path) => ["-i", path]),
      ...["-filter_complex", "xstack=inputs=2:layout=0_0|w0_0:fill=0x222222", "-q:v", "4", sheet],
    ]);
  }
}

function stack(paths: readonly string[], to: string): void {
  const filter = paths.length === 1 ? "null" : `vstack=inputs=${paths.length}`;
  ffmpeg([...paths.flatMap((path) => ["-i", path]), "-filter_complex", filter, "-frames:v", "1", to]);
}
