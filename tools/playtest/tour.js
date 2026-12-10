// AREA 69 visual QA tour: drives the preview into representative states and photographs every screen,
// every overlay family and the main gameplay moments, so an art director can review the whole game at a glance.
//
//   1. start the preview:  cd dotnet && dotnet run --project Area69.Preview -- --port 5069 --fresh
//   2. run this:           node tools/playtest/tour.js [width ...] [--out dir] [--dpr 1|2]
//
// Defaults to 1280 (16:9) and 1560 (19.5:9). Screenshots go to dotnet/out/tour/<width>/NN-name.png.
// Exit code 1 if the server threw or the page logged an error.
'use strict';
const path = require('path');
const fs = require('fs');
const { open, ROOT } = require('./lib');

const args = process.argv.slice(2);
const outIdx = args.indexOf('--out');
const OUT = outIdx >= 0 ? path.resolve(args[outIdx + 1]) : path.join(ROOT, 'dotnet', 'out', 'tour');
const dprIdx = args.indexOf('--dpr');
const DPR = dprIdx >= 0 ? Number(args[dprIdx + 1]) : 1;
const widths = args.filter((a, i) => /^\d+$/.test(a) && args[i - 1] !== '--dpr').map(Number);

async function reload(t) {
  await t.page.reload();
  await t.page.waitForFunction(() => window.__a69 && window.__a69.version() >= 0);
  await t.page.evaluate(() => document.fonts.ready);
  await t.settle(200);
}

async function tour(width) {
  const t = await open({ width, dpr: DPR });
  const dir = path.join(OUT, String(width));
  fs.mkdirSync(dir, { recursive: true });
  let n = 0;
  const snap = async (name, ms) => {
    await t.settle(ms === undefined ? 450 : ms);
    const file = path.join(dir, String(++n).padStart(2, '0') + '-' + name + '.png');
    await t.page.screenshot({ path: file });
    return file;
  };
  const go = async (screen, arg) => { await t.cheat('do=go&screen=' + screen + (arg ? '&arg=' + arg : '')); await t.calm(); };
  // let toasts from earlier steps expire so every shot shows the screen as a player arriving would see it
  const quiet = async () => {
    await t.skip(300); await t.calm();
    // toasts live a few seconds of app time: wait them out (at most 7 s)
    for (let i = 0; i < 28 && await t.page.evaluate(() => !!document.querySelector('[data-id^="toast."]')); i++) await t.page.waitForTimeout(250);
  };
  // the first element whose data-id starts with a prefix
  const first = async (prefix) => t.page.evaluate(p => { const e = document.querySelector('[data-id^="' + p + '"]'); return e ? e.dataset.id : null; }, prefix);
  try {
    await t.api('/api/reset?wipe=1&clock=2026-03-02T08:30:00');
    await reload(t);
    await snap('title-fresh', 900);
    await t.click('btn.newgame');
    await snap('newgame');
    await t.click('btn.newgame.start');
    await snap('facility-day1', 700);
    // the tutorial coach as a brand new player sees it
    await t.clickIf('tut.show');
    await snap('tutorial-coach');
    await t.calm();

    // ---- a lived-in facility
    await t.cheat('do=skiptutorial');
    await t.cheat('do=staffkit&kit=mid');
    await t.cheat('do=labkit&kit=mid');
    await t.cheat('do=missionkit&kit=rooms');
    await t.skip(120);
    await t.calm();
    await go('facility');
    await snap('facility-mid', 700);
    if (await t.has('hud.more')) { await t.click('hud.more'); await snap('hud-more'); await t.back(); }
    if (await t.has('hud.stores')) { await t.click('hud.stores'); await snap('hud-stores'); await t.back(); }
    const st = await t.state();
    const room = st.rooms.find(r => r.def === 'hydro') || st.rooms[1];
    if (room && await t.has('room.' + room.id)) { await t.click('room.' + room.id); await snap('room-inspector'); await t.back(); }
    await t.cheat('do=say&text=' + encodeURIComponent('Good morning. Nobody died overnight, which I am choosing to call a personal best.'));
    await snap('dave-bubble', 1400);
    await t.calm();
    await t.cheat('do=toast&tone=good&text=' + encodeURIComponent('Hydroponics upgraded to level 2'));
    await t.cheat('do=toast&tone=bad&text=' + encodeURIComponent('Containment breach in sector 3'));
    await snap('toasts', 300);
    await t.calm();

    if (await t.has('nav.more')) { await t.click('nav.more'); await snap('more-menu'); await t.back(); }
    if (await t.has('hud.extinction')) { await t.click('hud.extinction'); await snap('extinction-popover'); await t.back(); }

    for (const s of ['people', 'specimens', 'genetics', 'breeding', 'expeditions', 'research', 'workshop', 'robots',
      'dave', 'incidents', 'daily', 'trade', 'codex', 'records', 'shop', 'sharecard', 'settings']) {
      await quiet();
      await go(s);
      const now = await t.state();
      await snap(s + (now.screen !== s ? '-refused' : ''));
      // open a detail sheet where a screen has one
      const detail = { people: 'person.', specimens: 'spec.', research: 'research.', expeditions: 'loc.' }[s];
      if (detail) {
        const id = await first(detail);
        if (id) { await t.click(id); await snap(s + '-detail'); await t.calm(); }
      }
      await t.cheat('do=home');
    }

    // ---- a fight: the perimeter alert, best squad, a few rounds, then the result
    await quiet();
    await go('facility');
    // the perimeter alert when patrols are open; otherwise straight to a patrol's prep screen
    const alert = (await t.has('alert.patrol')) ? 'alert.patrol' : (await t.has('alert.battle')) ? 'alert.battle' : '';
    if (alert) await t.click(alert); else await go('battle', 'patrol');
    if (await t.has('btn.battle.start')) {
      await snap('battle-prep');
      await t.clickIf('btn.squad.best');
      if (await t.enabled('btn.battle.start')) {
        await t.click('btn.battle.start');
        await snap('battle-start', 1200);
        if (await t.has('btn.battle.auto')) await t.click('btn.battle.auto');
        await t.page.waitForTimeout(2500);
        await snap('battle-mid', 200);
        for (let i = 0; i < 120 && !(await t.has('btn.result.ok')); i++) await t.page.waitForTimeout(250);
        await snap('battle-result', 900);
        await t.clickIf('btn.result.ok');
        await t.calm();
      }
    }

    // an incident with choices
    await t.cheat('do=eventbig&n=3');
    await go('incidents');
    await snap('incident-open');
    await t.calm();

    // a confirm dialog: leave to title
    await go('settings');
    if (await t.has('set.leave')) { await t.click('set.leave'); await snap('dialog-confirm'); await t.back(); }

    // ---- the run-over report
    await t.cheat('do=runover&reason=' + encodeURIComponent('The goose got into the reactor. Again.'));
    await t.calm();
    await go('runover');
    await snap('runover');

    // ---- title with a save to continue
    await t.api('/api/reset');
    await reload(t);
    await snap('title-continue', 900);
  } catch (e) {
    t.problems.push('tour: ' + e.message);
  }
  const problems = await t.finish();
  return { dir, problems };
}

(async () => {
  const list = widths.length ? widths : [1280, 1560];
  let bad = 0;
  for (const w of list) {
    const r = await tour(w);
    console.log(w + ': ' + r.dir);
    for (const p of r.problems) { console.log('  PROBLEM ' + p); bad++; }
  }
  process.exit(bad ? 1 : 0);
})();
