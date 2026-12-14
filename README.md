![Cotton Trainer](images/banner.png)

# Cotton Trainer

Trainer for God of War Ragnarök on PC. It's free, there's nothing to install, and all the cheats turn off when you
close it.

**[Download the latest version](../../releases/latest)**

![The menu](images/menu.png)

## How to use it

1. Download the zip and extract it somewhere.
2. Start the game.
3. Open `Cotton Trainer.exe`, load your save and turn on what you want.

Insert shows and hides the menu. You can also give any switch its own key: click **Set key** next to it, then press
the key.

You need 64-bit Windows 10 or 11 and game version 1.0.668.5700. If you have a different version the trainer will tell
you and leave the game alone.

## What's in it

**Combat**
- God mode, infinite health, no stagger
- One-hit kills and one-hit stun
- Damage, defense and stun multipliers
- Auto parry and auto dodge
- Damage numbers on screen

**Player**
- Infinite Spartan Rage and weapon energy, instant cooldowns
- Infinite arrows for your companion, and infinite bow energy when you play as Atreus
- Faster spear throws, 10 spears out at once, and a spear minigun (hold aim + throw)
- Instant max blade spin (hold R with the blades equipped)

**World and resources**
- Game speed, with keys for slow-mo and fast forward
- Wider field of view
- Set your Hacksilver and XP, or multiply what you earn
- Craft without materials
- Valhalla currencies

**Finding stuff**
- A list of everything on the map, so you can see what you're still missing
- Click something in the list and it gets marked in the game
- ESP that shows chests, ravens, artifacts and more through walls
- Raven locations for every realm

![ESP settings](images/esp.png)

## Before you use it

- Back up your saves first, mainly if you're going to change Hacksilver or XP. They're in
  `%USERPROFILE%\Saved Games\God of War Ragnarök`.
- Your antivirus might complain. The exe isn't signed and it edits the game's memory, so that's pretty normal for a
  trainer. Most of the code is here if you'd rather look through it and build it yourself.
- ESP, markers and damage numbers don't show up in exclusive fullscreen. Use borderless or windowed.
- Don't run another trainer at the same time.
- If it asks you to run it as administrator, that's because your game is running as administrator too.

To get rid of it, just delete the folder. Your settings are in there too.

## Something not working?

Open an [issue](../../issues) and tell me what you turned on, what happened, and where you were in the game. The version
number helps too.

## Building it

Install the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) and run `build.bat`. The zip ends up in
`release`.

- `src/CottonTrainer` is the program itself
- `src/DefenseEngine` is auto parry and auto dodge. The part that runs inside the game is only included as a compiled file,
  without its source
- `src/Native` is an optional extra that isn't in the download

---

Fan project, not affiliated with Sony or Santa Monica Studio.
