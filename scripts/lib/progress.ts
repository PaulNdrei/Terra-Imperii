import { extname } from "node:path";

export function progressName(file: string, description: string, when: Date): string {
  const words = description
    .toLowerCase()
    .replace(/[^\p{L}\p{N}]+/gu, "-")
    .replace(/^-|-$/g, "");
  if (words === "") throw new Error("Give a description of what the file shows.");
  const two = (value: number): string => String(value).padStart(2, "0");
  const day = [when.getFullYear(), two(when.getMonth() + 1), two(when.getDate())].join("-");
  const time = [when.getHours(), when.getMinutes(), when.getSeconds()].map(two).join("-");
  return `${day} ${time} ${words}${extname(file).toLowerCase()}`;
}
