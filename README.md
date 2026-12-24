<div align="center">

<img src="assets/icon-256.png" width="140" alt="Input Inspector icon: Detective Ohms, a pixel-art robot detective in a fur hat">

# Input Inspector

**A free checkup for your mouse, keyboard, controller and webcam.**
*Every button has a story. The detective finds it.*

![Windows 10/11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6)
![No install](https://img.shields.io/badge/install-none%20needed-2ea44f)
![Read and test only](https://img.shields.io/badge/changes-none%2C%20read%20and%20test%20only-9A9DA5)
![Free](https://img.shields.io/badge/price-free-ffc83d)

</div>

<p align="center"><a href="https://github.com/bronzekneecap70/PixelPosse"><b>🔥 Part of the Pixel Posse</b></a>: eight free Windows helpers with pixel-art mascots. Get them all in one download.</p>

> [!WARNING]
> **This is a very early version.** Not all features have been fully tested, so please use Input Inspector at your
> own risk and be careful. Undo buttons are a feature of the Pixel Posse programs, but do not count on them.

<div align="center">

<img src="docs/overview.png" width="760" alt="Input Inspector: the Overview page with four device cards">

</div>

---

## 🔎 What is this?

Does your mouse double-click when you click once? Does one key on your keyboard sometimes do nothing? Does your
character walk on its own when you do not touch the controller? Input Inspector tests the device and tells you.

| Device | What it tests |
|---|---|
| 🖱️ **Mouse** | All 5 buttons (left, right, middle, back, forward), double clicks by themselves, scroll wheel, polling rate, and the **Aim Check**: real DPI, shaky tracking and angle snapping |
| ⌨️ **Keyboard** | Every key on an on-screen keyboard (Full Size, TKL, 75%, 65% or 60%), double presses, how many keys work at once |
| 🎮 **Controller** | Buttons, sticks, triggers, stick drift and rumble (Xbox-type controllers) |
| 📷 **Webcam** | Is the camera found and working, a live **Picture Test** with the real frame rate and picture size, and do the Windows camera privacy switches let programs use it |

Your guide is **Detective Ohms**, a pixel-art robot detective from the old country, in a fur hat with a magnifier
and a bristle mustache. He treats every faulty switch like a suspect. Expect wisdom like
*"In mother country, mouse clicks YOU."*

> **Input Inspector reads and tests only.** It changes no settings, installs nothing and needs no admin rights.
> It starts **Offline** and asks before it goes online.

---

## 🕵️ Every test ends with a verdict

| Verdict | Meaning |
|---|---|
| ✅ **CLEAN** | No problem found. |
| ❔ **SUSPECT** | A problem showed up once or twice. Test again to be sure. |
| ❌ **GUILTY** | The problem happens again and again. The part is most likely faulty. |

The verdict is always a word and a sign, not only a color. Point at a verdict to see what it means.

---

## 🧭 How it works

**🖱️ Mouse**
Click each button on the big pad. Each button lights up while you hold it and counts its clicks. A worn switch
sometimes sends two clicks when you click once: Input Inspector catches clicks that come faster than a person can
click. Roll the wheel both ways, then move the mouse in fast circles to measure the **polling rate** (how many times
per second the mouse reports to Windows, for example 1000 Hz).

The **Aim Check** reads the raw counts the sensor sends:
- **Real DPI:** hold the left button and move the mouse 10 cm, 4 inches or the length of a bank card. You see the DPI the sensor really uses.
- **Shaky Tracking:** let go of the mouse for 5 seconds. A good sensor sends nothing; movement means dust on the sensor or a bad surface.
- **Angle Snapping:** draw one slow line by hand. If it comes out perfectly level, the mouse straightens your lines (a setting in the maker's app).

<img src="docs/mouse.png" width="640" alt="Mouse page with the click pad and the polling rate">

**⌨️ Keyboard**
Pick the size that looks like your keyboard, then press every key once. Held keys light up, tested keys turn grey.
Hold several keys together (for example W, A, S, D, Shift and Space) to see how many keys your keyboard reports at
once. Keys are found by their place on the board, so the test works with every keyboard language.

<img src="docs/keyboard.png" width="640" alt="Keyboard page with the size picker and the on-screen keyboard">

**🎮 Controller**
Press every button and move both sticks: the dots follow your sticks and the bars follow the triggers.
**Check Drift** asks you to let go of the controller for a few seconds and measures if a stick moves by itself.
**Rumble Left** and **Rumble Right** run each motor for one second.

<img src="docs/controller.png" width="640" alt="Controller page with sticks, triggers, buttons, drift check and rumble">

**📷 Webcam**
Input Inspector lists your cameras, shows if Windows reports a problem with one, and reads the three Windows camera
privacy switches. **Start Picture Test** shows the live picture and measures the real frame rate and picture size for
5 seconds. The camera is on only until you click **Stop** or leave the page, and the picture is never saved or sent.
**Open Camera Privacy Settings** opens the Windows page if a switch is off. Input Inspector never changes a privacy switch.

<img src="docs/webcam-light.png" width="640" alt="Webcam page in the light theme">

---

## 🌗 Light, dark and vertical monitors

- Gear menu > **Theme**: **Same as Windows** (the start setting), **Dark** ("Rainy night") or **Light** ("Case file").
- Works in a normal window, full screen and on a vertical monitor. In a tall window the tabs move to the top.
- The window always opens on your main monitor, and the title bar matches the theme.

## 🎃 Holiday costumes

Near Halloween, Christmas, New Year, Valentine's Day, St. Patrick's Day, Easter, 4th of July and Thanksgiving,
Detective Ohms wears a costume and has holiday lines. It starts 7 days before the holiday and stops 1 day after it.
It uses only your PC clock. Gear menu > **Holiday costumes** turns them off.

---

## 🔒 Privacy

Short version: **the detective investigates your devices, not you.**

- ❌ No account, no ads, no tracking.
- ❌ It never sends your device list, your user name or your PC name.
- ❌ It never asks for admin rights.
- ✅ **You control the network with one button** next to the gear. Every new copy starts **Offline** (grey) and makes
  no connections at all. Click it to go **Online** (green): Input Inspector asks first. Click it again to go back Offline.
- ✅ Online, Input Inspector still connects only when you click:

| Feature | What is sent |
|---|---|
| Check for Updates | Nothing about you. It asks GitHub for the newest release on this page. With **Update**, it downloads the new `InputInspector.exe` and checks its SHA-256 before use. |
| Report a Bug | Only what you type, the program version, and (only if you tick the box) today's log. You see the full log first. |
| Request a Feature | Only what you type, plus the program version. |

- The log stays on your PC (`%LOCALAPPDATA%\InputInspector\logs`), is kept for 7 days, and hides your user folder,
  user name and PC name. Device names are not logged.
- Settings are saved in `%LOCALAPPDATA%\InputInspector\settings.json`.

---

## 🚀 Get started

1. Open the [**newest release**](https://github.com/bronzekneecap70/input-inspector/releases/latest) and download **`InputInspector.exe`**.
2. Double-click it. It is one portable file: you do not need to install anything.

**Requirements:** Windows 10 or 11 (64-bit).

**Updates:** gear menu > **Check for Updates**. If a new version is ready, click **Update Now**. Input Inspector tells
you that the update cannot be undone from inside the program (old versions stay on the Releases page), then downloads
the new version, checks it, starts it and closes the old one.

### First start: Chrome and Windows warnings

Input Inspector is a small free program. It does not have a paid certificate, so Chrome and Windows do not know it
yet. They show a warning the first time. The warning does not mean that the file is dangerous.

**Chrome says "InputInspector.exe isn't commonly downloaded"**

1. Open the downloads list (**Ctrl+J**) or click the download icon at the top right.
2. Click **⋮** (three dots) next to `InputInspector.exe`.
3. Click **Keep**. If Chrome asks again, click **Keep anyway**.

**Windows says "Windows protected your PC"**

1. Click **More info**.
2. Click **Run anyway**.

Windows asks only the first time for each version.

> Only do this for a copy that you got from the Releases page of this repository. Never run a copy from another website.
> Each release also has `InputInspector.exe.sha256`, so you can check the file.

---

## ⚠️ Good to know

- Windows keeps a few keys for itself: the **Windows key** opens Start and **Print Screen** may take a screenshot. That is normal.
- The **Fn** key and the light keys on small keyboards are not shown: the keyboard handles them itself and never tells Windows, so no program can test them.
- The controller test uses XInput, so it works with Xbox controllers and most PC gamepads. Some other controllers need their own driver or Steam Input.
- A **SUSPECT** verdict is not a final answer. Test again, try another USB port, and for a wireless device, move it closer.

## 🛠️ Build it yourself

```
python assets/fetch_font.py
dotnet run --project tests/InputInspector.Core.Tests
dotnet publish src/InputInspector.App -c Release -o out
```

C# / .NET 10 WPF, one self-contained `win-x64` file. `assets/make_art.py` draws Detective Ohms, his holiday costumes and the icon.

**Credits:** Fonts [Special Elite](https://fonts.google.com/specimen/Special+Elite) (Apache License 2.0) and
[VT323](https://fonts.google.com/specimen/VT323) (SIL Open Font License 1.1), downloaded at build time; the license
texts are built into the program. Part of the **Pixel Posse** family of small PC helper programs.

## 💬 A note from the creator

This program is part of the Pixel Posse, a side project I built to make game settings and everyday PC problems easier to figure out.

A heads-up: I don't have the time to learn all of this on my own, so AI helped write the code. If that's not for you, this is your warning.

This is my first time making something like this, so please be careful. Read what the program tells you before you click, and don't push any changes you're unsure about.

If something could be easier, please send a **Request a Feature**. Your idea might help you and a lot of other people too. If something goes wrong, please send a **Report a Bug** so I can track it down and fix it. You'll find both in the gear menu.

Thanks for giving the posse a try!

<div align="center">

<img src="assets/ohms-full-body.png" width="96" alt="Detective Ohms, full body">

*Case closed, da.* 🔎

</div>
