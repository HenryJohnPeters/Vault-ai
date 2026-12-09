// AREA 69 playtest: expeditions, battles and Extinction Events, played by clicking what is on screen.
//
//   1. start a preview:  cd dotnet && dotnet run --project Area69.Preview -- --port 5072 --dir /tmp/a69-missions --fresh
//   2. run this:         node tools/playtest/missions.js --port 5072            (both widths)
//                        node tools/playtest/missions.js --port 5072 1280       (one width)
//      (A69_URL=http://host:port works too. The default port is the shared 5069.)
//
// What it plays, per width:
//   the orientation up to the capture fight; that fight by hand, turn by turn, following the coach
//   the first expedition and its report (the rest of the orientation)
//   expeditions until one comes back with a decision; the decision; the claim
//   a capture fight or a patrol on AUTO, a recapture (pause, step away, come back, withdraw), an auto-resolve
//   an Extinction Event: briefing with and without the forecast, a win, a loss in standard, a loss in hardcore
//   a late-game save: big squads, bosses, long names, large text, reduced motion
// Screenshots go to dotnet/out/shots/g2/<name>-<width>.png. Exit code 1 if the server threw, the page logged an
// error, or an expectation failed.
'use strict';
const fs = require('fs');
const path = require('path');
const args = process.argv.slice(2);
const portAt = args.indexOf('--port');
if (portAt >= 0) { process.env.A69_URL = 'http://127.0.0.1:' + args[portAt + 1]; args.splice(portAt, 2); }
const { open, SHOTS } = require('./lib');
fs.mkdirSync(path.join(SHOTS, 'g2'), { recursive: true });

function check(t, ok, what) { if (!ok) t.problems.push('expectation failed: ' + what); return ok; }
const shot = (t, name, ms) => t.shot('g2/' + name, ms);

async function fresh(t, seed) {
  await t.api('/api/reset?wipe=1' + (seed ? '&seed=' + seed : ''));
  await t.page.reload();
  await t.page.waitForFunction(() => window.__a69 && window.__a69.version() >= 0);
  await t.page.evaluate(() => document.fonts.ready);
  await t.settle(200);
}

async function newGame(t, name, mode) {
  await t.click('btn.newgame');
  await t.type('input.name', name);
  await t.click('mode.' + (mode || 'standard'));
  await t.click('btn.newgame.start');
}

// Follow the coach's highlight until the tutorial reaches `until` (a step id) or ends.
async function followCoach(t, log, until) {
  let lastStep = '', stuck = 0, lastSig = '';
  for (let i = 0; i < 220; i++) {
    const s = await t.state();
    if (s.tutorial === 'done' || s.tutorial === until) return s.tutorial;
    if (s.tutorial !== lastStep) { lastStep = s.tutorial; stuck = 0; log('  tutorial step: ' + s.tutorial); await t.calm(); if (await t.has('tut.hide')) await t.click('tut.hide'); }
    const s2 = await t.state();
    if (s2.dave) { await t.clickIf('dave.bubble'); continue; }
    const hl = s2.tutorialHighlight;
    const sig = [s2.tutorial, s2.screen, s2.modal, hl, s2.jobs.length, s2.rooms.length, s2.dug.join('.'), s2.aliens, s2.expeditions, s2.battle].join('|');
    if (hl && sig !== lastSig && await t.enabled(hl)) { lastSig = sig; await t.click(hl); stuck = 0; continue; }
    lastSig = '';
    await t.skip(20);
    if (++stuck > 40) { t.problems.push('tutorial stuck at step ' + s2.tutorial + ' (highlight ' + hl + ', screen ' + s2.screen + ', modal ' + s2.modal + ')'); return s2.tutorial; }
  }
  t.problems.push('tutorial did not reach ' + until + ' in the step budget');
  return 'budget';
}

// What the battle screen is showing right now, read off the page the way a player would.
async function battleView(t) {
  await t.settle();
  return await t.page.evaluate(() => {
    const q = s => Array.from(document.querySelectorAll(s));
    return {
      abil: q('[data-id^="abil."]').map(e => ({ id: e.getAttribute('data-id'), off: e.classList.contains('off') })),
      targets: q('[data-id^="unit."]').filter(e => /TARGET|CHOOSE/.test(e.innerText)).map(e => e.getAttribute('data-id')),
      units: q('[data-id^="unit."]').length,
      confirm: !!document.querySelector('[data-id="btn.abil.confirm"]'),
      result: !!document.querySelector('[data-id="btn.result.ok"]'),
      fight: !!document.querySelector('[data-id="btn.battle.auto"]'),
    };
  });
}

