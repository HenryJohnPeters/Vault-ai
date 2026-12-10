// AREA 69 playtest: the paperwork screens (incidents, daily briefing, trade, records, shop, DAVE, run-over),
// played by clicking what is on screen.
//
//   1. start the preview:  cd dotnet && dotnet run --project Area69.Preview -- --port 5074 --fresh
//   2. run this:           node tools/playtest/bureau.js                (both widths, port 5074)
//                          node tools/playtest/bureau.js 1280           (one width)
//                          node tools/playtest/bureau.js 1560 5080      (one width, another port)
//                          A69_URL=http://127.0.0.1:5080 node tools/playtest/bureau.js
//
// Screenshots go to dotnet/out/shots/g4/<name>-<width>.png. Exit code 1 if the server threw, the page logged an
// error, or a step could not be done. Purchases only ever reach the preview's sandbox store.
'use strict';
const fs = require('fs');
const path = require('path');
const { open, SHOTS } = require('./lib');

function check(t, ok, what) { if (!ok) t.problems.push('expectation failed: ' + what); return ok; }

async function fresh(t) {
  await t.api('/api/reset?wipe=1');
  await t.page.reload();
  await t.page.waitForFunction(() => window.__a69 && window.__a69.version() >= 0);
  await t.page.evaluate(() => document.fonts.ready);
  await t.settle(200);
}

// Put DAVE and any dialog away. Toasts are plain boxes that never take a tap (host rule), so they are left to
// expire by themselves: they cannot get in the way of a click.
async function quiet(t) {
  await t.calm();
}

async function ids(t, prefix) { return (await t.tree()).filter(n => n.id && n.id.indexOf(prefix) === 0).map(n => n.id); }

async function goto(t, screen) {
  await t.cheat('do=home');
  await quiet(t);
  await t.click('nav.more');
  await t.click('more.' + screen);
  const s = await t.state();
  check(t, s.screen === screen, 'the More menu opens ' + screen + ' (on ' + s.screen + ', toast "' + s.lastToast + '")');
  await quiet(t);
}

async function clickFirstThatChanges(t, list, changed) {
  for (const id of list) {
    if (!(await t.enabled(id))) continue;
    const before = changed(await t.state());
    await t.click(id);
    if (changed(await t.state()) !== before) return id;
  }
  return null;
}

