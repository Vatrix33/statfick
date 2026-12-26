"use strict";
// Photographs the magic circles' pages (GM7 step D4; ../README.md) in Chromium 152, through Tools/Scripts/chromium.sh. Usage:
//   chromium.sh <this folder> --jobs=/abs/jobs.json --scale=1
// "circle" in a job: how wide the mock-up's circle has to be.
// A job: { page, width, height, out } makes one picture; with "times": [seconds, …] one a time, <out>-000.png and on, every animation of the
// page stopped at that moment of the page's own clock.
const { app, BrowserWindow } = require("electron");
const fs = require("fs");

const argument = name => process.argv.find(a => a.startsWith(`--${name}=`))?.slice(name.length + 3);
app.commandLine.appendSwitch("force-color-profile", "srgb");
app.commandLine.appendSwitch("force-device-scale-factor", "1");
app.commandLine.appendSwitch("disable-backgrounding-occluded-windows");

app.whenReady().then(async () => {
  // The page is zoomed rather than the screen: a window of odd size comes out whole. (One larger than the screen, 2560 x 1600 without a display, is refused below.)
  const scale = Number(argument("scale") ?? 1);
  const jobs = JSON.parse(fs.readFileSync(argument("jobs"), "utf8"));
  for (const job of jobs) {
    // Shown, but out of sight, as PaintReference's window: a hidden one draws no frames.
    const window = new BrowserWindow({ width: Math.ceil(job.width * scale), height: Math.ceil(job.height * scale), useContentSize: true, show: false, frame: false, x: -10000, y: -10000, opacity: 0, skipTaskbar: true,
      webPreferences: { sandbox: true, contextIsolation: true, backgroundThrottling: false, zoomFactor: scale } });
    window.showInactive();
    const page = window.webContents;
    await page.loadFile(job.page);
    const drawn = "new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)))";
    const [seenWide, seenHigh, inner, tall] = await page.executeJavaScript(`(async () => { await Promise.all([...document.fonts].map(f => f.load().catch(() => null))); await document.fonts.ready; await ${drawn};
      return [document.documentElement.clientWidth, document.documentElement.clientHeight, innerWidth, innerHeight]; })()`, true);
    if (inner !== job.width || tall !== job.height)
      throw new Error(`${job.out}: the window is ${inner} x ${tall}, not ${job.width} x ${job.height}`);
    // What the sheets call "as large as in the menu" has to be the mock-up's size, and a list row's small line stays one line.
    // (At 1.65 lines round to other pixels: up to 2 px.)
    if (job.circle) {
      const [wide, broken] = await page.executeJavaScript(`(() => {
        const breaks = e => { const all = document.createRange(); all.selectNodeContents(e); const ends = [...all.getClientRects()].map(r => r.bottom); return Math.max(...ends) - Math.min(...ends) > 6; };
        return [document.querySelector(".augment-panel > .augment-circle").getBoundingClientRect().width, [...document.querySelectorAll(".shop-row-main small")].filter(breaks).map(e => e.textContent)];
      })()`, true);
      if (Math.abs(wide - job.circle) > 2 || broken.length)
        throw new Error(`${job.out}: the circle is ${wide} px wide (${job.circle} in pages.py); rows that break: ${broken.join(", ") || "none"}`);
    }
    // The window may still show an older picture than its page is (a large sheet takes a while): a spot in the corner is put into the page, waited
    // for in the picture and taken out again, so what is written has all that was there before it.
    const wait = async there => {
      await page.executeJavaScript(there ? `{ const spot = document.createElement("i"); spot.id = "camera-spot"; spot.style = "position:fixed;right:0;bottom:0;width:3px;height:3px;background:#f0f;z-index:9999"; document.body.append(spot); } ${drawn}`
        : `document.getElementById("camera-spot").remove(); ${drawn}`, true);
      for (let tries = 0; tries < 200; tries++) {
        const picture = await page.capturePage(), last = picture.toBitmap().subarray(-4);
        if ((last[0] === 255 && last[1] === 0 && last[2] === 255) === there)
          return picture;
        await new Promise(r => setTimeout(r, 50));
      }
      throw new Error(`${job.out}: the window doesn't show the page`);
    };
    const shoot = async file => { await wait(true); fs.writeFileSync(file, (await wait(false)).toPNG()); };
    if (!job.times)
      await shoot(job.out + ".png");
    else
      for (let i = 0; i < job.times.length; i++) {
        await page.executeJavaScript(`for (const a of document.getAnimations()) { a.pause(); a.currentTime = ${job.times[i] * 1000}; } ${drawn}`, true);
        await shoot(`${job.out}-${String(i).padStart(3, "0")}.png`);
      }
    console.log(job.out, seenWide < inner || seenHigh < tall ? "DOESN'T FIT: it has scroll bars" : `${inner} x ${tall}`);
    window.destroy();
  }
  app.exit(0);
}).catch(error => { console.error(error); app.exit(1); });
app.on("window-all-closed", () => { });
