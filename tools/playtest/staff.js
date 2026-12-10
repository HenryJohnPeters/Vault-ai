// AREA 69 playtest: the staff departments (Staff, Robots, Workshop, Research), played end to end by clicking
// what is on screen.
//
//   1. start the preview:  cd dotnet && dotnet run --project Area69.Preview -- --port 5073 --fresh
//   2. run this:           node tools/playtest/staff.js                    (1280 and 1560 wide, port 5073)
//                          node tools/playtest/staff.js 1280               (one width)
//                          node tools/playtest/staff.js --port 5069        (another port; or set A69_URL)
//
// The tutorial is skipped and the rooms these screens need are conjured by preview cheats (kit=rooms); everything
// after that is done with real pointer clicks: accept a recruit, choose a class, learn a skill, issue kit, train,
// craft, make supplies, upgrade and salvage, build a robot and upgrade a part, research a project and watch what
// it unlocks appear in the Workshop. A late-game save (kit=late: 45 staff, 72 items, most of the tree) is then
// toured for layout. Screenshots go to dotnet/out/shots/g3/<name>-<width>.png. Exit code 1 if the server threw,
// the page logged an error, or an expectation failed.
'use strict';
const fs = require('fs');
const path = require('path');
const { open, SHOTS } = require('./lib');

const args = process.argv.slice(2);
let port = 5073;
const widths = [];
for (let i = 0; i < args.length; i++) {
  if (args[i] === '--port') port = parseInt(args[++i], 10);
  else if (/^\d+$/.test(args[i])) widths.push(parseInt(args[i], 10));
}
if (widths.length === 0) widths.push(1280, 1560);
const URL = process.env.A69_URL || ('http://127.0.0.1:' + port);

function check(t, ok, what) { if (!ok) t.problems.push('expectation failed: ' + what); return !!ok; }

async function fresh(t) {
  await t.api('/api/reset?wipe=1');
  await t.page.reload();
  await t.page.waitForFunction(() => window.__a69 && window.__a69.version() >= 0);
  await t.page.evaluate(() => document.fonts.ready);
  await t.settle(200);
}

