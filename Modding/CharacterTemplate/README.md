# Character template

The base body for JetpackShooter characters. Build your own character on top of it in Blender and export it as a GLB file.

Character mods work in the Windows version of the game. A finished example is in `Modding/Samples/Red Ninja`.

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

## Put it in the game

1. Next to `JetpackShooter.exe`, open the folder `Mods`. Create it if it is not there.
2. Make a folder in it with the name of your character, and put `player.glb` inside:

   ```
   JetpackShooter.exe
   Mods
     Red Ninja
       player.glb
   ```
3. Start the game. The main menu shows your character and its name.

To change the character, open **Mods** in the main menu. It lists the default character and every mod in the folder. Your choice is used at once and is remembered. The button is only there when the folder has a mod.

- The mod replaces the body of everyone you see: bots, other players and the one in the menu. Only you see it. Your friends see what is in their own `Mods` folder.
- Until you choose, or if the mod you chose is gone, the game uses the first one by name that works.
- If a file cannot be used, the Mods screen says why. Correct the file and open the screen again.

## Rules

- **Keep the bone names.** The game finds the bones by name, such as `Hips` or `LeftUpperArm`. They are the names Unity uses for a humanoid.
- **Keep the rest pose:** arms straight out to the sides, facing the front view in Blender (-Y), feet on the ground at the center.
- **Keep the height near 1.8 m.** The game scales every character to the same height, and keeps its own arm and leg lengths. Hit areas are always those of the default body, so a mod gives no advantage.
- **Stay light.** The game runs on phones. The body has 1,644 triangles. Try to stay under 5,000 with everything you add, and use one 1024 x 1024 texture if you can.
- **Use at most 4 bones per vertex.**
- **Use simple materials.** The game reads the base color and its texture (PNG or JPEG). See-through places in a PNG texture are cut out, which works well for hair. For that, connect the Alpha of the texture to the Alpha of the material. The game does not read half-transparent glass, metal, glow, normal maps or shape keys.
- Delete the collection **Example hair** if you do not need it.

## Hair, capes and other loose parts

Bones whose name starts with `phys_` swing by themselves in the game. Make a chain of them, attach the first one to a normal bone, and give your mesh weights for them. The example ponytail does this with `phys_hair_1`, `phys_hair_2` and `phys_hair_3`, attached to `Head`.

They do not collide with walls or the ground, only with the head and the back.
