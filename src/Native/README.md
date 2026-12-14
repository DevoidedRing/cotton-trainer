# Optional in-game module

Not part of the download, and Cotton Trainer works without it.

With it, the trainer's reads and writes of game data happen inside the game, once per frame, instead of from the outside.
Build it with `build.bat` (Visual Studio with C++ and the Windows SDK), then copy `out\CottonTrainer.Native.dll` into the
game folder as `version.dll`. Delete that `version.dll` to remove it. The trainer uses it when it finds it.
