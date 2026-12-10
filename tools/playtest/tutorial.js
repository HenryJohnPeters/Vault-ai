// AREA 69 playtest: a fresh save, played the way a new player would, by clicking what is on screen.
//
//   1. start the preview:  cd dotnet && dotnet run --project Area69.Preview -- --port 5069 --fresh
//   2. run this:           node tools/playtest/tutorial.js            (both widths)
//                          node tools/playtest/tutorial.js 1280       (one width)
//
// Screenshots go to dotnet/out/shots/<name>-<width>.png. Exit code 1 if the server threw, the page logged an
// error, or a step could not be done.
'use strict';
const { open } = require('./lib');

async function fresh(t) {
  await t.api('/api/reset?wipe=1');
  await t.page.reload();
  await t.page.waitForFunction(() => window.__a69 && window.__a69.version() >= 0);
  await t.page.evaluate(() => document.fonts.ready);
  await t.settle(200);
}

function check(t, ok, what) { if (!ok) t.problems.push('expectation failed: ' + what); return ok; }

// Follow the tutorial's own highlight until it finishes or reaches a step whose screen is not built yet.
async function followCoach(t, log) {
  let lastStep = '', stuck = 0, lastSig = '';
  for (let i = 0; i < 160; i++) {
    const s = await t.state();
    if (s.tutorial === 'done') return 'done';
    if (s.tutorial !== lastStep) {
      lastStep = s.tutorial; stuck = 0;
      log('  tutorial step: ' + s.tutorial + ' (target ' + s.tutorialTarget + ')');
      await t.calm();
      await t.clickIf('tut.show');
      await t.shot('tut-' + String(s.tutorialIndex + 1).padStart(2, '0') + '-' + s.tutorial);
      if (await t.has('tut.hide')) await t.click('tut.hide');
    }
    const s2 = await t.state();
    if (s2.dave) { await t.clickIf('dave.bubble'); continue; }
    const hl = s2.tutorialHighlight;
    const sig = [s2.tutorial, s2.screen, s2.modal, hl, s2.jobs.length, s2.rooms.length, s2.dug.join('.'), s2.aliens, s2.expeditions, s2.battle].join('|');
    if (hl && hl.indexOf('stub') >= 0) return s2.tutorial;                       // the coach is pointing into an unbuilt screen
    if (s2.screen !== 'facility' && await t.has('btn.stub.back')) return s2.tutorial;
    if (hl && sig !== lastSig && await t.enabled(hl)) { lastSig = sig; await t.click(hl); stuck = 0; continue; }
    // nothing new to press: something is on a timer, so let time pass
    lastSig = '';
    await t.skip(20);
    if (++stuck > 30) { t.problems.push('tutorial stuck at step ' + s2.tutorial + ' (highlight ' + hl + ')'); return s2.tutorial; }
  }
  t.problems.push('tutorial did not finish in the step budget');
  return 'budget';
}

async function clickFirstThatChanges(t, ids, changed) {
  for (const id of ids) {
    if (!(await t.enabled(id))) continue;
    const before = changed(await t.state());
    await t.click(id);
    if (changed(await t.state()) !== before) return id;
  }
  return null;
}