// Give orders by hand for up to `turns` of our turns (0 = until it ends). Returns the number of orders given.
async function fightByHand(t, log, turns, useCoach) {
  let given = 0, idle = 0;
  for (let i = 0; i < 2400; i++) {
    const v = await battleView(t);
    if (v.result || !v.fight) break;
    if (v.abil.length === 0) { if (++idle > 600) { t.problems.push('battle stalled waiting for a turn'); break; } await t.page.waitForTimeout(120); continue; }
    idle = 0;
    if ((await t.state()).dave) await t.clickIf('dave.bubble');
    if (useCoach && given < 3) {
      // the orientation coach must be pointing at something pressable on every one of our turns
      const hl = (await t.state()).tutorialHighlight;
      if (!check(t, hl && (hl.indexOf('abil.') === 0 || hl.indexOf('unit.') === 0 || hl === 'btn.abil.confirm'), 'coach points at an order during the capture fight (got ' + hl + ')')) return given;
      await t.click(hl);
      if (hl.indexOf('abil.') !== 0) given++;
      continue;
    }
    const usable = v.abil.filter(a => !a.off);
    if (usable.length === 0) { await t.click('btn.battle.auto'); break; }
    // rotate through what is on offer so every kind of ability gets pressed at some point
    const want = usable[given % usable.length].id;
    await t.click(want);
    let w = await battleView(t);
    if (w.targets.length === 0 && !w.confirm) { await t.click(want); w = await battleView(t); }   // toggled it off: put it back
    if (w.confirm) { await t.click('btn.abil.confirm'); given++; }
    else if (w.targets.length > 0) { await t.click(w.targets[given % w.targets.length]); given++; }
    else { await t.click(usable[0].id); const x = await battleView(t); if (x.targets.length > 0) { await t.click(x.targets[0]); given++; } else if (x.confirm) { await t.click('btn.abil.confirm'); given++; } }
    if (turns && given >= turns) break;
  }
  return given;
}

// Wait for the fight on screen to end and its result page to appear.
async function waitForResult(t, what, seconds) {
  const until = Date.now() + (seconds || 240) * 1000;
  while (Date.now() < until) {
    const v = await battleView(t);
    if (v.result) return true;
    await t.page.waitForTimeout(150);
  }
  t.problems.push(what + ': no result page after ' + (seconds || 240) + ' s');
  return false;
}

async function autoToEnd(t, what, seconds) {
  if (await t.has('btn.battle.auto')) {
    if ((await t.text('btn.battle.speed') || '').indexOf('1') >= 0) await t.clickIf('btn.battle.speed');
    if ((await t.text('btn.battle.auto') || '').indexOf('ON') < 0) await t.clickIf('btn.battle.auto');
  }
  return await waitForResult(t, what, seconds);
}

async function resultText(t) { return await t.page.evaluate(() => document.body.innerText); }

async function pickSquad(t, n) {
  // tick the first n available people in the roster, the way a player would
  const tree = await t.tree();
  const picks = tree.filter(x => x.id.indexOf('pick.') === 0 && !x.disabled).slice(0, n);
  for (const p of picks) await t.click(p.id);
  return picks.length;
}

