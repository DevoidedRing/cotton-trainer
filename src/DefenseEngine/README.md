# Defense engine

Auto parry and auto dodge. The trainer talks to it through `AutoDefense.cs`.

- The C# part finds the game's functions by signature, puts the engine's in-game part into the game, switches its features
  and takes everything out again. It checks every place before changing it and refuses to run when something doesn't match.
- `CottonTrainer.Defense.NativeDefensePayload` is the in-game part, as a compiled DLL. Its source is not included.
- Some of the internal error texts are in Chinese. The trainer never shows them.
