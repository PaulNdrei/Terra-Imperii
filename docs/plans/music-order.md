# Plan: the music in a changing order (#310)

- [ ] `Play/Hearing/MusicOrder`: a bag of pieces, a wish for the hour, and the theme only for the start menu.
- [ ] `Play/Hearing/MusicRests`: 10 to 20 seconds, and 2 to 3 minutes after each second piece.
- [ ] `Play/Hearing/MusicDip`: how many decibels the music goes down under a call.
- [ ] `MusicPlayer` lives outside of the scene, so a new city does not begin the music again.
- [ ] A robot game proves the load and the achievement. A film with sound proves the loudness.
- [ ] `product.md`, `art/music/AGENTS.md`, `MusicLibrary.cs` and the test of the keys follow.

## Decisions of an agent

- A people without a piece before begins with any piece but the theme. The start menu begins with the theme.
- Each people keeps its own memory for the time of the program.
- A piece that would begin under a call waits for its end. The slider of the music does not wait.
- With the sounds at zero, nobody hears the call, so the music stays.
- The horn that the slider of all sound plays leaves the music as it is: the player judges the loudness there.
- The end of a piece need not prepare the next one, so its test goes away.
