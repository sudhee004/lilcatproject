# Mochi 🐾

A tiny desktop kitten for Windows. Mochi climbs the edge of your window, chases a ball of yarn, and curls up for a nap while you work. Stroke her forehead with the pointer to hear her purr.

<p align="center">
  <img src="images/Mochi.gif" width="620" alt="Orange tabby and black-and-white Mochi showing their animated poses">
</p>

## Run Mochi on Windows

Use **64-bit Windows 10 or 11** with Windows PowerShell and .NET Framework 4.x. The project includes the animated poses, sounds, and icon. Building the app uses the C# compiler included with .NET Framework.

Open PowerShell in a folder where you can save files and run

```powershell
git clone https://github.com/sudhee004/lilcatproject.git
Set-Location .\lilcatproject
.\src\Build.ps1
.\src\Mochi.exe
```

You can also [download the source ZIP](https://github.com/sudhee004/lilcatproject/archive/refs/heads/main.zip), extract it, and open PowerShell in the folder containing this README. Run the last two commands above.

**After the first build**, double-click `Mochi.exe` in `src`. You can copy that single executable to a writable folder and run it offline. To keep previous meals when moving it, bring the neighboring `Data` folder too. Mochi starts manually after a restart.

If she is already running, opening the app again brings her back near the taskbar. Click the cat icon near the clock to restore her, or right-click it and choose **Exit Mochi** to quit.

## Meet both coats

Mochi starts as an **orange tabby**. Right-click her and choose **Coat → Black and white** to switch while she moves. The same controls and meal record work with both coats.

![Orange tabby sitting, waving, grooming and sleeping](images/Mochi-Tabby.png)

![Black-and-white kitten waving, grooming, stretching and napping](images/Mochi-3D.png)

## Play and care

| What you do | What Mochi does |
| --- | --- |
| Stroke her forehead back and forth or hold a click there | Closes her eyes and purrs |
| Tap her chest or tail | Meows or spins around |
| Tap a front paw, then click **Play with me?** | Offers a pink yarn ball you can pick up |
| Drag her across the desktop | Moves with you, including between monitors |
| Scroll the mouse wheel | Climbs up or hops down imaginary steps |
| Choose **Take a nap**, then tap her later | Curls up, wakes and stretches |
| Click the bowl, the meal bubble or the menu’s feed option | Eats the current meal and remembers it after a restart |

On a touchscreen, use a finger for taps and strokes. With a mouse or touchpad, move the pointer over her forehead. Drag farther than a short stroke to move her.

Right-click Mochi for **Climb window**, **Jump down**, **Turn around**, and three sizes. **Stay here** pauses roaming and scroll reactions. **Follow scrolling** controls wheel reactions separately. Some touchpads, full-screen windows and protected apps may limit these effects.

Turn **Cat sounds** or **Speech bubbles** on or off independently. **Read aloud** is optional and uses an installed Windows voice. Menu choices last for the session.

### Play with yarn

1. Right-click Mochi and choose **Play with yarn**. The pink ball appears beside her paws. You can also grab it when she brings it out on her own.
2. **Hold the left mouse button on the ball and drag it** up, down or sideways. On a touchpad, press and drag. She chases it and keeps batting at it if you hold it still. There’s no time limit while you hold the ball.
3. **Let go**. Mochi catches the ball, shows a heart and goes back to her usual routine.

A quick click on the ball or Mochi tosses the yarn instead. You can grab it again during the toss, or right-click and choose **Stop playing**.

## Feeding times

Mochi uses your computer’s local clock. Each meal is available once in its time window.

| Meal | Opens | Available until |
| --- | --- | --- |
| Breakfast | 9 am | 2 pm |
| Lunch | 2 pm | 8 pm |
| Dinner | 8 pm | Midnight |

At 2 pm, lunch replaces breakfast. At 8 pm, dinner replaces lunch. Missed meals do not stack. Right-click Mochi to see the current meal or the next feeding time. She can remind you while the app is open, and you choose when to feed her.

For one daily meal instead, right-click **Feeding schedule → Once at 1 pm**. The next launch returns to three meals. An old date-only record counts as lunch so the upgrade keeps that day's dinner available.

## How it works

Mochi is a C# Windows Forms app with a transparent, always-on-top window. The 3D model is rendered ahead of time. The app plays those frames locally and caches a limited number at a time. Four embedded audio clips provide a meow, a short mew, purring, and a bell.

Movement uses window boundaries and the direction of wheel events. The app does not read document text, capture the screen, listen to the microphone, or connect to a server. It saves only the date and name of the last meal in `Data\last-meal.txt` next to the executable.

## Build and test

From the repository root, run the interaction checks and build the app with

```powershell
.\src\Build.ps1 -Test
```

The tests use a separate meal folder and mute the test kitten. They cover both coats, embedded sounds, touch gestures, bubbles, scrolling, climbing, sleep, feeding and yarn. They briefly create Windows UI, so run them in a desktop session.

| Files | Purpose |
| --- | --- |
| [Mochi.cs](src/Mochi.cs), [Activities.cs](src/Activities.cs) | Main window, menus, reactions and greetings. Edit “Sudheesh” here to personalize the greeting |
| [Input.cs](src/Input.cs), [Motion.cs](src/Motion.cs) | Touch, pointer strokes, wheel steps and window edges |
| [Yarn.cs](src/Yarn.cs) | Picking up the yarn, chasing, tossing and catching |
| [Layer.cs](src/Layer.cs), [Chatter.cs](src/Chatter.cs) | Transparent frames and speech bubbles |
| [Meal.cs](src/Meal.cs), [Sounds.cs](src/Sounds.cs) | Daily meal and local audio |
| [render.cjs](src/render.cjs), [tabby.cjs](src/tabby.cjs) | 3D geometry, fur, shading and animation |
| [Check.cs](src/Check.cs) | Interaction tests |

### Optional artwork and audio tools

Only needed to change the included assets. To render new artwork, install Node.js with the `sharp` package and run these commands from `src`.

```powershell
npm install --no-save --package-lock=false sharp
node render.cjs --tabby
node render.cjs
node icon.cjs
node preview.cjs --tabby
node preview.cjs
```

The render commands regenerate `tabby.dat` and `kitten3d.dat`. The previews are still PNG and animated WebP files. With FFmpeg installed, `node showcase.cjs` also creates the animated GIF in this README. To rebuild the cleaned sounds, install Python with NumPy and FFmpeg, then run `.\build-sounds.ps1` from `src`. Run `.\Build.ps1` again to embed any changed assets.

The meows use George Miquilena’s recording and the purr comes from Adam Cuerden’s recording of Whiskers, edited by X!. See [sound sources and credits](src/Sound-credits.txt).