async function play(width, url, log) {
  const t = await open({ width, url });
  const shot = (name, ms) => t.shot('g4/' + name, ms);
  try {
    await fresh(t);

    // ------------------------------------------------------------------ a facility with the tutorial skipped
    log('new facility');
    await t.click('btn.newgame');
    await t.type('input.name', 'Paperwork Hollow');
    await t.click('mode.standard');
    await t.click('btn.newgame.start');
    await t.cheat('do=skiptutorial');
    await quiet(t);
    let s = await t.state();
    check(t, s.inGame && s.tutorial === 'done', 'the tutorial is skipped');
    await t.give('all', 900);
    for (let i = 0; i < 3; i++) await t.cheat('do=recruit');
    await t.cheat('do=alien');
    await quiet(t);

    // ------------------------------------------------------------------ incidents
    log('incidents');
    await t.cheat('do=event&id=__none__');                                   // unknown ids are ignored, not fatal
    let fired = 0;
    for (let n = 0; n < 40 && fired < 6; n++) {
      const before = (await ids(t, 'toast.')).length;
      await t.cheat('do=eventbig&n=' + n);
      const st = await t.state();
      if (st.lastToast && st.lastToast.indexOf('Incident reported') === 0 && (await ids(t, 'toast.')).length >= before) fired++;
      await quiet(t);
    }
    s = await t.state();
    check(t, s.screen === 'facility' && s.modals === 0, 'new incidents never interrupt: still on the facility with no dialog (modal "' + s.modal + '")');
    check(t, await t.has('hud.incidents'), 'the HUD has the incident bell');
    await shot('01-facility-bell');
    await t.click('hud.incidents');
    await quiet(t);
    check(t, (await t.state()).screen === 'incidents', 'the bell opens the in-tray');
    await shot('02-incidents-tray');
    let rows = await ids(t, 'inc.row.');
    check(t, rows.length >= 3, 'several incidents are waiting (' + rows.length + ')');

    let resolved = 0, checks = 0, outcomes = 0;
    for (let k = 0; k < rows.length && k < 6; k++) {
      if (!(await t.has(rows[k]))) continue;
      await t.click(rows[k]);
      await quiet(t);
      if (k < 3) await shot('03-incident-form-' + k);
      const tree = await t.tree();
      const choices = tree.filter(n => n.id && n.id.indexOf('btn.inc.choice.') === 0);
      if (choices.length === 0) {                                             // a notice: nothing to decide
        if (await t.has('btn.inc.file')) { await t.click('btn.inc.file'); }
        continue;
      }
      // a blocked choice must explain itself rather than act
      const blocked = choices.find(c => c.disabled);
      if (blocked) {
        await t.click(blocked.id);
        check(t, (await t.state()).toasts > 0, 'a blocked choice explains why on tap');
        await quiet(t);
      }
      // prefer a different letter each time, and make sure at least one skill check is attempted
      const open_ = choices.filter(c => !c.disabled);
      if (open_.length === 0) {
        if (await t.has('btn.inc.ignore')) { await t.click('btn.inc.ignore'); resolved++; if (await t.has('btn.inc.file')) await t.click('btn.inc.file'); }
        else await t.back();
        continue;
      }
      const texts = {};
      for (const c of open_) texts[c.id] = (await t.text(c.id)) || '';
      const withCheck = open_.filter(c => texts[c.id].indexOf('attempts it') >= 0);
      let pick = open_[k % open_.length];
      if (checks === 0 && withCheck.length > 0) pick = withCheck[0];
      if (texts[pick.id].indexOf('attempts it') >= 0) { checks++; check(t, /\d+%/.test(texts[pick.id]), 'a skill check shows its chance as a percentage: ' + texts[pick.id].replace(/\s+/g, ' ')); }
      await t.click(pick.id);
      await quiet(t);
      if (await t.has('btn.inc.file')) {
        resolved++; outcomes++;
        if (outcomes <= 3) await shot('04-incident-outcome-' + outcomes);
        if (k % 2 === 0 && await t.has('btn.inc.next')) { await t.click('btn.inc.next'); await quiet(t); if (await t.has('btn.inc.file')) await t.click('btn.inc.file'); else await t.back(); }
        else await t.click('btn.inc.file');
      } else { t.problems.push('choosing ' + pick.id + ' did not lead to an outcome page'); await t.back(); }
      await quiet(t);
      if ((await t.state()).screen !== 'incidents') await t.click('hud.incidents');
    }
    check(t, resolved >= 3, 'at least three incidents were resolved through the form (' + resolved + ')');
    check(t, checks >= 1, 'at least one skill check was attempted');
    await t.click('tab.inc.cabinet');
    await shot('05-incidents-cabinet');
    await t.click('tab.inc.tray');
    await shot('06-incidents-tray-after');
    await t.back();
    check(t, (await t.state()).screen === 'facility', 'Back leaves the in-tray');

    // ------------------------------------------------------------------ a new day: report, objectives, calendar, weekly
    log('a new day');
    await t.cheat('do=save');
    await t.skip(26 * 3600, true);                                          // away over midnight
    s = await t.state();
    check(t, s.day >= 2, 'a calendar day later it is survival day 2 (day ' + s.day + ')');
    if (check(t, s.modal === 'away', 'coming back shows the away report first (modal "' + s.modal + '")')) await t.click('btn.away.ok');
    s = await t.state();
    if (check(t, s.modal === 'dailyreport', 'then the morning briefing is offered (modal "' + s.modal + '")')) {
      await shot('10-daily-report-offered');
      await t.click('btn.dailyreport.ok');
    }
    await quiet(t);
    check(t, (await t.state()).modals === 0, 'the briefing closes with one tap');
    await t.click('hud.daily');
    await quiet(t);
    check(t, (await t.state()).screen === 'daily', 'the HUD opens the Daily Briefing');
    await t.click('tab.daily.report'); await shot('11-daily-report');
    check(t, !(await t.has('btn.daily.seen')), 'a briefing dismissed from the dialog is already initialled');
    await t.click('tab.daily.objectives'); await shot('12-daily-objectives');
    const claimsBefore = (await t.state()).res.vouchers;
    if (await t.has('btn.obj.claim.0')) {
      await t.click('btn.obj.claim.0');                                      // not finished: explains, pays nothing
      check(t, (await t.state()).res.vouchers === claimsBefore, 'an unfinished objective pays nothing');
      await quiet(t);
    }
    await t.click('tab.daily.calendar'); await shot('13-daily-calendar');
    await t.click('cal.step.6'); await shot('14-daily-calendar-special');
    await t.click('cal.step.0');
    if (check(t, await t.enabled('btn.cal.claim'), 'today\'s calendar envelope can be opened')) {
      await t.click('btn.cal.claim');
      check(t, (await t.state()).modal === 'calendar', 'opening the envelope shows what was in it');
      await shot('15-daily-calendar-reveal');
      await t.click('btn.cal.ok');
      check(t, !(await t.has('btn.cal.claim')), 'the envelope cannot be opened twice');
      await shot('16-daily-calendar-claimed');
    }
    await t.click('tab.daily.weekly'); await shot('17-daily-weekly');
    if (await t.has('btn.weekly.claim')) { await t.click('btn.weekly.claim'); await quiet(t); }   // not finished: explains
    await t.back();

    // ------------------------------------------------------------------ comms room, then a trade
    log('trade');
    await t.give('all', 2000);
    await t.cheat('do=roomlevel&room=command&n=2');                          // the Command Centre gates the comms room and DAVE's modules
    await quiet(t);
    await t.give('all', 2000);
    await t.click('btn.build'); await t.click('tab.build.infra');
    await t.click('card.build.comms');
    s = await t.state();
    const cells = []; for (let y = 0; y < s.depth; y++) for (let x = 0; x < 9; x++) cells.push('cell.' + x + '.' + y);
    const placed = await clickFirstThatChanges(t, cells, st => st.rooms.length);
    check(t, placed, 'a Communications Centre could be placed');
    await t.clickIf('btn.mode.done');
    await t.skip(1200);
    await quiet(t);
    await t.give('all', 3000);
    await goto(t, 'trade');
    await shot('20-trade');
    let offers = await ids(t, 'btn.trade.do.');
    check(t, offers.length >= 2, 'the factions have offers today (' + offers.length + ')');
    let traded = false;
    for (const id of offers) {
      if (!(await t.enabled(id))) { await t.click(id); check(t, (await t.state()).toasts > 0, 'a blocked trade explains why'); await quiet(t); continue; }
      if (traded) continue;
      const before = JSON.stringify((await t.state()).res) + JSON.stringify((await t.state()).stock);
      await t.click(id);
      const st = await t.state();
      traded = check(t, JSON.stringify(st.res) + JSON.stringify(st.stock) !== before, 'a trade moves goods');
      check(t, !(await t.has(id)), 'a completed offer cannot be taken twice');
      await quiet(t);
    }
    check(t, traded, 'one trade was completed');
    await t.click('btn.trade.info.ai'); await shot('21-trade-faction-info'); await t.click('btn.info.ok');
    await shot('22-trade-after');
    await t.back();

    // ------------------------------------------------------------------ DAVE: talk, module
    log('dave');
    await goto(t, 'dave');
    await shot('30-dave');
    await t.click('btn.dave.talk'); await t.click('btn.dave.talk'); await t.click('btn.dave.talk');
    await shot('31-dave-talking');
    const mods = (await t.tree()).filter(n => n.id && n.id.indexOf('btn.dave.buy.') === 0);
    const locked = mods.find(m => m.disabled), buyable = mods.find(m => !m.disabled);
    if (locked) { await t.click(locked.id); check(t, (await t.state()).toasts > 0, 'a locked module explains why'); await quiet(t); }
    if (check(t, buyable, 'a DAVE module can be installed once the Command Centre is level 2')) {
      await t.click(buyable.id);
      await quiet(t);
      check(t, !(await t.has(buyable.id)), 'an installed module is no longer for sale');
    }
    await shot('32-dave-module-installed');
    await t.click('tab.dave.minutes'); await shot('33-dave-minutes');
    await t.click('tab.dave.modules');
    await t.back();

    // ------------------------------------------------------------------ shop: theme, supporter, restore, advert
    log('shop');
    await goto(t, 'shop');
    await shot('40-shop-supporter');
    await t.click('tab.shop.themes'); await shot('41-shop-themes');
    await t.click('btn.shop.preview.disco'); await shot('42-shop-theme-preview'); await t.click('btn.themeprev.close');
    await t.click('btn.shop.card.gold');
    check(t, (await t.state()).toasts > 0, 'the gold frame explains that it needs the Supporter Edition');
    await quiet(t);
    // cancelled purchase: nothing granted
    await t.click('btn.shop.buy.theme_retro');
    await t.page.locator(t.sel('host.purchase.cancel')).click(); await t.settle(200);
    check(t, await t.has('btn.shop.buy.theme_retro'), 'a cancelled purchase grants nothing');
    await quiet(t);
    // confirmed purchase (sandbox): granted, thanked, equippable
    await t.click('btn.shop.buy.theme_retro');
    await shot('43-shop-host-purchase', 200);
    await t.page.locator(t.sel('host.purchase.ok')).click(); await t.settle(300);
    s = await t.state();
    if (check(t, s.modal === 'thanks', 'a confirmed purchase is thanked by DAVE (modal "' + s.modal + '")')) {
      await shot('44-shop-thanks');
      await t.click('btn.thanks.equip');
    }
    await quiet(t);
    check(t, !(await t.has('btn.shop.buy.theme_retro')), 'an owned theme has no buy button');
    await shot('45-shop-theme-equipped');
    await t.click('btn.shop.equip.default'); await quiet(t);
    await t.click('btn.shop.equip.retro'); await quiet(t);
    await t.click('tab.shop.supporter');
    await t.click('btn.shop.buy.supporter');
    await t.page.locator(t.sel('host.purchase.ok')).click(); await t.settle(300);
    if (check(t, (await t.state()).modal === 'thanks', 'the Supporter Edition is thanked')) { await shot('46-shop-supporter-thanks'); await t.click('btn.thanks.ok'); }
    await quiet(t);
    check(t, !(await t.has('btn.shop.buy.supporter')), 'the Supporter Edition cannot be bought twice');
    await shot('47-shop-supporter-owned');
    await t.click('tab.shop.themes');
    check(t, await t.has('btn.shop.equip.executive'), 'the Executive theme arrived with the Supporter Edition');
    await t.click('btn.shop.card.gold'); await quiet(t);
    await shot('48-shop-themes-owned');
    await t.click('tab.shop.promise'); await shot('49-shop-small-print');
    await t.click('btn.shop.restore'); await t.settle(300); await quiet(t);
    await t.click('btn.shop.privacy'); await quiet(t);
    await t.click('tab.shop.adverts'); await shot('50-shop-adverts');
    if (check(t, await t.enabled('btn.ad.crate'), 'the supply-drop advert is on offer')) {
      const before = JSON.stringify((await t.state()).res);
      await t.click('btn.ad.crate');
      check(t, (await t.state()).modal === 'rewarded', 'an advert asks before it plays');
      await shot('51-shop-advert-confirm');
      await t.click('btn.ad.no');
      check(t, JSON.stringify((await t.state()).res) === before, 'declining an advert gives nothing');
      await t.click('btn.ad.crate'); await t.click('btn.ad.yes'); await t.settle(300);
      check(t, (await t.state()).lastToast.indexOf('Supply drop received') >= 0, 'a watched advert pays the supply drop (toast "' + (await t.state()).lastToast + '")');
      await quiet(t);
      check(t, !(await t.enabled('btn.ad.crate')), 'the supply drop then goes on cooldown');
      await shot('52-shop-advert-cooldown');
    }
    await t.cheat('do=store&on=0'); await t.click('tab.shop.themes'); await shot('53-shop-store-unavailable');
    check(t, (await ids(t, 'btn.shop.buy.')).length === 0, 'with no store there are no buy buttons');
    await t.click('tab.shop.supporter'); await shot('54-shop-store-unavailable-supporter');
    await t.cheat('do=store&on=1');
    await t.back();

    // ------------------------------------------------------------------ records
    log('records');
    await goto(t, 'records');
    for (const tab of ['achievements', 'run', 'hall', 'log']) { await t.click('tab.rec.' + tab); await shot('60-records-' + tab); }
    for (const kind of ['bad', 'good', 'dave', 'story', 'discovery', 'info', 'all']) await t.click('tab.log.' + kind);
    await t.click('tab.log.dave'); await shot('61-records-log-dave');
    await t.click('tab.rec.run');
    check(t, (await t.page.content()).indexOf('marked ASSISTED') >= 0, 'the advert marked this run as assisted, and Records says so');

    // ------------------------------------------------------------------ retire, Hardcore, run over, restart
    log('retire and hardcore');
    await t.click('btn.rec.retire');
    check(t, (await t.state()).screen === 'runover', 'Retire opens the retirement form');
    await shot('70-retire-form');
    await t.click('btn.runover.share'); await quiet(t);
    check(t, (await t.state()).screen === 'sharecard', 'a living facility shares through the share card');
    await shot('70b-retire-sharecard');
    for (let i = 0; i < 4 && (await t.state()).screen !== 'runover'; i++) { await t.back(); await quiet(t); }
    check(t, (await t.state()).screen === 'runover', 'Back from the share card returns to the form');
    await t.click('btn.runover.keep');
    check(t, (await t.state()).screen === 'records', 'Keep Working goes back');
    await t.click('btn.rec.retire');
    await t.click('btn.runover.retire');
    await t.click('tab.newrun.hardcore'); await shot('71-retire-confirm');
    await t.click('btn.newrun.go');
    await quiet(t);
    s = await t.state();
    check(t, s.mode === 'hardcore' && s.day === 1 && !s.runOver && s.screen === 'facility', 'a Hardcore run starts (mode ' + s.mode + ', day ' + s.day + ', screen ' + s.screen + ')');
    check(t, s.facility === 'Paperwork Hollow', 'the facility keeps its name');
    check(t, s.tutorial === 'done', 'orientation was skipped for the new run');
    await goto(t, 'shop');
    check(t, !(await t.has('btn.shop.buy.supporter')), 'purchases carried into the new run');
    await t.click('tab.shop.adverts'); await shot('72-shop-adverts-hardcore');
    check(t, (await ids(t, 'btn.ad.')).length === 0, 'Hardcore offers no adverts');
    await t.back();
    await goto(t, 'records');
    await t.click('tab.rec.hall'); await shot('73-records-hall-with-run');
    await t.cheat('do=home'); await quiet(t);

    await t.cheat('do=runover&reason=' + encodeURIComponent('The Appliance Uprising overran the facility.'));
    await t.settle(300);
    s = await t.state();
    check(t, s.runOver, 'the cheat ends the Hardcore run');
    check(t, s.screen === 'runover' && s.modals === 0, 'a fallen facility shows the full-screen final report (screen ' + s.screen + ', modal "' + s.modal + '")');
    await quiet(t);
    await shot('74-runover');
    await t.back(); await t.back();
    s = await t.state();
    check(t, s.screen === 'runover', 'Back cannot dismiss the final report into a dead game');
    await quiet(t);
    await t.click('btn.runover.share'); await quiet(t);
    check(t, (await t.state()).screen === 'sharecard', 'sharing a fallen run opens its share card (screen ' + (await t.state()).screen + ')');
    await shot('74b-runover-sharecard');
    await t.back(); await quiet(t);
    check(t, (await t.state()).screen === 'runover', 'Back from the share card returns to the final report, not into the fallen facility');
    await t.click('btn.runover.new'); await shot('75-runover-newrun');
    await t.click('btn.newrun.cancel');
    check(t, (await t.state()).screen === 'runover', 'cancelling the new run stays on the report');
    await t.click('btn.runover.new');
    await t.click('tab.newrun.standard');
    await t.click('btn.newrun.go');
    await quiet(t);
    s = await t.state();
    check(t, !s.runOver && s.mode === 'standard' && s.day === 1 && s.screen === 'facility', 'New Run starts a living Standard facility');
    await goto(t, 'records'); await t.click('tab.rec.hall'); await shot('76-records-hall-two-runs');
    await t.back();
    await goto(t, 'shop'); await t.click('tab.shop.themes');
    check(t, !(await t.has('btn.shop.buy.theme_retro')), 'the theme is still owned after two restarts');
    await shot('77-shop-after-restart');
    await t.back();

    // a fallen run reopened from the title goes straight back to its report
    await t.cheat('do=runover'); await t.settle(200);                        // Standard runs cannot fall by themselves; the report must still cope
    s = await t.state();
    check(t, s.screen === 'runover', 'any ended run lands on the report');
    await t.click('btn.runover.title');
    check(t, (await t.state()).screen === 'title', 'Back To Title leaves the dead run');
    await t.click('btn.continue');
    s = await t.state();
    check(t, s.screen === 'runover' && s.runOver, 'continuing a fallen file reopens the final report, not a dead bunker');
    await shot('78-runover-reopened');

    s = await t.state();
    check(t, s.errors === 0, 'the server reported no exceptions (' + s.errors + ')');
  } catch (e) {
    t.problems.push('playtest aborted: ' + e.message);
    try { await shot('zz-failure'); } catch (x) { /* nothing more to do */ }
  }
  return await t.finish();
}

(async () => {
  const args = process.argv.slice(2).map(a => parseInt(a, 10)).filter(n => !isNaN(n));
  const widths = args.filter(n => n < 3000);
  const port = args.find(n => n >= 3000) || 5074;
  const url = process.env.A69_URL || ('http://127.0.0.1:' + port);
  fs.mkdirSync(path.join(SHOTS, 'g4'), { recursive: true });
  let bad = 0;
  for (const width of (widths.length ? widths : [1280, 1560])) {
    console.log('== bureau playtest at ' + width + ' wide (' + url + ')');
    const problems = await play(width, url, m => console.log('  ' + m));
    if (problems.length) { bad += problems.length; for (const p of problems) console.log('  PROBLEM: ' + p); }
    else console.log('  no problems');
  }
  console.log(bad ? 'FAILED with ' + bad + ' problem(s)' : 'OK');
  process.exit(bad ? 1 : 0);
})();
