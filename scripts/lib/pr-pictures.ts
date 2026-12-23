// The gallery of a pull request: which pictures it has, and how its description shows them.

export type Picture = {
  readonly caption: string;
  /** File names in the folder of the pull request. */
  readonly now: string;
  readonly before?: string;
};

const start = "<!-- pictures: `bun run pr-picture` writes this part -->";
const end = "<!-- end of the pictures -->";

const plain = (text: string): string => text.replace(/[|[\]\s]+/g, " ").trim();

export function galleryOf(pictures: readonly Picture[], url: (file: string) => string): string {
  return pictures
    .map(({ caption, now, before }) => {
      const name = plain(caption);
      const shown =
        before === undefined
          ? `![${name}](${url(now)})`
          : `| Before | After |\n| --- | --- |\n| ![${name}, before](${url(before)}) | ![${name}, after](${url(now)}) |`;
      return `**${name}**\n\n${shown}`;
    })
    .join("\n\n");
}

/** Puts the gallery into a description, in the place of the old one. */
export function withGallery(body: string, gallery: string): string {
  const part = `${start}\n\n## Pictures\n\n${gallery}\n\n${end}`;
  const [from, to] = [body.indexOf(start), body.indexOf(end)];
  if (from >= 0 && to > from) return body.slice(0, from) + part + body.slice(to + end.length);
  const last = body.lastIndexOf("🤖 Generated with");
  if (last < 0) return `${body.trimEnd()}\n\n${part}\n`;
  return `${body.slice(0, last).trimEnd()}\n\n${part}\n\n${body.slice(last)}`;
}

/** The same caption means the same picture, so a better one takes its place. */
export function withPicture(pictures: readonly Picture[], added: Picture): Picture[] {
  const isOld = pictures.some((item) => item.caption === added.caption);
  return isOld
    ? pictures.map((item) => (item.caption === added.caption ? added : item))
    : [...pictures, added];
}
