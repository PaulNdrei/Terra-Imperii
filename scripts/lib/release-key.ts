// The line of src/Updates/ReleaseKey.cs that holds the public key.
const emptyKey = 'public const string Public = "";';

export function noKeyYet(source: string): boolean {
  return source.includes(emptyKey);
}

export function withPublicKey(source: string, key: string): string {
  if (!noKeyYet(source)) throw new Error("The code already has a release key.");
  return source.replace(emptyKey, () => `public const string Public = "${key}";`);
}
