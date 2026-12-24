// Names and texts of a build. Installed games look for these asset names: never change them.
export type Platform = "windows" | "linux";

export const hostPlatform: Platform = process.platform === "win32" ? "windows" : "linux";

export function assetName(platform: Platform): string {
  return `terra-imperii-${platform}-x64.zip`;
}

export function launcherAsset(platform: Platform): string {
  return platform === "windows"
    ? "terra-imperii-launcher-windows-x64.exe"
    : "terra-imperii-launcher-linux-x64";
}

/** The launcher is a file of its own in a release, so its notices must be there too, and not only in the zip. */
export function licensesAsset(platform: Platform): string {
  return `terra-imperii-licenses-${platform}-x64.txt`;
}

export function gameProgram(platform: Platform): string {
  return platform === "windows" ? "TerraImperiiGame.exe" : "TerraImperiiGame.x86_64";
}

export function launcherProgram(platform: Platform): string {
  return platform === "windows" ? "TerraImperii.exe" : "TerraImperii";
}

export function withVersion(settings: string, version: string): string {
  const line = /^config\/version=".*"$/m;
  if (!line.test(settings)) throw new Error("project.godot has no config/version line.");
  return settings.replace(line, `config/version="${version}"`);
}
