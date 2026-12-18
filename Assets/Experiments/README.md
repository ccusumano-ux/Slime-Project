# Slime Dodge | GPT scene

Open **Assets/Experiments/GPT scene.unity** in Unity 6000.2.3f1 with URP 17.2 and the 2D Sprite package. Set Active Input Handling to Both or Input Manager (Old). Play in 16:9. Use A/D or arrows to run, Space to jump, Shift or X to plunge and P to pause. Enable Start In Arena on GameManager before Play to bypass the name screen.

## Scene ownership

| Select in the Hierarchy | Component | What to edit |
| --- | --- | --- |
| GameManager | SlimeArena and AudioSource | Start mode, recharge rule, classic cooldown, references to the other components, audio and pooled effects |
| Player prefab | SlimePlayer, Animator and SpriteRenderer | Run, jump and plunge speeds, Slime controller, preview sprite |
| Environment / Courtyard | SpriteRenderer | Painted background |
| Environment / Platforms | PlatformManager | Five anchor references and the three ledge renderers. Select this object with Gizmos on to see the landing surfaces. |
| ProjectileManager | ProjectileManager | First warning, opening attack interval, spin speed, Fire, Arrow and Pickaxe prefabs |
| SpikeManager | SpikeManager | First wave timing and Steel prefab. A row of 20 triple-blade groups covers the existing full-floor hazard. |
| Canvas | ArenaInterface | Home painting, Painted Sign font, life sprites, menus and HUD drawn by OnGUI |
| Each hazard prefab | FlipbookView, Animator, SpriteRenderer | Clip controller, initial frame, size and draw order |
| Main Camera | Camera, AudioListener | Orthographic scene view and audio |

SlimeSimulation is a plain C# class. SlimeArena creates it per run and advances it at 120 Hz. Only the simulation decides collisions, scores and spawn timing. Managers configure it at the start and present its state. The state object is not a scene component. The managers are explicitly wired via serialized fields, so no singleton or scene searches are required.

## Level layout

Move the five children of Environment / Platforms / Spawn Points before Play. Each marks a ledge's top center. Keep indices 1 and 3 (Spawn 2 and Spawn 4) within a full jump of the floor. Index 2 is the high perch. The layout chooses three distinct anchors, includes a central lower ledge, and excludes the last set. This uses the MainScene placement idea adapted to the 960 by 540 arena. Anchor positions are copied on restart. Runtime changes to anchor positions do not automatically update the separate web build.

## Repainting a strip

1. Edit a PNG in Art/Strips. Preserve its dimensions, name and .meta file. Unity imports each row as Multiple. Check Sprite Editor before changing slice IDs.
2. Select Player and open Window > Animation > Animator. Pose 0 means airborne, 1 means landing and 2 means idle. Dense selects the cyan branch. Each Any State transition is instantaneous with self-transition disabled. SlimePlayer drives Phase from speed and impact, so short hops skip unused drawings.
3. Open the Animation window to scrub the sprite keys. Green and Dense contain 24 cells each, 192 by 192. Indices 0–19 go from upward to downward motion, 20 is idle, 21–23 are compression and rebound. Keep the feet at (96,168) in each cell measured from the top left.
4. Open a hazard prefab to edit its controller. Arrow has eight frames, Fire six and Pickaxe sixteen. Each uses a single repeating flight state, synchronized to Phase. Steel uses a five-frame Warning state and eight-frame Up state linked by the Warning boolean. The 128 by 128 pickaxe frames already contain rotation. Do not rotate the transform a second time.

## Sharing and design choices

Share the complete Assets/Experiments folder and its metadata through version control, or import the Unity package into a compatible project. The local Web~ workspace is excluded. The scene is independent of the shipping build list. Back up hand edits before regenerating art.

- [Unity project organization](https://unity.com/how-to/organizing-your-project) informed the separation of Scripts, Prefabs, Animations and Art. Keep each asset with its .meta to preserve scene references.
- [Unity Prefabs](https://docs.unity3d.com/6000.0/Documentation/Manual/Prefabs.html) keep each moving object's art, controller and renderer together. A single scene manager references each reusable prefab.
- [Unity Learn on pooling](https://learn.unity.com/tutorial/65df850fedbc2a082fb11029) informed the separate reusable projectile lists and spike row. This avoids allocating a GameObject per attack.
- [Unity's modular architecture example](https://unity.com/how-to/get-started-with-scriptableobjects-demo) and [data separation guide](https://unity.com/how-to/separate-game-data-logic-scriptable-objects) explain why shared configuration can belong in assets. The scene currently has one ruleset, so its tuning stays on the responsible components. A shared ScriptableObject would become useful if multiple scenes need the same tuning. Mutable player state remains per run.
