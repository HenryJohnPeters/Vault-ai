// AREA 69 store screenshots: drives the preview into six real gameplay states, captures them at 1920 x 1080
// and composes each into a captioned store frame (Google Play: 16:9 landscape, JPEG, no alpha).
//
//   1. start the preview:  cd dotnet && dotnet run --project Area69.Preview -- --port 5069 --fresh
//   2. run this:           node tools/playtest/store.js [--out dir]
//
// Raw captures go to dotnet/out/store/raw/, composed frames to docs/store/ (or --out).
// Every caption describes something the game really does; the art in the frame is the game itself.
'use strict';
const path = require('path');
const fs = require('fs');
const { chromium } = require('playwright');
const { open, ROOT } = require('./lib');

const args = process.argv.slice(2);
const outIdx = args.indexOf('--out');
const OUT = outIdx >= 0 ? path.resolve(args[outIdx + 1]) : path.join(ROOT, 'docs', 'store');
const RAW = path.join(ROOT, 'dotnet', 'out', 'store', 'raw');
const FONTS = path.join(ROOT, 'Assets', 'Area69', 'Resources', 'Fonts');
const LOGO = path.join(ROOT, 'Assets', 'Area69', 'Branding', 'splash-logo-1280x600.png');

// headline (the {braces} word is hazard yellow), then the line under it
const FRAMES = [
  ['facility', 'Run the {last} secret bunker on Earth', 'Dig deeper, build rooms, keep the lights on and the specimens in.'],
  ['battle', 'Hold the line every {seven} days', 'The Extinction Event arrives on schedule. Your squad mostly does too.'],
  ['genetics', 'Mutate aliens. {Responsibly}-ish.', 'Catalysts, gene variants, synergies and the occasional extra arm.'],
  ['people', 'Hire the survivors {nobody} else would', 'Former mimes, wedding DJs and one man called Keith.'],
  ['expeditions', 'Scavenge the {wasteland}', 'Scout the ruins, meet the neighbours, bring back whatever is not nailed down.'],
  ['dave', 'Meet {D.A.V.E.}, your facility AI', 'He runs the bunker, files the paperwork and would like that noted.'],
];

async function capture() {
  fs.mkdirSync(RAW, { recursive: true });
  const t = await open({ width: 1280, height: 720, dpr: 1.5 });
  const go = async (screen, arg) => { await t.cheat('do=go&screen=' + screen + (arg ? '&arg=' + arg : '')); await t.calm(); };
  const quiet = async () => {
    await t.skip(300); await t.calm();
    for (let i = 0; i < 28 && await t.page.evaluate(() => !!document.querySelector('[data-id^="toast."]')); i++) await t.page.waitForTimeout(250);
  };
  const shot = async (name, ms) => { await t.settle(ms === undefined ? 600 : ms); await t.page.screenshot({ path: path.join(RAW, name + '.png') }); };
  try {
    await t.api('/api/reset?wipe=1&clock=2026-03-02T08:30:00');
    await t.page.reload();
    await t.page.waitForFunction(() => window.__a69 && window.__a69.version() >= 0);
    await t.page.evaluate(() => document.fonts.ready);
    await t.click('btn.newgame');
    await t.click('btn.newgame.start');
    await t.cheat('do=skiptutorial');
    await t.cheat('do=staffkit&kit=mid');
    await t.cheat('do=labkit&kit=mid');
    await t.cheat('do=missionkit&kit=rooms');
    for (const name of ['facility', 'genetics', 'people', 'expeditions', 'dave']) {
      await quiet();
      if (name === 'facility') await t.cheat('do=home'); else await go(name);
      await shot(name);
    }
    // a patrol fight, a couple of seconds in
    await quiet();
    await go('battle', 'patrol');
    await t.clickIf('btn.squad.best');
    if (await t.enabled('btn.battle.start')) {
      await t.click('btn.battle.start');
      await t.page.waitForTimeout(1200);
      if (await t.has('btn.battle.auto')) await t.click('btn.battle.auto');
      await t.page.waitForTimeout(1600);
      // the "AUTO" toast is for the player, not the store page
      for (let i = 0; i < 28 && await t.page.evaluate(() => !!document.querySelector('[data-id^="toast."]')); i++) await t.page.waitForTimeout(250);
      await shot('battle', 200);
    }
  } finally {
    const problems = await t.finish();
    for (const p of problems) console.error(p);
  }
}

