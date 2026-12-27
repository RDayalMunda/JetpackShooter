# Character template

The base body for JetpackShooter characters. Build your own character on top of it in Blender and export it as a GLB file.

> The game cannot load character mods yet. The template comes first, so models made with it will be ready.

| File | What it is |
| --- | --- |
| `CharacterTemplate.blend` | The body, its skeleton and an example ponytail. Made with Blender 5.3. |
| `BodyTexture.png` | The texture of the body, 1024 x 1024. Paint over it to make a new outfit. |
| `BodyTextureGuide.png` | Shows which part of the texture covers which part of the body. |
| `ExamplePlayer.glb` | The template exported as it is, to compare your own file with. |

## Make a character

1. Open `CharacterTemplate.blend` and save it under a new name.
2. Change the body, paint its texture, or add your own parts. For a new part, parent it to `Skeleton` and give it vertex weights. A part that does not bend, such as a helmet, needs only one bone with a weight of 1.
3. Drag the timeline to the markers **Stand**, **Run**, **Hold gun** and **Crouch** to see how your character bends. Go back to **Rest** when you are done.
4. Choose **File > Export > glTF 2.0**. Set the format to **glTF Binary (.glb)**, turn **Animation** off, and name the file `player.glb`.

## Rules

- **Keep the bone names.** The game finds the bones by name, such as `Hips` or `LeftUpperArm`. They are the names Unity uses for a humanoid.
- **Keep the rest pose:** arms straight out to the sides, facing the front view in Blender (-Y), feet on the ground at the center.
- **Keep the height near 1.8 m.**
- **Stay light.** The game runs on phones. The body has 1,644 triangles. Try to stay under 5,000 with everything you add, and use one 1024 x 1024 texture if you can.
- **Use at most 4 bones per vertex.**
- Delete the collection **Example hair** if you do not need it.

## Hair, capes and other loose parts

Bones whose name starts with `phys_` are meant to swing by themselves. Make a chain of them, attach the first one to a normal bone, and give your mesh weights for them. The example ponytail does this with `phys_hair_1`, `phys_hair_2` and `phys_hair_3`, attached to `Head`.

The swinging itself is planned and not in the game yet.
