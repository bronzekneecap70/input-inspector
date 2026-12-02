<p align="center"><img src="assets/icon-256.png" width="128" alt="Input Inspector icon"></p>

# Input Inspector

A small, free Windows program that checks your **mouse, keyboard, controller and webcam**.
Detective Ohms, a robot noir detective, walks you through each test.

Input Inspector **reads and tests only**. It changes no settings, installs nothing and needs no admin rights.
It starts **Offline** and asks before it goes online (only for bug reports, feature requests and update checks).

<p align="center"><img src="docs/overview.png" width="720" alt="Input Inspector overview"></p>

## What it checks

| Device | Tests |
|---|---|
| Mouse | Every button (left, right, middle, back, forward), double clicks by themselves, scroll wheel, polling rate |
| Keyboard | Every key on an on-screen keyboard (Full Size, TKL, 75%, 65% or 60%), double presses, how many keys work at once |
| Controller | Buttons, sticks, triggers, stick drift, rumble (Xbox-type controllers) |
| Webcam | Camera found and working, Windows camera privacy switches, which program uses the camera |

Each result is **CLEAN** (no problem found), **SUSPECT** (showed up once or twice, test again) or **GUILTY**
(happens again and again, the part is most likely faulty).

## Download and start

1. Download `InputInspector.exe` from the [newest release](https://github.com/bronzekneecap70/input-inspector/releases/latest).
2. Double-click it. It is one portable file: nothing to install.
3. Windows SmartScreen may say "Windows protected your PC" because the program is new and not signed.
   Click **More info**, then **Run anyway**.

Needs Windows 10 or 11 (64-bit).

**Updates:** gear menu > **Check for Updates**. Input Inspector downloads the new version from this page's Releases,
checks its SHA-256, restarts itself and closes the old version.

<p align="center"><img src="docs/keyboard.png" width="720" alt="Keyboard test"></p>

## Privacy

- Starts Offline. Click **Offline** (top left) to go online; it asks first. Click **Online** to go back Offline.
- Nothing is sent by itself: no device list, no user name, no PC name.
- The log stays on your PC (`%LOCALAPPDATA%\InputInspector\logs`), is kept for 7 days and holds no personal data.
  "Report a Bug" can attach it only when you tick the box, and you see it first.
- Settings are saved in `%LOCALAPPDATA%\InputInspector\settings.json`.

## Look and feel

- Light ("Case file") and dark ("Rainy night") themes; "Same as Windows" by default. Gear menu > Theme.
- Works in a normal window, full screen and on a tall (vertical) monitor.
- Holiday costumes for Detective Ohms near eight holidays (PC clock only). Turn them off in the gear menu.

## Build it yourself

```
python assets/fetch_font.py
dotnet run --project tests/InputInspector.Core.Tests
dotnet publish src/InputInspector.App -c Release -o out
```

C# / .NET 8 WPF, one self-contained `win-x64` file.

## Credits

- Fonts: [Special Elite](https://fonts.google.com/specimen/Special+Elite) (Apache License 2.0) and
  [VT323](https://fonts.google.com/specimen/VT323) (SIL Open Font License 1.1), downloaded at build time.
- Part of the Pixel Posse family of small PC helper programs.
