# Plan: the third-person camera never jumps (#114)

## What is wrong today, measured on `main`

A robot turned and walked in the quarry, in 1,266 pictures at 30 in a second. In 144 pictures the camera moved more than 15 cm nearer or farther, and the largest jump was 1.94 m. In 345 pictures the camera was less than 80 cm from the head. At the door of a house, the largest jump was 3.46 m.

- The rock counts only when the feet are on the site of the quarry. So the camera jumps when the body takes the last step onto it.
- The camera sees a wall only when the wall is already behind the body.
- In a house the camera stands high over the walls. At the door it falls down behind the body in one picture, through the wall.
- The rocks of the hills do not count at all.
- Nothing hides the body when the camera is at its head.

## Decisions of an agent

- The camera also looks to both sides of its line. A wall there pulls it a little, more and more until the wall is behind the body. So its distance changes only as fast as the player turns.
- The place of the camera is always on a free line from the eyes. This rule comes before the softness.
- Out of a house, the camera stays high until there is room behind the body.
- A body fades away when the camera is near, with the pattern that the changes of detail already use. Its shadow stays. Other people fade in the same way, because their heads can fill the picture too.
- Thin things, such as a rope or the leg of a crane, do not pull the camera. It would never rest.

## Pieces

1. `src/Play/Direct/CameraArm.cs`: the rule of the distance, with tests.
2. `src/Game/Play/CameraRoom.cs`: what is near the body: ground, trunks, houses, goods, rock.
3. `src/Game/Camera/BodyCamera.cs`: uses both.
4. `src/Game/People`: the fade.
5. `test/play/camera.txt`: a robot walks through the quarry and a house, and checks that nothing jumps.
