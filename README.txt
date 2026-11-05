Blacklisted
CAP4052 Game Project by Lenyn Murillo 6592137

An arcade escape racer. Dodge oncoming traffic on an endless three-lane
highway at up to 999 km/h until the three police cruisers chasing you crash.

UNITY VERSION
Unity [6000.x.xf1]  (Unity 6, Universal Render Pipeline, 2D Renderer)
Required packages (already listed in Packages/manifest.json, installed
automatically on first open): Input System, TextMeshPro, Universal RP.


LAUNCH STEPS
0. Clone the repo
1. Unzip the archive.
2. Open Unity Hub > Projects > Add > Add project from disk, and select the
   project folder (the one containing Assets, Packages and ProjectSettings).
3. Open it with the Unity version above. The first open rebuilds the
   Library folder and can take several minutes.
4. In the Project panel, open Assets/Scenes/Splash.
5. Press Play.

Scene order (File > Build Profiles > Scene List):
  0  Splash       disclaimer and credits
  1  Menu         title screen and car selector
  2  SampleScene  the race

Note: in the editor, Play starts from whichever scene is open. Start from
Splash to see the full flow. Opening SampleScene directly jumps straight
into a race.

If the Game view looks blurry, set its Scale slider to 1x. This is only an
editor preview setting and does not affect the game.


CONTROLS
Race
  A / Left Arrow          Move one lane left
  D / Right Arrow         Move one lane right
  Space / Left Shift      Nitro (hold)
  R                       Restart (after a run ends)
  M                       Back to menu (after a run ends)

Menu
  A / D, Arrow keys, or the on-screen arrows   Browse cars
  Enter or Play button                         Start a race

Splash
  Any key or click        Continue (after a short delay)


GOAL
Escape the police by making all three cops crash (ESCAPED = win).

- Cops crash into traffic when you drive past about 650 km/h, or when you
  dodge a car at the last second and it is revealed too late for the cop
  behind you.
- You lose by hitting traffic (WRECKED) or by letting the cops catch you or
  ram you (BUSTED).
- A weaving cop with strobing sirens is about to ram: switch lanes or hit
  nitro.
- Late dodges (NEAR MISS), dodged rams and cop takedowns give bonus points.
  Near misses also refill nitro.
- Your best score is saved and unlocks new cars in the menu.


KNOWN ISSUES
- During two-lane traffic walls, two cops can briefly overlap in the same
  lane before spreading back out.
- When a cop catches up in your lane, its sprite can draw over the player's
  car for a moment.
- Designed for 16:9 (1920x1080). Other aspect ratios may crop the HUD or
  show more of the roadside.
- Keyboard only: no gamepad or touch controls.
- No pause menu and no in-game volume settings.
- The best score and selected car are stored locally (PlayerPrefs). To reset
  them in the editor: Edit > Clear All PlayerPrefs.

NOTES
I really appreciate the opportunity to learn and put in practice this new thing I just learned in this class. It wasn't easy but it was interesting
and enjoyable to build. I had my midway version using certain songs and sprites, yet; I fixed that concern and now is good regarding copyright. Everything is
credited properly. Thanks!!!

CREDITS
See CREDITS.txt for assets, licenses, tutorials, code help and AI-use
disclosure.
