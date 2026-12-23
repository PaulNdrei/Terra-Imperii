const maxLines = 400;

export function repoProblems(
  files: readonly string[],
  read: (file: string) => string,
  folderOf: (file: string) => string,
): string[] {
  const all = new Set(files);
  return files.flatMap((file) => {
    if (file.startsWith("references/"))
      return [`${file}: pictures of other games must stay out of the repository.`];
    const name = file.split("/").at(-1);
    if (name === "AGENTS.md") {
      const folder = folderOf(file);
      const pointer = folder === "." ? "CLAUDE.md" : `${folder}/CLAUDE.md`;
      return all.has(pointer) ? [] : [`${pointer} is missing. It must hold one line: @AGENTS.md`];
    }
    if (name === "CLAUDE.md" && read(file).trim() !== "@AGENTS.md") {
      return [`${file}: it must hold only the line @AGENTS.md. Put the rules in AGENTS.md.`];
    }
    if (/\.(cs|ts|py|gdshader)$/.test(file)) {
      const lines = read(file).split("\n").length;
      if (lines > maxLines)
        return [`${file}: ${lines} lines. The limit is ${maxLines}. Split it by concern.`];
    }
    return [];
  });
}