async function play(width, log) {
  const t = await open({ width });
  try {
    await fresh(t);
    log('title');
    check(t, await t.has('btn.newgame'), 'title shows New Facility');
    check(t, !(await t.has('btn.continue')), 'fresh install has no Continue');
    await t.shot('01-title');
    await t.click('btn.settings'); await t.shot('02-settings-from-title'); await t.back();

    log('new game');
    await t.click('btn.newgame');
    await t.click('btn.name.random');
    await t.type('input.name', 'Playtest Hollow');
    await t.click('mode.hardcore'); await t.shot('03-newgame');
    await t.click('mode.standard');
    await t.click('btn.newgame.start');
    let s = await t.state();
    check(t, s.screen === 'facility' && s.inGame, 'new game lands on the facility');
    check(t, s.facility === 'Playtest Hollow', 'facility takes the typed name (got ' + s.facility + ')');
    await t.shot('04-facility-first');

    log('tutorial');
    const reached = await followCoach(t, log);
    log('  tutorial followed to: ' + reached);
    s = await t.state();
    await t.shot('05-tutorial-reached');
    if (reached !== 'done') {
      // The remaining steps need screens that are still stubs: check the coach copes, then skip like a player would.
      await t.cheat('do=home');
      await t.calm();
      await t.clickIf('tut.show');
      await t.click('tut.skip'); await t.shot('06-skip-confirm');
      // Host rule: only nodes with a handler take taps. A tap on the dialog's own body must not fall through to the scrim.
      const box = await t.page.locator(t.sel('btn.confirm.yes')).boundingBox();
      await t.page.mouse.click(box.x + box.width / 2, box.y - 40);
      await t.settle();
      check(t, (await t.state()).modals === 1, 'a tap on a dialog body leaves the dialog open');
      await t.click('btn.confirm.yes');
      check(t, (await t.state()).tutorial === 'done', 'Skip Orientation ends the tutorial');
    }
    await t.calm();

    log('build');
    await t.give('all', 400);
    // the tutorial ends wherever its last step happened (the expeditions screen); go back to the base like a player would
    for (let i = 0; i < 4 && (await t.state()).screen !== 'facility'; i++) { await t.click('btn.back'); await t.calm(); }
    await t.click('btn.build'); await t.shot('10-build-tray');
    for (const cat of ['science', 'military', 'life', 'infra']) await t.click('tab.build.' + cat);
    await t.click('info.build.quarters'); await t.shot('11-room-info'); await t.click('btn.info.ok');
    await t.click('card.build.quarters'); await t.shot('12-placing');
    s = await t.state();
    const cellsOf = st => { const c = []; for (let y = 0; y < st.depth; y++) for (let x = 0; x < 9; x++) c.push('cell.' + x + '.' + y); return c; };
    let placed = await clickFirstThatChanges(t, cellsOf(s), st => st.rooms.length);
    if (!placed) {
      // The orientation fills the first two floors. The placing bar must say so and point at the shovel; then do as told.
      const hint = (await t.page.content()).indexOf('Dig first') >= 0;
      check(t, hint, 'with no two-cell space left, the placing bar says to dig first');
      await t.click('btn.mode.done');
      s = await t.state();
      const row = s.dug.length;
      for (const x of [4, 3, 2]) {                    // sink the lift shaft a level, then dig outwards from it, one cell at a time
        await t.click('btn.dig');
        await t.click('cell.' + x + '.' + row);
        await t.clickIf('btn.mode.done');
        await t.skip(300); await t.calm();
      }
      await t.click('btn.build');
      await t.click('tab.build.infra');
      await t.click('card.build.quarters');
      placed = await clickFirstThatChanges(t, cellsOf(await t.state()), st => st.rooms.length);
    }
    check(t, placed, 'a Living Quarters could be placed on some dug cell');
    await t.clickIf('btn.mode.done');
    await t.shot('13-building');

    log('dig');
    await t.click('btn.dig'); await t.shot('14-dig-mode');
    s = await t.state();
    const rock = []; for (let y = 0; y <= s.depth && y < s.maxDepth; y++) for (let x = 0; x < 9; x++) rock.push('cell.' + x + '.' + y);
    const dug = await clickFirstThatChanges(t, rock, st => st.jobs.length);
    check(t, dug, 'some rock could be dug');
    await t.clickIf('btn.mode.done');
    await t.skip(600);
    await t.calm();
    await t.shot('15-after-works');

    log('staff');
    s = await t.state();
    const reactor = s.rooms.find(r => r.def === 'reactor');
    await t.click('room.' + reactor.id); await t.shot('20-inspector');
    if (await t.enabled('staff.add.0')) {
      await t.click('staff.add.0'); await t.shot('21-pick-staff');
      const pick = (await t.tree()).find(n => n.id.indexOf('pick.') === 0 && !n.disabled);
      if (check(t, pick, 'the staff picker offers somebody')) await t.click(pick.id); else await t.back();
      check(t, (await t.state()).rooms.find(r => r.id === reactor.id).staff >= 1, 'assigning puts a person in the reactor');
    }
    await t.clickIf('btn.autoassign');
    const removal = (await t.tree()).find(n => n.id.indexOf('staff.remove.') === 0);
    if (removal) { await t.click(removal.id); await t.clickIf('btn.autoassign'); }
    await t.shot('22-staffed');

    log('upgrade');
    await t.give('all', 600);
    if (check(t, await t.enabled('btn.upgrade'), 'the reactor can be upgraded once affordable')) {
      await t.click('btn.upgrade'); await t.shot('23-upgrading');
      await t.skip(900);
      check(t, (await t.state()).rooms.find(r => r.id === reactor.id).level === 2, 'the upgrade completes to level 2');
    }
    await t.calm();
    await t.shot('24-upgraded');

    log('hud');
    for (const id of ['res.scrap', 'res.food', 'res.power', 'hud.day', 'hud.extinction', 'hud.daily', 'hud.incidents', 'hud.dave', 'hud.crews']) {
      if (!(await t.has(id))) { t.problems.push('missing HUD element ' + id); continue; }
      await t.click(id);
      await t.shot('30-hud-' + id.replace('.', '-'));
      s = await t.state();
      if (s.screen !== 'facility') await t.cheat('do=home');
      await t.calm();
    }
    await t.click('nav.more'); await t.shot('31-more'); await t.back();
    await t.click('nav.people'); await t.shot('32-people'); await t.back();
    check(t, (await t.state()).screen === 'facility', 'Back returns from a screen to the facility');

    log('settings');
    await t.click('hud.settings');
    for (const tab of ['sound', 'display', 'notify', 'privacy', 'files', 'about']) { await t.click('tab.settings.' + tab); await t.shot('40-settings-' + tab); }
    await t.click('tab.settings.display');
    await t.click('set.largetext'); await t.shot('41-large-text'); await t.click('set.largetext');
    await t.click('set.colouraids'); await t.click('set.colouraids');
    await t.click('tab.settings.sound'); await t.click('set.haptics'); await t.click('set.haptics');
    await t.click('tab.settings.files'); await t.type('input.rename', 'Renamed Hollow'); await t.click('btn.rename');
    check(t, (await t.state()).facility === 'Renamed Hollow', 'renaming the facility works');
    await t.back();

    log('away and back');
    await t.skip(3 * 3600, true);
    s = await t.state();
    if (check(t, s.modal === 'away', 'a long absence produces the While You Were Away report (modal ' + s.modal + ')')) { await t.shot('50-away'); await t.click('btn.away.ok'); }
    await t.calm();
    await t.back(); await t.shot('51-leave-confirm');
    check(t, (await t.state()).modal !== '', 'Back at the facility root asks before leaving');
    await t.click('btn.leave.title');
    check(t, (await t.state()).screen === 'title', 'leaving returns to the title');
    check(t, await t.has('btn.continue'), 'the title now offers Continue');
    await t.shot('52-title-with-save');
    await t.click('btn.files'); await t.shot('53-files'); await t.back();
    await t.click('btn.continue');
    s = await t.state();
    check(t, s.inGame && s.facility === 'Renamed Hollow', 'Continue restores the same facility');
    await t.calm();
    await t.shot('54-continued');
  } catch (e) {
    t.problems.push('playtest aborted: ' + e.message);
    try { await t.shot('zz-failure'); } catch (x) { /* nothing more to do */ }
  }
  return await t.finish();
}

(async () => {
  const widths = process.argv.length > 2 ? process.argv.slice(2).map(Number) : [1280, 1560];
  let bad = 0;
  for (const w of widths) {
    console.log('=== playtest at ' + w + 'x720 ===');
    const problems = await play(w, m => console.log(m));
    if (problems.length) { bad += problems.length; console.log('PROBLEMS (' + problems.length + '):\n  ' + problems.join('\n  ')); }
    else console.log('clean: no server exceptions, no console errors, every expectation met');
  }
  process.exit(bad ? 1 : 0);
})();
