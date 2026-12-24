# Plan: ship the license notices with the game (#112)

**Why:** the MIT license asks that each copy has the notice. A player without network, or who gets a copy from a friend, must have it too.

**What:** the build writes `LICENSES.txt` beside the game. The page of credits has a link that opens it.

| Gap                               | Decision (of an agent)                                                                                    |
| --------------------------------- | --------------------------------------------------------------------------------------------------------- |
| A file or a page?                 | A file, because a copy of the folder keeps it. A link in the credits, because no player finds the folder. |
| Where do the texts of Godot live? | Not in git. The build asks the same Godot, so an update of Godot cannot leave old notices.                |
| Which notices of .NET?            | Those of the runtime package that the export copies. The SDK has another list, for things we do not ship. |
| The launcher also contains .NET   | Its package has the same notices, and the install has both. One file is enough.                           |
| Our own license                   | It comes first in the file. It asks that each copy has its terms and the line of `NOTICE`.                |

**Test:** unit tests for the text, the robot game of the credits for the link, and `smoke-install` for the installed file.
