// `bun scripts/setup-screen.ts`: prepares a machine of GitHub to draw the game with its processor.
// `.github/actions/screen` keeps the folder of the packages for the next job.
import { homedir } from "node:os";
import { join } from "node:path";
import { installPackages, ubuntu } from "./lib/screen-packages.ts";

installPackages(ubuntu(join(homedir(), ".terra-imperii", "screen-packages")));