async function play(width, log) {
  const t = await open({ width });
  try {
    // ------------------------------------------------------------------ orientation: the capture fight, by hand
    await fresh(t, 6901);
    await newGame(t, 'Missions Hollow');
    log('orientation to the capture fight');
    let step = await followCoach(t, log, 'capture');
    check(t, step === 'capture', 'the orientation reaches the capture step (got ' + step + ')');
    await t.calm();
    if (await t.has('tut.hide')) await t.click('tut.hide');
    let s = await t.state();
    check(t, s.tutorialHighlight === 'alert.battle', 'the coach points at the vents alert (got ' + s.tutorialHighlight + ')');
    await t.click('alert.battle');
    s = await t.state();
    check(t, s.screen === 'battle' && s.arg === 'tutorial', 'the alert opens the capture briefing');
    await shot(t, '01-tutorial-briefing');
    check(t, !(await t.enabled('btn.battle.autoresolve')), 'the first fight cannot be auto-resolved');
    await t.click('btn.battle.autoresolve');
    check(t, (await t.state()).toasts > 0 || (await t.state()).lastToast !== '', 'a disabled button says why when tapped');
    await t.click('btn.squad.clear');
    check(t, !(await t.enabled('btn.battle.start')), 'no squad, no fight');
    s = await t.state();
    check(t, s.tutorialHighlight === 'btn.squad.best', 'with nobody picked the coach points at Best Available (got ' + s.tutorialHighlight + ')');
    await t.click('btn.squad.best');
    s = await t.state();
    check(t, s.tutorialHighlight === 'btn.battle.start', 'with a squad the coach points at the start button (got ' + s.tutorialHighlight + ')');
    await t.click('btn.battle.start');
    s = await t.state();
    check(t, s.battle === 'tutorial', 'the capture fight starts (battle "' + s.battle + '")');
    check(t, s.music === 'battle', 'battle music plays (got ' + s.music + ')');
    await shot(t, '02-tutorial-fight-start', 900);
    let orders = await fightByHand(t, log, 2, true);
    await shot(t, '03-tutorial-fight-mid', 500);
    // tapping somebody who is not a legal target explains instead of acting
    const mine = (await t.tree()).find(n => n.id === 'unit.0');
    if (mine) { await t.click('unit.0'); if ((await t.state()).modal === 'fighter') { await shot(t, '04-fighter-dossier'); await t.click('btn.fighter.ok'); } }
    orders += await fightByHand(t, log, 0, false);
    log('  orders given by hand: ' + orders);
    check(t, orders >= 2, 'the capture fight took orders by hand');
    await waitForResult(t, 'tutorial capture', 120);
    s = await t.state();
    await shot(t, '05-tutorial-result', 900);
    let text = await resultText(t);
    if (s.aliens === 0) {
      // lost it: the orientation offers another go
      log('  the goblin won the first round; trying again on AUTO');
      await t.click(await t.has('btn.result.retry') ? 'btn.result.retry' : 'btn.result.ok');
      for (let i = 0; i < 6 && (await t.state()).aliens === 0; i++) {
        if ((await t.state()).screen !== 'battle') await t.click('alert.battle');
        await t.clickIf('btn.squad.best'); await t.click('btn.battle.start');
        await autoToEnd(t, 'tutorial retry');
        if ((await t.state()).aliens === 0) await t.click(await t.has('btn.result.retry') ? 'btn.result.retry' : 'btn.result.ok');
      }
    }
    check(t, (await t.state()).aliens >= 1, 'winning the capture fight puts the goblin in containment');
    check(t, /VICTORY|Victory/.test(await resultText(t)), 'the result page carries a victory stamp');
    await t.click('btn.result.ok');
    s = await t.state();
    check(t, s.screen === 'facility' && s.battle === '', 'the result returns to the facility (screen ' + s.screen + ')');
    check(t, s.tutorial === 'mutate', 'the orientation moves on to the genetics step (got ' + s.tutorial + ')');

    // ------------------------------------------------------------------ orientation: first expedition and its report
    log('orientation: expedition and claim (genetics steps skipped by cheat)');
    await t.cheat('do=missionkit&kit=tut&step=exphq');
    step = await followCoach(t, log, 'expedition');
    check(t, step === 'expedition', 'the orientation reaches the expedition step (got ' + step + ')');
    await t.calm();
    if (await t.has('tut.hide')) await t.click('tut.hide');
    // by hand from here, taking pictures on the way
    for (let i = 0; i < 6 && (await t.state()).screen !== 'expeditions'; i++) { const hl = (await t.state()).tutorialHighlight; if (!hl) break; await t.click(hl); }
    s = await t.state();
    check(t, s.screen === 'expeditions', 'the coach leads to the expedition map (screen ' + s.screen + ')');
    await shot(t, '10-map-first');
    check(t, /^loc\./.test(s.tutorialHighlight || ''), 'the coach points at a reachable location (got ' + s.tutorialHighlight + ')');
    await t.click(s.tutorialHighlight);
    await shot(t, '11-location-sheet');
    check(t, (await t.state()).tutorialHighlight === 'btn.exp.plan', 'the coach points at Assemble Squad');
    await t.click('btn.exp.plan');
    await shot(t, '12-planner-empty');
    check(t, !(await t.enabled('btn.exp.send')), 'an expedition cannot leave without a squad');
    check(t, (await t.state()).tutorialHighlight === 'btn.squad.best', 'the coach points at Best Available in the planner');
    await t.click('btn.squad.best');
    await shot(t, '13-planner-squad');
    check(t, (await t.state()).tutorialHighlight === 'btn.exp.send', 'the coach points at Send');
    await t.click('btn.exp.send');
    await t.skip(2);
    s = await t.state();
    check(t, s.expeditions === 1, 'the expedition leaves (count ' + s.expeditions + ')');
    check(t, s.tutorial === 'claim', 'the orientation moves on to the claim step (got ' + s.tutorial + ')');
    await t.calm();
    if (await t.has('tut.hide')) await t.click('tut.hide');
    await shot(t, '14-map-team-out');
    const card = (await t.tree()).find(n => n.id.indexOf('exp.card.') === 0);
    if (check(t, card, 'the team has a card on the map screen')) {
      await t.click(card.id);
      check(t, (await t.state()).modal === 'exlog', 'a team that is out opens its radio log');
      await shot(t, '15-radio-log');
      await t.skip(1800);
      await t.calm();
      if ((await t.state()).modal === 'exlog') { await shot(t, '16-radio-log-back'); await t.click('btn.exlog.report'); }
      else await t.click((await t.state()).tutorialHighlight || card.id);
      if ((await t.state()).modal !== 'report') await t.click(card.id);
      check(t, (await t.state()).modal === 'report', 'a returned team opens its report (modal ' + (await t.state()).modal + ')');
      await shot(t, '17-report-first');
      check(t, (await t.state()).tutorialHighlight === 'btn.report.claim', 'the coach points at Claim (got ' + (await t.state()).tutorialHighlight + ')');
      const before = (await t.state()).res;
      await t.click('btn.report.claim');
      const after = (await t.state()).res;
      check(t, Object.keys(after).some(k => after[k] > before[k]), 'claiming puts something in the stores');
      await shot(t, '18-report-claimed');
      await t.clickIf('btn.report.file'); await t.clickIf('btn.report.close');
    }
    step = await followCoach(t, log, 'never');
    check(t, step === 'done', 'the orientation can be finished through these screens (ended at ' + step + ')');
    await t.calm();

    // ------------------------------------------------------------------ expeditions with decisions
    log('expeditions until one brings back a decision');
    await t.cheat('do=missionkit&kit=rooms');
    await t.cheat('do=missionkit&kit=nets&n=2');
    await t.cheat('do=missionkit&kit=strong&n=4');
    await t.give('all', 3000);
    await t.cheat('do=go&screen=expeditions');
    await t.calm();
    await shot(t, '20-map');
    // a place we cannot go yet explains itself
    const locs = (await t.tree()).filter(n => n.id.indexOf('loc.') === 0).map(n => n.id);
    check(t, locs.length >= 10, 'every location is on the map (' + locs.length + ')');
    let lockedShown = false;
    for (const id of locs.reverse()) {
      await t.click(id);
      if (!(await t.enabled('btn.exp.plan'))) {
        await shot(t, '21-location-locked'); lockedShown = true;
        await t.click('btn.exp.plan');
        check(t, (await t.state()).modal === 'loc', 'a locked location stays put and says why');
        await t.click('btn.close'); break;
      }
      await t.click('btn.close');
    }
    check(t, lockedShown, 'a locked location shows its unlock reason');
    await t.click('btn.exp.help'); await shot(t, '22-map-help'); await t.calm();

    let decided = 0, captureFight = false;
    for (let round = 0; round < 8 && decided === 0; round++) {
      const open = (await t.tree()).filter(n => n.id.indexOf('loc.') === 0).map(n => n.id);
      let sent = false;
      for (const id of open) {
        await t.click(id);
        if (await t.enabled('btn.exp.plan')) {
          await t.click('btn.exp.plan');
          await t.click('tab.exp.tier.1');
          await t.click('obj.specimens');
          await t.click('tab.exp.risk.reckless');
          await t.click('tab.exp.doctrine.aggressive');
          await t.click('btn.squad.best');
          await t.clickIf('exp.meds.plus');
          if (round === 0) await shot(t, '23-planner-orders');
          if (await t.enabled('btn.exp.send')) { await t.click('btn.exp.send'); sent = true; }
          else { await t.back(); }
          break;
        }
        await t.click('btn.close');
      }
      if (!check(t, sent, 'an expedition could be sent (round ' + round + ')')) break;
      await t.skip(4 * 3600);
      await t.calm();
      if ((await t.state()).screen !== 'expeditions') await t.cheat('do=go&screen=expeditions');
      const back = (await t.tree()).filter(n => n.id.indexOf('exp.card.') === 0);
      if (round === 0) await shot(t, '24-map-team-back');
      for (const c of back) {
        await t.click(c.id);
        if ((await t.state()).modal !== 'report') { await t.calm(); continue; }
        const dec = (await t.tree()).filter(n => n.id.indexOf('btn.dec.') === 0);
        if (dec.length > 0) {
          await shot(t, '25-report-decision');
          // prefer the option that starts a fight (a capture), otherwise the first one that is allowed
          const fightOpt = dec.find(n => /\.1$/.test(n.id) && !n.disabled && /Wrestle/.test(''));
          const isCapture = /cornered a wild specimen/.test(await resultText(t));
          const want = isCapture ? dec.find(n => n.id === 'btn.dec.0.1' && !n.disabled) : null;
          const pick = want || dec.find(n => !n.disabled);
          if (check(t, pick, 'a decision has an option that can be taken')) {
            await t.click(pick.id);
            decided++;
            if ((await t.state()).screen === 'battle' && (await t.state()).battle === 'capture') {
              captureFight = true;
              log('  capture fight from an expedition decision');
              await shot(t, '26-capture-fight', 900);
              await fightByHand(t, log, 2, false);
              await shot(t, '27-capture-fight-mid', 400);
              await autoToEnd(t, 'expedition capture');
              await shot(t, '28-capture-result', 900);
              await t.click('btn.result.ok');
              check(t, (await t.state()).screen === 'expeditions', 'the capture fight returns to the expedition screen (screen ' + (await t.state()).screen + ')');
              await t.calm();
              await t.click(c.id);
            }
            await shot(t, '29-report-decided');
          }
          // any decisions left: take the first allowed option of each
          for (let k = 0; k < 4; k++) {
            const left = (await t.tree()).filter(n => n.id.indexOf('btn.dec.') === 0 && !n.disabled);
            if (left.length === 0 || (await t.state()).modal !== 'report') break;
            await t.click(left[left.length - 1].id);
            if ((await t.state()).screen === 'battle' && (await t.state()).battle !== '') { await autoToEnd(t, 'second capture'); await t.click('btn.result.ok'); await t.calm(); await t.click(c.id); }
          }
        }
        if ((await t.state()).modal === 'report') {
          await t.clickIf('btn.report.claim');
          if (await t.has('btn.report.file')) await t.click('btn.report.file'); else await t.clickIf('btn.report.close');
        }
        await t.calm();
      }
    }
    check(t, decided > 0, 'an expedition came back with a decision and it was answered');
    log('  decisions answered: ' + decided + (captureFight ? ' (one by capture fight)' : ''));
    check(t, (await t.tree()).filter(n => n.id.indexOf('exp.card.') === 0).length === 0, 'filed reports leave the board');
    await shot(t, '30-map-empty-board');

    // ------------------------------------------------------------------ patrol on AUTO, recapture with pause / leave / withdraw, auto-resolve
    log('war room, patrol on AUTO');
    await t.cheat('do=missionkit&kit=loose');
    await t.cheat('do=go&screen=battle');
    await t.calm();
    await shot(t, '40-war-room');
    if (await t.enabled('btn.war.patrol')) {
      await t.click('btn.war.patrol');
      await shot(t, '41-patrol-briefing');
      await t.click('btn.squad.best');
      await t.click('tab.squad.staff'); await t.click('tab.squad.all');
      await shot(t, '42-patrol-squad');
      await t.click('btn.battle.start');
      check(t, (await t.state()).battle === 'patrol', 'the patrol fight starts');
      await shot(t, '43-patrol-fight', 1200);
      await t.click('btn.battle.speed');
      await t.click('btn.battle.auto');
      await shot(t, '44-patrol-fight-auto', 2500);
      await waitForResult(t, 'patrol on AUTO');
      await shot(t, '45-patrol-result', 900);
      await t.click('btn.result.ok');
      s = await t.state();
      check(t, s.battle === '' && s.screen === 'battle', 'the patrol result returns to the war room (screen ' + s.screen + ')');
      check(t, !(await t.enabled('btn.war.patrol')), 'the perimeter is quiet after a patrol (cooldown shown)');
      await shot(t, '46-war-room-quiet');
    } else t.problems.push('expectation failed: a patrol is on offer once a Security Office stands');

    log('recapture: pause, step away, return, withdraw; then auto-resolve');
    const breach = (await t.tree()).find(n => n.id.indexOf('war.breach.') === 0);
    if (check(t, breach, 'the escaped specimen is listed in the war room')) {
      await t.click(breach.id);
      await shot(t, '47-breach-briefing');
      await pickSquad(t, 2);
      await t.click('btn.battle.start');
      check(t, (await t.state()).battle === 'breach', 'the recapture fight starts');
      await fightByHand(t, log, 1, false);
      await t.back();
      check(t, (await t.state()).modal === 'btpause', 'Back during a fight pauses it (modal ' + (await t.state()).modal + ')');
      await shot(t, '48-battle-paused');
      await t.click('btn.pause.leave');
      s = await t.state();
      check(t, s.battle === 'breach' && s.screen !== 'battle', 'stepping away keeps the fight pending (screen ' + s.screen + ')');
      await t.cheat('do=home');
      await t.calm();
      check(t, await t.has('alert.battle'), 'the facility shows the fight is waiting');
      await t.click('alert.battle');
      check(t, (await t.state()).screen === 'battle' && await t.has('btn.battle.retreat'), 'the alert returns to the same fight');
      // app to the background and back: still consistent
      await t.api('/api/pause?p=1'); await t.api('/api/pause?p=0'); await t.settle(300);
      await t.calm();
      check(t, (await t.state()).battle === 'breach', 'the fight survives the app being paused');
      if ((await t.state()).screen !== 'battle') await t.cheat('do=go&screen=battle');
      await t.click('btn.battle.retreat');
      await shot(t, '49-withdraw-confirm');
      await t.click('btn.confirm.yes');
      await waitForResult(t, 'withdrawal', 60);
      await shot(t, '50-withdraw-result', 900);
      check(t, /WITHDREW/i.test(await resultText(t)), 'withdrawing is stamped as such');
      await t.click('btn.result.ok');
      await t.calm();
      // it is still loose: send the whole squad and let DAVE do it
      if ((await t.state()).screen !== 'battle') await t.cheat('do=go&screen=battle');
      const again = (await t.tree()).find(n => n.id.indexOf('war.breach.') === 0);
      if (check(t, again, 'a specimen that was not recaptured is still at large')) {
        await t.click(again.id);
        await t.click('btn.squad.best');
        await t.click('btn.battle.autoresolve');
        await shot(t, '51-autoresolve-pick');
        await t.click('pick.defensive');
        s = await t.state();
        check(t, s.battle === '' && await t.has('btn.result.ok'), 'auto-resolve goes straight to the report');
        await shot(t, '52-autoresolve-result', 900);
        await t.click('btn.result.ok');
      }
    }
    await t.calm();

    // ------------------------------------------------------------------ Extinction Event: briefing, win
    log('extinction: briefing');
    await t.cheat('do=home'); await t.calm();
    await t.click('hud.extinction');
    await shot(t, '60-extinction-popover');
    await t.click('btn.ext.brief');
    s = await t.state();
    check(t, s.screen === 'battle' && s.arg === 'extinction', 'Full Briefing opens the dossier');
    await shot(t, '61-briefing-not-due');
    check(t, !(await t.enabled('btn.battle.start')), 'an event that is not due cannot be fought');
    await t.click('btn.battle.start');
    await t.cheat('do=missionkit&kit=forecast&v=1');
    await shot(t, '62-briefing-forecast');
    await t.cheat('do=missionkit&kit=overdue');
    await t.calm();
    if ((await t.state()).screen !== 'battle') await t.cheat('do=go&screen=battle&arg=extinction');
    await shot(t, '63-briefing-overdue');
    check(t, /Overdue|OVERDUE/.test(await resultText(t)), 'an overdue event states the siege penalty');
    check(t, (await t.state()).music === 'extinction', 'the briefing plays the extinction theme (got ' + (await t.state()).music + ')');
    await t.cheat('do=missionkit&kit=strong&n=14');
    await t.click('btn.squad.best');
    check(t, await t.enabled('btn.battle.start'), 'a due event can be fought with a squad');
    await t.click('btn.battle.start');
    s = await t.state();
    check(t, s.battle === 'extinction', 'the defence starts');
    check(t, s.music === 'boss', 'the defence plays boss music (got ' + s.music + ')');
    await shot(t, '64-extinction-wave1', 1500);
    await fightByHand(t, log, 3, false);
    await shot(t, '65-extinction-orders', 300);
    await t.click('btn.battle.speed'); await t.click('btn.battle.auto');
    await shot(t, '66-extinction-auto', 4000);
    await waitForResult(t, 'extinction (win)', 400);
    await shot(t, '67-extinction-aftermath', 1000);
    text = await resultText(t);
    check(t, /EXTINCTION AVERTED/.test(text), 'a strong squad averts the first Extinction Event (headline: ' + (text.match(/EXTINCTION AVERTED|THE LINE HELD|OVERRUN[^\n]*/) || ['?'])[0] + ')');
    await t.click('btn.result.ok');
    s = await t.state();
    check(t, s.battle === '' && s.extinctionIn > 0, 'after the event the calendar moves on (' + s.extinctionIn + ' days)');
    await t.calm();

    // ------------------------------------------------------------------ Extinction Event: loss in standard
    log('extinction: a loss in standard');
    await t.cheat('do=missionkit&kit=day&n=300');           // the next event is long overdue and far too strong for one person
    await t.cheat('do=go&screen=battle&arg=extinction');
    await t.calm();
    if ((await t.state()).screen !== 'battle') await t.cheat('do=go&screen=battle&arg=extinction');
    await t.clickIf('btn.squad.clear');
    await pickSquad(t, 1);
    await t.click('btn.battle.start');
    await autoToEnd(t, 'extinction (loss)', 400);
    await shot(t, '70-extinction-lost', 1000);
    text = await resultText(t);
    check(t, /OVERRUN \(BUT STILL HERE\)/.test(text), 'one person against a late event is overrun');
    check(t, /Taken:|Damaged:/.test(text), 'the aftermath lists what was taken or damaged');
    await t.click('btn.result.ok');
    s = await t.state();
    check(t, !s.runOver && s.inGame && s.battle === '', 'a standard loss leaves the facility running');
    await t.calm();

    // ------------------------------------------------------------------ Extinction Event: loss in hardcore
    log('extinction: a loss in hardcore');
    await t.cheat('do=missionkit&kit=mode&v=hardcore');
    await t.cheat('do=missionkit&kit=day&n=600');
    await t.cheat('do=go&screen=battle&arg=extinction');
    await t.calm();
    if ((await t.state()).screen !== 'battle') await t.cheat('do=go&screen=battle&arg=extinction');
    await shot(t, '71-briefing-hardcore');
    await t.clickIf('btn.squad.clear');
    await pickSquad(t, 1);
    await t.click('btn.battle.start');
    await autoToEnd(t, 'extinction (hardcore loss)', 400);
    await shot(t, '72-hardcore-fallen', 1000);
    check(t, /THE FACILITY HAS FALLEN/.test(await resultText(t)), 'a hardcore loss says the facility has fallen');
    await t.click('btn.result.ok');
    s = await t.state();
    check(t, s.runOver === true, 'a hardcore loss ends the run');
    check(t, s.errors === 0, 'no server exception after the run ended');
    await shot(t, '73-run-over', 900);
    check(t, s.screen === 'facility' || s.screen === 'runover' || s.screen === 'title', 'the run-over hand-over lands on a real screen (' + s.screen + ', modal ' + s.modal + ')');

    // ------------------------------------------------------------------ late game: big squads, bosses, long names, accessibility
    log('late game');
    await fresh(t, 4242);
    await newGame(t, 'The Very Long Named Subterranean Research Annexe');
    await t.cheat('do=skiptutorial');
    await t.calm();
    await t.cheat('do=staffkit&kit=late');
    await t.cheat('do=labkit&kit=late');
    await t.cheat('do=missionkit&kit=rooms');
    await t.cheat('do=missionkit&kit=forecast&v=1');
    await t.calm();
    await t.cheat('do=go&screen=expeditions');
    await t.calm();
    await shot(t, '80-late-map');
    const lateLoc = (await t.tree()).filter(n => n.id.indexOf('loc.') === 0).map(n => n.id);
    for (const id of lateLoc) {
      await t.click(id);
      if (await t.enabled('btn.exp.plan')) { await t.click('btn.exp.plan'); break; }
      await t.click('btn.close');
    }
    if (check(t, await t.has('tab.squad.specimens'), 'a late save can plan an expedition')) {
      await t.click('tab.squad.specimens'); await shot(t, '81-late-planner-specimens');
      await t.click('tab.squad.robots'); await shot(t, '82-late-planner-robots');
      await t.click('tab.squad.all'); await t.click('btn.squad.best');
      await shot(t, '83-late-planner');
      await t.cheat('do=pref&k=large&v=1');
      await shot(t, '84-late-planner-largetext');
      await t.cheat('do=pref&k=large&v=0');
    }
    await t.cheat('do=missionkit&kit=day&n=84');          // a late event: bosses, three waves
    await t.calm();
    await t.cheat('do=go&screen=expeditions');
    await t.calm();
    await shot(t, '84b-late-map-siege');
    await t.cheat('do=go&screen=battle&arg=extinction');
    await t.calm();
    if ((await t.state()).screen !== 'battle') await t.cheat('do=go&screen=battle&arg=extinction');
    await shot(t, '85-late-briefing');
    await t.click('btn.squad.best');
    await shot(t, '86-late-briefing-squad');
    await t.cheat('do=pref&k=large&v=1');
    await shot(t, '87-late-briefing-largetext');
    await t.click('btn.battle.start');
    check(t, (await t.state()).battle === 'extinction', 'the late defence starts');
    await shot(t, '88-late-fight-largetext', 2000);
    await t.cheat('do=pref&k=large&v=0');
    await fightByHand(t, log, 4, false);
    await shot(t, '89-late-fight', 600);
    const units = (await battleView(t)).units;
    check(t, units >= 9, 'a late fight fields big squads (' + units + ' units on screen)');
    await t.cheat('do=pref&k=aids&v=1');
    await shot(t, '90-late-fight-colouraids', 600);
    await t.cheat('do=pref&k=aids&v=0');
    // reduced motion: no step timing, the fight resolves to the next decision at once
    await t.cheat('do=pref&k=reduced&v=1');
    await t.clickIf('btn.battle.auto');
    await waitForResult(t, 'late extinction with reduced motion', 60);
    await shot(t, '91-late-aftermath', 600);
    await t.cheat('do=pref&k=reduced&v=0');
    await t.click('btn.result.ok');
    await t.calm();
    s = await t.state();
    check(t, s.battle === '', 'the late fight is over');
    check(t, s.errors === 0 && s.artErrors === 0, 'no server or art exceptions (' + s.errors + ' / ' + s.artErrors + ')');
  } catch (e) {
    t.problems.push('playtest aborted: ' + e.message);
    try { await shot(t, 'zz-failure'); } catch (x) { /* nothing more to do */ }
  }
  const final = await t.state();
  if (final.errors !== 0) t.problems.push('/api/state reports ' + final.errors + ' server errors');
  return await t.finish();
}

(async () => {
  const widths = args.length > 0 ? args.map(Number) : [1280, 1560];
  let bad = 0;
  for (const w of widths) {
    console.log('=== missions playtest at ' + w + 'x720 ===');
    const problems = await play(w, m => console.log(m));
    if (problems.length) { bad += problems.length; console.log('PROBLEMS (' + problems.length + '):\n  ' + problems.join('\n  ')); }
    else console.log('clean: no server exceptions, no console errors, every expectation met');
  }
  process.exit(bad ? 1 : 0);
})();