function frameHtml(raw, headline, sub) {
  const font = (f) => 'file://' + path.join(FONTS, f);
  const h = headline.replace(/[&<>]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;' }[c])).replace(/\{([^}]+)\}/, '<em>$1</em>');
  return `<!doctype html><html><head><meta charset="utf-8"><style>
@font-face{font-family:Bangers;src:url("${font('Bangers-Regular.ttf')}")}
@font-face{font-family:Chakra;src:url("${font('ChakraPetch-Regular.ttf')}")}
@font-face{font-family:ChakraB;src:url("${font('ChakraPetch-Bold.ttf')}")}
html,body{margin:0;width:1920px;height:1080px;overflow:hidden;background:#0a1013}
.wall{position:absolute;inset:0;background:
  linear-gradient(90deg,transparent 0 318px,#060a0c 318px 320px,transparent 320px) 0 0/320px 100%,
  linear-gradient(0deg,transparent 0 638px,#060a0c 638px 640px,transparent 640px) 0 0/100% 640px,#111b1f;opacity:.9}
.tape{position:absolute;left:0;right:0;top:0;height:16px;background:repeating-linear-gradient(-45deg,#f2c11d 0 16px,#14181a 16px 32px);box-shadow:0 3px 0 #060a0c}
h1{position:absolute;left:96px;top:58px;margin:0;font:400 92px/1 Bangers;letter-spacing:1.5px;color:#f1f4ec;text-shadow:0 5px 0 #060a0c;max-width:1340px;white-space:nowrap}
h1 em{font-style:normal;color:#f2c11d}
p{position:absolute;left:100px;top:162px;margin:0;font:400 34px/1.2 Chakra;color:#acc0bd;max-width:1340px;white-space:nowrap}
.logo{position:absolute;right:72px;top:34px;width:300px}
.frame{position:absolute;left:200px;top:226px;width:1520px;height:855px;box-sizing:border-box;border:8px solid #47666f;border-bottom-color:#060a0c;border-right-color:#283c43;border-radius:18px 18px 0 0;overflow:hidden;background:#000}
.frame img{display:block;width:100%;height:100%}
</style></head><body><div class="wall"></div><div class="tape"></div>
<h1>${h}</h1><p>${sub}</p><img class="logo" src="file://${LOGO}">
<div class="frame"><img src="file://${raw}"></div></body></html>`;
}

async function compose() {
  fs.mkdirSync(OUT, { recursive: true });
  const browser = await chromium.launch();
  const page = await browser.newPage({ viewport: { width: 1920, height: 1080 }, deviceScaleFactor: 1 });
  const tmp = path.join(RAW, 'frame.html');
  let n = 0;
  for (const [name, headline, sub] of FRAMES) {
    const raw = path.join(RAW, name + '.png');
    if (!fs.existsSync(raw)) { console.error('missing capture: ' + name); continue; }
    fs.writeFileSync(tmp, frameHtml(raw, headline, sub));
    await page.goto('file://' + tmp);
    await page.evaluate(() => document.fonts.ready);
    await page.waitForTimeout(150);
    const file = path.join(OUT, String(++n).padStart(2, '0') + '-' + name + '.jpg');
    await page.screenshot({ path: file, type: 'jpeg', quality: 92 });
    console.log('wrote ' + path.relative(ROOT, file));
  }
  await browser.close();
}

(async () => {
  if (!args.includes('--compose-only')) await capture();
  await compose();
})().catch(e => { console.error(e); process.exit(1); });