async function play(width, log) {
  const t = await open({ url: URL, width });
  fs.mkdirSync(path.join(SHOTS, 'g3'), { recursive: true });
  // Toasts never take a tap (host rule), so nothing needs flicking away before a click.
  const rawClick = t.click;
  t.click = async (id, o) => {
    // DAVE's remarks are put away first too: while he is talking, Back answers him instead of leaving the page.
    // (One tap finishes the sentence he is typing, the next puts it away, and he may have more than one remark.)
    if (id === 'btn.back') for (let i = 0; i < 8 && (await t.state()).dave; i++) { try { await rawClick('dave.bubble', { timeout: 2500 }); } catch (e) { /* he had finished */ } }
    return rawClick(id, o);
  };
  const shot = (name, ms) => t.shot('g3/' + name, ms);
  const staff = () => t.api('/api/staffstate', 'GET');
  const ids = async prefix => (await t.tree()).filter(n => n.id.indexOf(prefix) === 0);
  const firstEnabled = async prefix => (await ids(prefix)).find(n => !n.disabled && n.clickable);
  // Let the clock run; anything the facility throws up meanwhile (incidents, DAVE) is put away afterwards.
  const pass = async (seconds, keep) => {
    await t.skip(seconds);
    for (let i = 0; i < 8; i++) {
      const s = await t.state();
      if (s.dave && await t.clickIf('dave.bubble')) continue;
      if (s.modals > 0 && s.modal !== keep) { await t.back(); continue; }
      break;
    }
  };
  const jobLeft = async kind => { const j = (await staff()).jobs.filter(x => x.kind === kind); return j.length ? Math.max.apply(null, j.map(x => x.left)) : 0; };
  // A disabled button must say why when tapped, and must not do the thing.
  const refuses = async (id, what) => {
    const before = (await t.state()).toasts;
    check(t, await t.has(id) && !(await t.enabled(id)), what + ': ' + id + ' is shown but switched off');
    await t.click(id);
    const s = await t.state();
    check(t, s.lastToast && s.lastToast.length > 3, what + ': tapping the disabled ' + id + ' explains why (toast: "' + s.lastToast + '")');
    return s.lastToast;
  };

  try {
    await fresh(t);
    await t.click('btn.newgame'); await t.click('btn.newgame.start');
    await t.cheat('do=skiptutorial'); await t.calm();

    // ------------------------------------------------------------------ locked departments say why
    log('locked departments');
    for (const dep of ['research', 'workshop']) {
      if (!(await t.enabled('nav.' + dep))) {
        await t.click('nav.' + dep);
        const s = await t.state();
        check(t, s.screen === 'facility' && s.lastToast.length > 3, 'locked ' + dep + ' stays shut and says why ("' + s.lastToast + '")');
      }
    }
    await t.cheat('do=staffkit&kit=rooms'); await t.give('all', 2500); await t.calm();
    let ss = await staff();
    check(t, ss.craftSlots > 0 && ss.researchSlots > 0 && ss.trainSlots > 0, 'the kit built a workshop, a laboratory and a training centre');

    // ------------------------------------------------------------------ STAFF: the blast door
    log('staff: roster and recruits');
    await t.click('nav.people');
    check(t, (await t.state()).screen === 'people', 'the rail opens Staff');
    await t.cheat('do=staffkit&kit=knock'); await t.cheat('do=staffkit&kit=knock');
    ss = await staff();
    check(t, ss.applicants.length >= 2, 'two applicants at the blast door');
    await shot('01-people-roster');
    const before = ss.humans.length;
    await t.click('applicant.' + ss.applicants[0].id); await shot('02-applicant-sheet');
    check(t, (await t.state()).modal === 'applicant', 'tapping an applicant opens the application form');
    await t.click('btn.applicant.accept');
    ss = await staff();
    check(t, ss.humans.length === before + 1 && ss.humans.some(h => h.name === ss.humans[ss.humans.length - 1].name), 'Let Them In adds the applicant to the payroll');
    const turnedAway = ss.applicants[0];
    await t.click('applicant.' + turnedAway.id); await t.click('btn.applicant.decline');
    ss = await staff();
    check(t, !ss.applicants.some(a => a.id === turnedAway.id) && ss.humans.length === before + 1, 'Turn Away removes the applicant and hires nobody');
    for (const f of ['todo', 'idle', 'away', 'hurt', 'all']) await t.click('tab.people.' + f);
    await t.click('tab.people.hurt'); await shot('03-people-empty-filter'); await t.click('tab.people.all');
    for (let i = 0; i < 4; i++) await t.click('btn.people.sort');

    // ------------------------------------------------------------------ STAFF: class, skill
    log('staff: class and skill');
    await t.cheat('do=staffkit&kit=xp'); await t.calm();
    ss = await staff();
    const recruit = ss.humans.find(h => h.canClass && !h.keith);
    if (check(t, recruit, 'somebody is eligible for a class')) {
      await t.click('tab.people.todo');
      await t.click('person.' + recruit.id);
      let s = await t.state();
      check(t, s.screen === 'people' && s.arg === 'h' + recruit.id && s.stack >= 3, 'tapping a tile opens the personnel file as its own page');
      await shot('04-file-profile');
      await t.click('tab.person.career'); await shot('05-file-career-choose');
      const cls = await firstEnabled('btn.class.');
      await t.click(cls.id); await shot('06-class-confirm');
      await t.click('btn.confirm.yes');
      ss = await staff();
      const me = ss.humans.find(h => h.id === recruit.id);
      check(t, me.cls === cls.id.substring('btn.class.'.length), 'Appoint sets the class the Game was asked for (' + me.cls + ')');
      // one point to spend straight away
      if (check(t, me.skillPts > 0, 'a newly classed member of staff has a skill point')) {
        const sk = await firstEnabled('btn.skill.');
        await t.click(sk.id);
        const after = (await staff()).humans.find(h => h.id === recruit.id);
        check(t, after.skills === me.skills + 1 && after.skillPts === me.skillPts - 1, 'Learn spends one skill point and adds one skill');
        const locked = (await ids('btn.skill.')).find(n => n.disabled);
        if (locked) await refuses(locked.id, 'skill tree');
      }
      await shot('07-file-career-skills');

      // rename and favourite
      await t.click('btn.person.rename');
      await t.type('input.person.name', 'Maximilian Throckmorton');
      await shot('08-rename'); await t.click('btn.rename.ok');
      await t.click('btn.person.fav');
      const renamed = (await staff()).humans.find(h => h.id === recruit.id);
      check(t, renamed.name === 'Maximilian Throckmorton' && renamed.fav, 'rename and favourite reach the save');

      // training
      log('staff: training');
      await t.click('tab.person.training'); await shot('09-file-training');
      const xp0 = renamed.xp, lv0 = renamed.level;
      await t.click('btn.train.xp');
      ss = await staff();
      check(t, ss.jobs.some(j => j.kind === 'train' && j.unit === 'h' + recruit.id), 'Enrol starts a training job for this person');
      await shot('10-file-training-running');
      await refuses('btn.train.xp2', 'second course while already on one');
      await pass((await jobLeft('train')) + 5);
      const trained = (await staff()).humans.find(h => h.id === recruit.id);
      check(t, trained.busy === '' && (trained.level > lv0 || trained.xp > xp0), 'after the course the person is back with more experience');
      await t.click('tab.person.history'); await shot('11-file-history');
      // Dismissal is allowed for an idle recruit: it asks first, and "Keep" changes nothing.
      check(t, await t.enabled('btn.person.dismiss'), 'dismissal: an idle recruit can be let go');
      await t.click('btn.person.dismiss');
      s = await t.state();
      check(t, s.modal === 'confirm', 'dismissal asks for confirmation (modal "' + s.modal + '")');
      await shot('11b-dismiss-confirm');
      await t.click('btn.confirm.no');
      check(t, (await staff()).humans.some(h => h.id === recruit.id), 'Keep leaves the recruit on the payroll');
      await t.click('tab.person.profile');
      if (await t.enabled('btn.person.unpost')) {
        await t.click('btn.person.unpost');
        check(t, (await staff()).humans.find(h => h.id === recruit.id).room === -1, 'Stand Down clears the post');
      }
      await t.click('btn.person.post'); await shot('12-pick-post');
      const post = await firstEnabled('pick.');
      if (check(t, post, 'the post picker offers a room')) {
        await t.click(post.id);
        check(t, String((await staff()).humans.find(h => h.id === recruit.id).room) === post.id.substring(5), 'Reassign posts the person to the picked room');
      } else await t.back();
      await t.click('btn.person.next'); await t.click('btn.person.prev');
      check(t, (await t.state()).arg === 'h' + recruit.id, 'next then previous comes back to the same file');
      await t.click('btn.back');
      s = await t.state();
      check(t, s.screen === 'people' && s.arg === '' && (await t.has('btn.people.sort')), 'Back from a file returns to the roster (screen ' + s.screen + ', arg "' + s.arg + '", stack ' + s.stack + ')');
      await t.click('tab.people.all');
    }

    // ------------------------------------------------------------------ STAFF: Keith
    ss = await staff();
    const keith = ss.humans.find(h => h.keith);
    if (check(t, keith, 'Keith is on the payroll')) {
      await t.click('person.' + keith.id); await shot('15-file-keith');
      await t.click('btn.person.rename'); await t.type('input.person.name', 'Sir Keith');
      await refuses('btn.rename.ok', 'renaming Keith');
      await t.click('btn.rename.cancel');
      check(t, (await staff()).humans.find(h => h.id === keith.id).name === keith.name, 'Keith is still Keith');
      await t.click('btn.back');
    }

    // ------------------------------------------------------------------ STAFF: sick bay
    await t.cheat('do=staffkit&kit=hurt');
    ss = await staff();
    const hurt = ss.humans.find(h => h.hurt);
    if (check(t, hurt, 'the kit injured somebody')) {
      await t.click('tab.people.hurt'); await shot('13-people-hurt');
      await t.click('person.' + hurt.id); await t.click('tab.person.profile'); await shot('14-file-injured');
      if (await t.enabled('btn.person.treat')) {
        await t.click('btn.person.treat');
        const left = (await staff()).humans.find(h => h.id === hurt.id).hurtFor;
        check(t, left < hurt.hurtFor * 0.55 && left > 0, 'Treat halves what is left of the injury, as the Game says (' + Math.round(hurt.hurtFor) + 's -> ' + Math.round(left) + 's)');
      } else await refuses('btn.person.treat', 'treatment');
      await t.click('btn.back'); await t.click('tab.people.all');
    }

    // ------------------------------------------------------------------ WORKSHOP: craft
    log('workshop: craft');
    await t.cheat('do=home'); await t.calm();
    await t.click('nav.workshop');
    check(t, (await t.state()).screen === 'workshop', 'the rail opens the Workshop');
    await shot('20-workshop-craft');
    for (const c of ['armour', 'gadget', 'cyber', 'gear', 'weapon']) await t.click('tab.craft.' + c);
    const recipes = await ids('recipe.');
    await t.click(recipes[recipes.length - 1].id); await shot('21-recipe-locked');
    await refuses('btn.craft', 'locked recipe');
    await t.click(recipes[0].id);
    ss = await staff();
    const items0 = ss.items.length;
    await t.click('btn.craft');
    ss = await staff();
    check(t, ss.jobs.filter(j => j.kind === 'craft').length === 1, 'Make It puts one job on the bench');
    await shot('22-workshop-bench-busy');
    if (ss.craftSlots === 1) await refuses('btn.craft', 'bench already busy');
    await pass((await jobLeft('craft')) + 3);
    ss = await staff();
    check(t, ss.items.length === items0 + 1, 'the crafted item arrives in the inventory');
    const crafted = ss.items[ss.items.length - 1];

    // ------------------------------------------------------------------ WORKSHOP: supplies
    log('workshop: supplies');
    await t.click('tab.work.supplies'); await shot('23-workshop-supplies');
    const lockedSupplies = (await ids('btn.supply.')).filter(n => n.disabled).map(n => n.id);
    const sup = await firstEnabled('btn.supply.');
    if (check(t, sup, 'at least one supply can be made')) {
      const sid = sup.id.substring('btn.supply.'.length);
      const had = (ss.stock[sid] || 0);
      await t.click(sup.id);
      await pass((await jobLeft('craft')) + 3);
      check(t, ((await staff()).stock[sid] || 0) === had + 1, 'a batch of ' + sid + ' adds one to stock');
    }
    if (lockedSupplies.length) await refuses(lockedSupplies[0], 'unresearched supply');

    // ------------------------------------------------------------------ WORKSHOP: inventory, issue, upgrade, salvage
    log('workshop: inventory');
    await t.click('tab.work.inventory');
    await t.click('item.' + crafted.id); await shot('24-inventory-item');
    await t.click('btn.item.equip'); await shot('25-pick-wearer');
    const wearer = await firstEnabled('pick.h');
    if (check(t, wearer, 'somebody can carry the crafted item')) {
      await t.click(wearer.id);
      check(t, (await staff()).items.find(i => i.id === crafted.id).owner === wearer.id.substring(5), 'Issue To gives the item to the picked person');
      await shot('26-inventory-issued');
      await t.click('btn.item.unequip');
      check(t, (await staff()).items.find(i => i.id === crafted.id).owner === '', 'Take Back returns it to the shelf');
    } else await t.back();
    for (const f of ['weapon', 'armour', 'gadget', 'cyber', 'gear', 'spare', 'all']) await t.click('tab.inv.' + f);
    await t.click('tab.inv.cyber'); await shot('27-inventory-empty-filter'); await t.click('tab.inv.all');
    await t.click('item.' + crafted.id);
    await t.give('all', 4000);
    let level = 0;
    for (let i = 0; i < 6 && await t.enabled('btn.item.upgrade'); i++) {
      await t.click('btn.item.upgrade');
      const now = (await staff()).items.find(x => x.id === crafted.id).level;
      check(t, now === level + 1, 'each upgrade adds exactly one level (' + level + ' -> ' + now + ')');
      level = now;
      await t.give('all', 4000);
    }
    check(t, level >= 1, 'the item could be upgraded at least once (reached +' + level + ')');
    await shot('28-inventory-upgraded');
    if (await t.has('btn.item.upgrade')) await refuses('btn.item.upgrade', 'upgrade blocker');
    else check(t, level === 5, 'the upgrade button only disappears at the maximum level');
    const resBefore = (await t.state()).res;
    await t.click('btn.item.salvage'); await shot('29-salvage-confirm');
    await t.click('btn.confirm.no');
    check(t, (await staff()).items.some(i => i.id === crafted.id), 'Keep It keeps it');
    await t.click('btn.item.salvage'); await t.click('btn.confirm.yes');
    ss = await staff();
    const resAfter = (await t.state()).res;
    check(t, !ss.items.some(i => i.id === crafted.id), 'Salvage removes the item');
    check(t, Object.keys(resAfter).some(k => resAfter[k] > resBefore[k]) || Object.keys(resAfter).every(k => resAfter[k] >= resBefore[k]), 'Salvage pays out, never charges');
    await shot('30-inventory-after-salvage');

    // ------------------------------------------------------------------ STAFF: issue kit from the file
    log('staff: equipment');
    await t.click('tab.work.craft'); await t.click('tab.craft.weapon');
    await t.click((await ids('recipe.'))[0].id); await t.click('btn.craft');
    await pass((await jobLeft('craft')) + 3);
    ss = await staff();
    const spare = ss.items.find(i => i.owner === '');
    const soldier = ss.humans.find(h => !h.hurt && h.busy === '' && h.weapon < 0);
    if (check(t, spare && soldier, 'a spare weapon and somebody to hold it')) {
      await t.cheat('do=go&screen=people'); await t.calm();
      await t.click('person.' + soldier.id);
      await t.click('tab.person.kit'); await shot('31-file-kit');
      await t.click('btn.kit.weapon'); await shot('32-pick-item');
      await t.click('pick.i' + spare.id);
      ss = await staff();
      check(t, ss.humans.find(h => h.id === soldier.id).weapon === spare.id && ss.items.find(i => i.id === spare.id).owner === 'h' + soldier.id, 'the picked weapon is in the weapon slot, and the item knows who has it');
      await shot('33-file-kit-issued');
      await t.click('btn.kit.weapon.off');
      ss = await staff();
      check(t, ss.humans.find(h => h.id === soldier.id).weapon === -1 && ss.items.find(i => i.id === spare.id).owner === '', 'the cross hands it back');
      await t.click('btn.kit.weapon'); await t.click('pick.i' + spare.id);
      await t.click('btn.back');
    }

    // ------------------------------------------------------------------ ROBOTS
    log('robots');
    await t.cheat('do=home'); await t.calm();
    await t.click('nav.more'); await t.click('more.robots');
    check(t, (await t.state()).screen === 'robots', 'the Departments menu opens Robots');
    await shot('40-robots-empty');
    await t.give('all', 4000);
    const lockedModel = (await ids('btn.robot.build.')).find(n => n.disabled);
    if (lockedModel) await refuses(lockedModel.id, 'locked robot model');
    const model = await firstEnabled('btn.robot.build.');
    if (check(t, model, 'a robot model can be built')) {
      await t.click(model.id);
      ss = await staff();
      check(t, ss.jobs.some(j => j.kind === 'robot'), 'Build starts an assembly job');
      await shot('41-robots-building');
      await pass((await jobLeft('robot')) + 3);
      ss = await staff();
      if (check(t, ss.robots.length === 1, 'the robot rolls off the line')) {
        const bot = ss.robots[0];
        await shot('42-robots-bay');
        await t.click('robot.' + bot.id); await shot('43-robot-parts');
        await t.give('all', 4000);
        const part = await firstEnabled('btn.part.');
        if (check(t, part, 'a part can be upgraded')) {
          await t.click(part.id);
          check(t, (await staff()).robots[0].tiers === bot.tiers + 1, 'Upgrade raises one part by one tier');
        }
        await t.click('tab.robot.chip'); await shot('44-robot-chips');
        await t.give('all', 4000);
        const chip = (await ids('btn.chip.')).find(n => !n.disabled && n.id !== 'btn.chip.default');
        if (chip) {
          await t.click(chip.id); await t.clickIf('btn.confirm.yes');
          check(t, (await staff()).robots[0].chip === chip.id.substring('btn.chip.'.length), 'the picked personality chip is installed');
        }
        await t.click('tab.robot.service'); await shot('45-robot-service');
        if (await t.enabled('btn.robot.post')) {
          await t.click('btn.robot.post'); await shot('46-robot-pick-post');
          const room = await firstEnabled('pick.');
          if (room) { await t.click(room.id); check(t, String((await staff()).robots[0].room) === room.id.substring(5), 'the robot is posted to the picked room'); }
          else await t.back();
        }
        if (await t.has('btn.robot.service') && !(await t.enabled('btn.robot.service'))) await refuses('btn.robot.service', 'service with nothing to fix');
        await t.click('tab.robot.history'); await shot('47-robot-history');
        await t.click('btn.robot.rename'); await t.type('input.robot.name', 'Unit 7 (Ex-Lift)'); await t.click('btn.rename.ok');
        check(t, (await staff()).robots[0].name === 'Unit 7 (Ex-Lift)', 'the robot takes its new name');
        await t.click('btn.back');
        check(t, (await t.has('robot.' + bot.id)), 'Back from the unit record returns to the bay');
      }
    }

    // ------------------------------------------------------------------ RESEARCH
    log('research');
    await t.cheat('do=home'); await t.calm();
    await t.click('nav.research');
    check(t, (await t.state()).screen === 'research', 'the rail opens Research');
    await shot('50-research-tree');
    await t.give('data', 3000);
    await t.click('research.inf_3'); await shot('51-research-locked-sheet');
    await refuses('btn.research.start', 'locked project');
    await t.click('btn.close');
    for (const id of ['inf_1', 'inf_2']) {
      ss = await staff();
      if (ss.research.indexOf(id) >= 0) continue;
      await t.click('research.' + id); await shot('52-research-sheet-' + id);
      check(t, await t.enabled('btn.research.start'), id + ' can be started');
      await t.click('btn.research.start');
      ss = await staff();
      check(t, ss.jobs.some(j => j.kind === 'research' && j.def === id), 'Begin Research starts the ' + id + ' job');
      await shot('53-research-running-' + id);
      if (ss.researchSlots === 1) {
        await t.click('btn.close');
        await t.click('research.res_1'); await refuses('btn.research.start', 'laboratory busy'); await t.click('btn.close');
      } else await t.clickIf('btn.close');
      await pass((await jobLeft('research')) + 3, 'research.done');
      ss = await staff();
      check(t, ss.research.indexOf(id) >= 0, id + ' is filed when its timer runs out');
      check(t, (await t.state()).modal === 'research.done', 'finishing ' + id + ' is announced on the Research screen');
      await shot('54-research-done-' + id);
      await t.clickIf('btn.research.ok');
    }
    await shot('55-research-tree-after');
    // what the project unlocked is now on offer in the Workshop
    if (lockedSupplies.length) {
      await t.cheat('do=home'); await t.calm();
      await t.click('nav.workshop'); await t.click('tab.work.supplies');
      await t.give('all', 2000);
      const still = (await ids('btn.supply.')).filter(n => n.disabled).map(n => n.id);
      check(t, lockedSupplies.some(id => still.indexOf(id) < 0), 'a supply that needed Proper Tools can now be made (' + lockedSupplies.join(', ') + ' -> still locked: ' + (still.join(', ') || 'none') + ')');
      await shot('56-workshop-supplies-unlocked');
    }

    // ------------------------------------------------------------------ late game: layout under load
    log('late game');
    await t.cheat('do=staffkit&kit=late'); await t.calm();
    ss = await staff();
    check(t, ss.humans.length >= 40 && ss.items.length >= 60 && ss.research.length >= 45, 'the late kit is late (' + ss.humans.length + ' staff, ' + ss.items.length + ' items, ' + ss.research.length + ' projects)');
    const go = async (screen, arg) => { await t.cheat('do=go&screen=' + screen + (arg ? '&arg=' + arg : '')); await t.calm(); };
    await go('people'); await shot('60-late-people');
    await t.click('btn.people.sort'); await t.click('tab.people.todo'); await shot('61-late-people-todo'); await t.click('tab.people.all');
    const longName = ss.humans.find(h => h.name.length > 30);
    if (check(t, longName, 'somebody has a very long name')) {
      await t.click('tab.people.all');
      await go('people', 'h' + longName.id); await shot('62-late-file-longname');
      for (const tab of ['career', 'kit', 'training', 'history', 'profile']) { await t.click('tab.person.' + tab); if (tab !== 'profile') await shot('63-late-file-' + tab); }
    }
    await go('robots'); await shot('64-late-robots');
    const glitchy = ss.robots.slice().sort((a, b) => b.glitch - a.glitch)[0];
    if (glitchy) { await t.click('robot.' + glitchy.id); await t.click('tab.robot.service'); await shot('65-late-robot-service'); await t.click('tab.robot.parts'); await shot('66-late-robot-parts'); }
    await go('workshop'); await t.click('tab.work.craft'); await t.click('tab.craft.armour'); await shot('67-late-workshop-craft');
    await t.click('tab.work.supplies'); await shot('68-late-workshop-supplies');
    await t.click('tab.work.inventory'); await shot('69-late-inventory');
    const owned = ss.items.find(i => i.owner !== '' && i.level > 0);
    if (owned) { await t.click('item.' + owned.id); await shot('70-late-inventory-owned'); }
    await go('research'); await shot('71-late-research');
    await t.click('research.gen_6'); await shot('72-late-research-gen6-routes');
    await t.click('btn.close');
    await t.click('research.inf_5'); await shot('73-late-research-inf5'); await t.click('btn.close');

    // large text and reduced motion
    await t.cheat('do=pref&k=large&v=1'); await t.cheat('do=pref&k=reduced&v=1');
    await go('people'); await shot('80-large-people');
    if (longName) { await go('people', 'h' + longName.id); await shot('81-large-file'); await t.click('tab.person.career'); await shot('82-large-file-career'); }
    await go('workshop'); await t.click('tab.work.inventory'); await shot('83-large-inventory'); await t.click('tab.work.craft'); await shot('84-large-craft');
    await go('robots'); await shot('85-large-robots');
    await go('research'); await shot('86-large-research'); await t.click('research.mil_4'); await shot('87-large-research-sheet'); await t.click('btn.close');
    await t.cheat('do=pref&k=large&v=0'); await t.cheat('do=pref&k=reduced&v=0');

    // ------------------------------------------------------------------ the orientation coach must not sit on the controls
    log('with the tutorial coach on screen');
    await fresh(t);
    await t.click('btn.newgame'); await t.click('btn.newgame.start');
    await t.cheat('do=staffkit&kit=rooms'); await t.cheat('do=staffkit&kit=knock');
    for (const [screen, name] of [['people', '90-coach-people'], ['workshop', '91-coach-workshop'], ['research', '92-coach-research']]) {
      await t.cheat('do=go&screen=' + screen);
      for (let i = 0; i < 6; i++) { const s = await t.state(); if (s.dave && await t.clickIf('dave.bubble')) continue; break; }
      if ((await t.state()).screen === screen) await shot(name);
    }
    const s = await t.state();
    if (s.screen === 'research') {
      await t.click('research.inf_1');
      check(t, await t.has('btn.research.start'), 'with the coach docked, the project sheet and its Begin button are reachable');
      await shot('93-coach-research-sheet');
    }
  } catch (e) {
    t.problems.push('playtest aborted: ' + e.message);
    try { await shot('99-aborted'); } catch (e2) { /* ignore */ }
  }
  const st = await t.state();
  if (st.errors > 0) t.problems.push('/api/state reports ' + st.errors + ' server exception(s)');
  if (st.artErrors > 0) t.problems.push('/api/state reports ' + st.artErrors + ' art exception(s)');
  const shots = t.shots.length;
  const problems = await t.finish();
  return { problems, shots };
}

(async () => {
  let failed = false;
  for (const w of widths) {
    console.log('=== staff playtest at ' + w + ' wide (' + URL + ') ===');
    const r = await play(w, m => console.log(m));
    const unique = Array.from(new Set(r.problems));
    console.log(unique.length ? 'PROBLEMS (' + unique.length + '):\n  ' + unique.join('\n  ') : 'no problems');
    console.log(r.shots + ' screenshots in dotnet/out/shots/g3/');
    if (unique.length) failed = true;
  }
  process.exit(failed ? 1 : 0);
})();
