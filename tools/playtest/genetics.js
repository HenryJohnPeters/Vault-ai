// AREA 69 playtest: specimens, genetics (mutation, stabiliser, reveal), breeding, codex and the share card,
// played by clicking what is on screen.
//
//   1. start a preview:  cd dotnet && dotnet run --project Area69.Preview -- --port 5071 --fresh
//   2. run this:         node tools/playtest/genetics.js --port 5071             (both widths)
//                        node tools/playtest/genetics.js --port 5071 --width 1280 (one width)
//
// Screenshots go to dotnet/out/shots/g1/<name>-<width>.png. Exit code 1 if the server threw, the page logged an
// error, or an expectation failed.
'use strict';
const fs = require('fs');
const path = require('path');
const { open, SHOTS } = require('./lib');

function arg(name, def) { const i = process.argv.indexOf('--' + name); return i >= 0 && i + 1 < process.argv.length ? process.argv[i + 1] : def; }
const PORT = arg('port', process.env.A69_PORT || '5071');
const URL = 'http://127.0.0.1:' + PORT;
const DIR = 'g1';

function check(t, ok, what) { if (!ok) t.problems.push('expectation failed: ' + what); return ok; }
// Toasts sit over the top of the screen and take taps (a tap dismisses them): clear them like a player would.
async function clearToasts(t) {
  for (let i = 0; i < 4; i++) {
    const s = await t.state();
    if (!s.toasts) return;
    try { await t.rawClick('toast.0', { timeout: 800 }); } catch (e) { return; }
  }
}
async function shot(t, name, ms, keepToasts) { if (!keepToasts) await clearToasts(t); return t.shot(DIR + '/' + name, ms); }

async function fresh(t) {
  await t.api('/api/reset?wipe=1');
  await t.page.reload();
  await t.page.waitForFunction(() => window.__a69 && window.__a69.version() >= 0);
  await t.page.evaluate(() => document.fonts.ready);
  await t.settle(200);
}

async function ids(t, prefix) { return (await t.tree()).filter(n => n.id.indexOf(prefix) === 0); }
async function firstId(t, prefix, enabledOnly) {
  const l = (await ids(t, prefix)).filter(n => !enabledOnly || !n.disabled);
  return l.length ? l[0].id : null;
}
async function go(t, screen, a) { await t.cheat('do=go&screen=' + screen + (a ? '&arg=' + encodeURIComponent(a) : '')); }
async function mutateJobs(t) { return (await t.state()).jobs.filter(j => j.kind === 'mutate'); }
async function breedJobs(t) { return (await t.state()).jobs.filter(j => j.kind === 'breed'); }

// Nothing on any screen may poke out of the 720-high canvas or off either side.
async function checkBounds(t, where) {
  const bad = await t.page.evaluate(() => {
    const out = [];
    const W = window.innerWidth, H = window.innerHeight;
    document.querySelectorAll('[data-id]').forEach(e => {
      const r = e.getBoundingClientRect();
      if (r.width === 0 || r.height === 0) return;
      // things inside a scroller may legitimately be below the fold
      let p = e.parentElement, scrolled = false;
      while (p) { const o = getComputedStyle(p).overflowY; if (o === 'auto' || o === 'scroll' || o === 'hidden') { scrolled = true; break; } p = p.parentElement; }
      if (scrolled) return;
      if (r.left < -1 || r.top < -1 || r.right > W + 1 || r.bottom > H + 1) out.push(e.getAttribute('data-id'));
    });
    return out;
  });
  check(t, bad.length === 0, where + ': nodes outside the canvas: ' + bad.join(', '));
}

// Find a subject and a catalyst the Game will accept (somebody at home and stable enough, a dose in stock).
async function findStartable(t) {
  if (await t.enabled('btn.mutate.start')) return true;
  const cats = (await ids(t, 'cat.')).filter(c => !c.disabled);
  await t.click('btn.mutate.subject');
  const picks = (await ids(t, 'pick.a')).filter(n => !n.disabled);
  await t.back();
  for (const p of picks.slice(0, 8)) {
    await t.click('btn.mutate.subject'); await t.click(p.id);
    for (const c of cats.slice(0, 4)) {
      await t.click(c.id);
      if (await t.enabled('btn.mutate.start')) return true;
    }
  }
  await t.click('btn.mutate.start');
  t.problems.push('expectation failed: nothing could be mutated; the laboratory says: ' + (await t.state()).lastToast);
  return false;
}

// Play the calm (checklist) stabiliser perfectly by reading the order DAVE shows.
async function playChecklist(t, shotName) {
  const valve = { Coolant: 0, Enzyme: 1, Buffer: 2, Vent: 3 };
  for (let round = 0; round < 3; round++) {
    const seq = [];
    for (let i = 0; i < 8; i++) { const s = await t.text('stab.seq.' + i); if (s === null) break; seq.push(s.trim()); }
    check(t, seq.length === 3 + round, 'checklist ' + (round + 1) + ' shows ' + (3 + round) + ' steps (got ' + seq.length + ')');
    if (round === 0 && shotName) await shot(t, shotName + '-read');
    await t.click('btn.stab.tap');
    if (round === 0 && shotName) await shot(t, shotName + '-valves');
    for (const name of seq) await t.click('btn.stab.v' + valve[name]);
    if (round < 2) await t.click('btn.stab.tap');
  }
}

// ---------------------------------------------------------------------------------------------------------------

async function tutorialPath(t, log) {
  log('tutorial: follow the coach to the first mutation');
  await t.click('btn.newgame');
  await t.type('input.name', 'Genetics Hollow');
  await t.click('btn.newgame.start');
  let lastSig = '', stuck = 0, sawStab = false, sawReveal = false, gaveGoblin = false, sawMutate = false;
  for (let i = 0; i < 220; i++) {
    const s = await t.state();
    if (s.tutorial === 'exphq' || s.tutorial === 'done') break;
    if (s.dave) { await t.clickIf('dave.bubble'); continue; }
    if (s.tutorial === 'capture') {
      // the vents fight belongs to the battle screen: hand over the goblin it would have produced
      if (!gaveGoblin) { if (s.screen !== 'facility') await t.cheat('do=home'); await t.cheat('do=alien&species=goblin'); gaveGoblin = true; await t.calm(); }
      else { await t.skip(1); if (++stuck > 40) { t.problems.push('the goblin did not complete the capture step'); break; } }
      continue;
    }
    const hl = s.tutorialHighlight;
    if (s.tutorial === 'mutate' && s.screen === 'genetics' && !sawMutate && s.jobs.filter(j => j.kind === 'mutate').length === 0) {
      sawMutate = true;
      check(t, hl === 'btn.mutate.start' || hl === 'btn.mutate.synth', 'coach points at the mutation button on the genetics screen (got ' + hl + ')');
      await shot(t, 'tut-mutate'); await checkBounds(t, 'genetics (tutorial)');
    }
    if (s.tutorial === 'reveal' && s.modal === 'stabilise' && !sawStab) { sawStab = true; await shot(t, 'tut-stabilise-intro'); }
    if (s.tutorial === 'reveal' && hl && hl.indexOf('btn.reveal.') === 0 && !sawReveal) { sawReveal = true; await shot(t, 'tut-reveal-ready'); }
    const sig = [s.tutorial, s.screen, s.modal, hl, s.jobs.length, s.rooms.length, s.dug.join('.'), s.aliens].join('|');
    if (hl && sig !== lastSig && await t.enabled(hl)) { lastSig = sig; await t.click(hl); stuck = 0; continue; }
    lastSig = '';
    await t.skip(10);
    if (++stuck > 40) { t.problems.push('tutorial stuck at ' + s.tutorial + ' (highlight ' + hl + ', screen ' + s.screen + ')'); break; }
  }
  const s = await t.state();
  check(t, sawStab, 'the coach led into the stabiliser while the mutation cooked');
  check(t, s.tutorial === 'exphq' || s.tutorial === 'done', 'coach completed the mutate and reveal steps (now at ' + s.tutorial + ')');
  check(t, s.screen === 'genetics', 'still in the laboratory after the reveal step (on ' + s.screen + ')');
  await shot(t, 'tut-reveal-result', 2600);
  await t.clickIf('btn.reveal.skip');
  await shot(t, 'tut-reveal-result2');
  check(t, await t.has('btn.reveal.ok'), 'the reveal ceremony shows its result');
  await t.clickIf('btn.reveal.ok');
  await t.cheat('do=skiptutorial');
  await t.cheat('do=home');
  await t.calm();
}

async function specimens(t, log, tag) {
  log(tag + ': specimens');
  await go(t, 'specimens');
  await shot(t, tag + '-roster'); await checkBounds(t, 'roster');
  for (const f of ['free', 'busy', 'trouble', 'fav', 'all']) await t.click('tab.specfilter.' + f);
  await t.click('tab.specfilter.trouble'); await shot(t, tag + '-roster-trouble'); await t.click('tab.specfilter.all');
  await t.click('btn.spec.sort'); await shot(t, tag + '-roster-sort');
  const sortPick = await firstId(t, 'pick.', true);
  if (check(t, sortPick, 'the sort picker lists options')) await t.click(sortPick);
  const tile = await firstId(t, 'spec.', true);
  if (!check(t, tile && /^spec\.\d+$/.test(tile), 'the roster has a specimen tile (got ' + tile + ')')) return;
  await t.click(tile);
  await shot(t, tag + '-dossier-file'); await checkBounds(t, 'dossier');
  // rename
  await t.click('btn.spec.rename');
  await t.type('input.spec.name', 'Lord Fizzwick');
  await shot(t, tag + '-dossier-rename');
  await t.click('btn.spec.rename.ok');
  check(t, (await t.page.content()).indexOf('Lord Fizzwick') >= 0, 'the new name shows on the dossier');
  await t.click('btn.spec.fav');
  // genome
  await t.click('tab.spec.genome'); await shot(t, tag + '-dossier-genome');
  const gene = await firstId(t, 'gene.', true);
  if (check(t, gene, 'the genome view lists gene rows')) { await t.click(gene); await shot(t, tag + '-gene-info'); await t.click('btn.gene.ok'); }
  // role & gear
  await t.click('tab.spec.role'); await shot(t, tag + '-dossier-role');
  if (await t.enabled('btn.spec.role')) { await t.click('btn.spec.role'); await shot(t, tag + '-pick-role'); await t.back(); }
  if (await t.enabled('btn.spec.gear')) {
    await t.click('btn.spec.gear'); await shot(t, tag + '-pick-gear');
    const g = await firstId(t, 'pick.', true);
    if (g) await t.click(g); else await t.back();
    await shot(t, tag + '-dossier-geared');
  }
  const skill = await firstId(t, 'btn.spec.skill.', false);
  if (skill) await t.click(skill);     // either learns it or explains why not
  // care
  await t.click('tab.spec.care'); await shot(t, tag + '-dossier-care');
  if (await t.has('btn.spec.treat')) await t.click('btn.spec.treat');
  if (await t.enabled('btn.spec.post')) { await t.click('btn.spec.post'); await shot(t, tag + '-pick-posting'); const p = await firstId(t, 'pick.', true); if (p) await t.click(p); else await t.back(); }
  await t.click('btn.spec.release'); await shot(t, tag + '-release-confirm', undefined, true);   // a favourite refuses with a reason instead of a dialog
  if ((await t.state()).modals > 0) await t.back();
  // history
  await t.click('tab.spec.history'); await shot(t, tag + '-dossier-history');
  await t.click('tab.spec.file');
  await t.back();
  check(t, (await t.state()).screen === 'specimens', 'Back from a dossier returns to the roster');
}

async function genetics(t, log, tag, opts) {
  log(tag + ': genetics');
  await go(t, 'specimens');
  const tile = await firstId(t, 'spec.', true);
  await t.click(tile);
  await t.click('btn.spec.mutate');
  check(t, (await t.state()).screen === 'genetics', 'the dossier shortcut opens the laboratory');
  await shot(t, tag + '-lab'); await checkBounds(t, 'laboratory');
  await t.click('btn.mutate.subject'); await shot(t, tag + '-lab-pick-subject'); await t.back();
  // walk the shelf: locked catalysts explain themselves, unlocked ones select
  const cats = await ids(t, 'cat.');
  check(t, cats.length >= 10, 'the catalyst shelf lists the catalysts (' + cats.length + ')');
  for (const c of cats.slice(0, 5)) await t.click(c.id);
  const locked = cats.find(c => c.disabled);
  if (locked) { await t.click(locked.id); check(t, (await t.state()).lastToast.length > 0, 'a locked catalyst explains itself'); }
  const usable = cats.filter(c => !c.disabled);
  await t.click(usable[0].id);
  if (await t.enabled('btn.mutate.synth')) await t.click('btn.mutate.synth');
  await shot(t, tag + '-lab-forecast');
  check(t, await t.enabled('btn.mutate.start'), 'a mutation can be started with a stocked catalyst');
  const before = (await mutateJobs(t)).length;
  await t.click('btn.mutate.start');
  let jobs = await mutateJobs(t);
  if (!check(t, jobs.length === before + 1, 'Start Mutation adds a tank job')) return;
  const job = jobs[jobs.length - 1];
  await shot(t, tag + '-lab-cooking');

  // the stabiliser
  await t.click('btn.stabilise.' + job.id);
  await shot(t, tag + '-stab-intro');
  if (opts && opts.needle) {
    await t.click('btn.stab.needle');
    await shot(t, tag + '-stab-needle', 100);
    for (let r = 0; r < 4; r++) {
      await t.page.waitForTimeout(300 + r * 130);
      await t.click('btn.stab.tap');                       // LOCK
      if (r === 0) await shot(t, tag + '-stab-needle-locked', 100);
      if (r < 3) await t.click('btn.stab.tap');            // next round
    }
  } else {
    await t.click('btn.stab.calm');
    await playChecklist(t, tag + '-stab-calm');
  }
  await shot(t, tag + '-stab-done');
  check(t, await t.has('btn.stab.done'), 'the stabiliser finishes with a score');
  if (!(opts && opts.needle)) check(t, (await t.page.content()).indexOf('100%') >= 0, 'a faultless checklist scores 100%');
  await t.click('btn.stab.done');
  check(t, !(await t.has('btn.stabilise.' + job.id)), 'one stabilisation per experiment');

  // wait it out, then open the tank
  await t.skip(Math.ceil(job.left) + 5);
  await shot(t, tag + '-lab-ready');
  check(t, await t.enabled('btn.reveal.' + job.id), 'a finished tank can be opened');
  await t.click('btn.reveal.' + job.id);
  if (await t.has('btn.reveal.skip')) { await shot(t, tag + '-reveal-buildup', 100); await t.click('btn.reveal.skip'); }
  await shot(t, tag + '-reveal'); await checkBounds(t, 'reveal');
  check(t, await t.has('btn.reveal.ok'), 'the reveal shows the result');
  await t.click('btn.reveal.share');
  check(t, (await t.state()).screen === 'sharecard', 'Share on the reveal opens the share card');
  await shot(t, tag + '-reveal-sharecard');
  // Back first dismisses a line from DAVE if he happens to be talking, exactly as it does for a player
  for (let i = 0; i < 3 && (await t.state()).screen === 'sharecard'; i++) await t.back();
  check(t, await t.has('btn.reveal.ok'), 'Back from the share card returns to the reveal');
  await t.click('btn.reveal.ok');
  check(t, (await mutateJobs(t)).length === before, 'the tank is free again after the reveal');
}

async function breeding(t, log, tag) {
  log(tag + ': breeding');
  await go(t, 'breeding');
  await shot(t, tag + '-breed-empty'); await checkBounds(t, 'breeding');
  await t.click('btn.breed.start');
  check(t, (await t.state()).lastToast.length > 0, 'Begin Breeding explains what is missing');
  await t.click('btn.breed.a'); await shot(t, tag + '-breed-pick-a');
  const firsts = (await ids(t, 'pick.a')).filter(n => !n.disabled);
  await t.click(firsts[0].id);
  await t.click('btn.breed.b'); await shot(t, tag + '-breed-pick-b');
  await t.back();
  // try pairs until the Game says one can go ahead (not every species gets on with every other)
  let ok = false;
  for (const f of firsts.slice(0, 6)) {
    await t.click('btn.breed.a'); await t.click(f.id);
    await t.click('btn.breed.b');
    const picks = (await ids(t, 'pick.a')).filter(n => !n.disabled);
    await t.back();
    for (const p of picks.slice(0, 10)) {
      await t.click('btn.breed.b'); await t.click(p.id);
      if (await t.enabled('btn.breed.start')) { ok = true; break; }
    }
    if (ok) break;
  }
  await shot(t, tag + '-breed-forecast');
  if (!check(t, ok, 'some pair in the roster is allowed to breed')) return;
  const before = (await breedJobs(t)).length;
  await t.click('btn.breed.start');
  const jobs = await breedJobs(t);
  if (!check(t, jobs.length === before + 1, 'Begin Breeding starts an incubation')) return;
  const job = jobs[jobs.length - 1];
  await shot(t, tag + '-breed-incubating');
  const aliens = (await t.state()).aliens;
  await t.skip(Math.ceil(job.left) + 5);
  await shot(t, tag + '-breed-ready');
  check(t, await t.enabled('btn.hatch.' + job.id), 'a finished egg can be hatched');
  await t.click('btn.hatch.' + job.id);
  if (await t.has('btn.hatch.skip')) { await shot(t, tag + '-hatch-buildup', 100); await t.click('btn.hatch.skip'); }
  await shot(t, tag + '-hatch'); await checkBounds(t, 'hatch');
  check(t, (await t.state()).aliens === aliens + 1, 'hatching adds a specimen');
  await t.click('btn.hatch.ok');
  check(t, (await breedJobs(t)).length === before, 'the chamber is free after hatching');
}

async function codex(t, log, tag) {
  log(tag + ': codex');
  await go(t, 'codex');
  await shot(t, tag + '-codex-species'); await checkBounds(t, 'codex');
  const total = await t.text('codex.total');
  check(t, /^\d+%$/.test((total || '').trim()), 'the codex shows an overall percentage (got ' + total + ')');
  const sp = (await ids(t, 'codex.sp.'));
  check(t, sp.length >= 20, 'every species has a plate or a silhouette (' + sp.length + ')');
  const s = await t.state();
  await t.click('codex.sp.goblin'); await shot(t, tag + '-codex-species-file'); await t.clickIf('btn.species.ok');
  await t.click(sp[sp.length - 1].id); await t.calm();     // redacted or not, it must answer
  await t.click('tab.codex.genes'); await shot(t, tag + '-codex-genes');
  const gene = (await ids(t, 'codex.gene.'))[0];
  await t.click(gene.id); await t.calm();
  await t.click('tab.codex.synergies'); await shot(t, tag + '-codex-synergies');
  await t.click('tab.codex.catalysts'); await shot(t, tag + '-codex-catalysts');
  await t.click('tab.codex.hostiles'); await shot(t, tag + '-codex-hostiles');
  const en = await firstId(t, 'codex.en.', true);
  if (en) { await t.click(en); await shot(t, tag + '-codex-hostile-file'); await t.calm(); }
  await t.click('tab.codex.species');
  void s;
}

async function shareCard(t, log, tag) {
  log(tag + ': share card');
  await go(t, 'specimens');
  await t.click(await firstId(t, 'spec.', true));
  await t.click('btn.spec.share');
  check(t, (await t.state()).screen === 'sharecard', 'the dossier opens the share card');
  await shot(t, tag + '-share-specimen'); await checkBounds(t, 'share card');
  const sharesBefore = ((await t.log()).platform || []).filter(l => l.indexOf('share "') === 0).length;
  await t.click('btn.share.send');
  await t.settle(300);
  const logNow = (await t.log()).platform || [];
  const shares = logNow.filter(l => l.indexOf('share "') === 0);
  check(t, shares.length === sharesBefore + 1, 'Share hands the card to the platform');
  await shot(t, tag + '-share-sent');
  await t.click('btn.share.pick'); await shot(t, tag + '-share-pick'); await t.back();
  await t.click('btn.share.style.gold');                    // owned or not, it must answer
  await t.click('tab.share.facility'); await shot(t, tag + '-share-facility');
  // nowhere to share to: the caption can still be copied
  await t.cheat('do=sharefails&v=1');
  await t.click('btn.share.send'); await t.settle(300);
  await shot(t, tag + '-share-failed');
  await t.click('btn.share.copy');
  check(t, ((await t.log()).platform || []).some(l => l.indexOf('copy ') === 0), 'Copy Text puts the caption on the clipboard');
  await t.cheat('do=sharefails&v=0');
  // the exported card itself, at its real size
  const m = /-> (.*share-\d+\.html)/.exec(shares[shares.length - 1] || '');
  if (check(t, m && fs.existsSync(m[1]), 'the platform received a rendered card')) {
    const p2 = await t.browser.newPage({ viewport: { width: 1200, height: 630 }, deviceScaleFactor: 1 });
    await p2.goto('file://' + m[1]);
    await p2.evaluate(() => document.fonts.ready);
    await p2.waitForTimeout(300);
    await p2.screenshot({ path: path.join(SHOTS, DIR, tag + '-card-export-' + t.width + '.png') });
    await p2.close();
  }
  await t.back();
}

async function lateGame(t, log) {
  log('late game: a full house');
  await t.cheat('do=labkit&kit=late');
  await t.calm();
  await go(t, 'specimens');
  await shot(t, 'late-roster'); await checkBounds(t, 'late roster');
  await t.click('btn.spec.sort'); const sp = (await ids(t, 'pick.')).filter(n => !n.disabled); await t.click(sp[Math.min(4, sp.length - 1)].id);
  await shot(t, 'late-roster-sorted');
  const tiles = (await ids(t, 'spec.')).filter(n => /^spec\.\d+$/.test(n.id));
  check(t, tiles.length >= 12, 'the late roster is full (' + tiles.length + ')');
  await t.click(tiles[0].id); await shot(t, 'late-dossier');
  await t.click('tab.spec.genome'); await shot(t, 'late-dossier-genome');
  await t.click('tab.spec.care'); await shot(t, 'late-dossier-care');
  await t.back();

  // fill every tank
  await go(t, 'genetics');
  for (let i = 0; i < 6; i++) {
    if (!(await t.enabled('btn.mutate.start'))) {
      await t.click('btn.mutate.subject');
      const p = (await ids(t, 'pick.a')).filter(n => !n.disabled);
      if (!p.length) { await t.back(); break; }
      await t.click(p[i % p.length].id);
      if (!(await t.enabled('btn.mutate.start'))) break;
    }
    await t.click('btn.mutate.start');
  }
  await shot(t, 'late-lab-full'); await checkBounds(t, 'late laboratory');
  await t.click('btn.mutate.start');
  check(t, (await t.state()).lastToast.length > 0, 'a full laboratory explains why it cannot start another');
  await t.skip(4000);
  await shot(t, 'late-lab-ready');
  for (const j of await mutateJobs(t)) {
    await t.click('btn.reveal.' + j.id);
    await t.clickIf('btn.reveal.skip');
    await shot(t, 'late-reveal-' + j.id);
    await t.click('btn.reveal.ok');
  }

  await breeding(t, log, 'late');
  await codex(t, log, 'late');

  log('late game: large text');
  await t.cheat('do=pref&k=large&v=1');
  await go(t, 'specimens'); await shot(t, 'large-roster'); await checkBounds(t, 'large roster');
  await t.click((await ids(t, 'spec.')).filter(n => /^spec\.\d+$/.test(n.id))[1].id);
  await shot(t, 'large-dossier'); await checkBounds(t, 'large dossier');
  await t.click('tab.spec.genome'); await shot(t, 'large-dossier-genome');
  await t.click('btn.spec.mutate'); await shot(t, 'large-lab'); await checkBounds(t, 'large laboratory');
  await go(t, 'breeding'); await shot(t, 'large-breeding'); await checkBounds(t, 'large breeding');
  await go(t, 'codex'); await shot(t, 'large-codex'); await checkBounds(t, 'large codex');
  await go(t, 'sharecard', 'facility:0'); await shot(t, 'large-share'); await checkBounds(t, 'large share card');
  await t.cheat('do=pref&k=large&v=0');

  log('late game: reduced motion');
  await t.cheat('do=pref&k=reduced&v=1');
  await go(t, 'genetics');
  if (await findStartable(t)) {
    await t.click('btn.mutate.start');
    const jobs = await mutateJobs(t);
    const job = jobs[jobs.length - 1];
    await t.click('btn.stabilise.' + job.id);
    await shot(t, 'reduced-stab-intro');
    await t.click('btn.stab.calm');
    await playChecklist(t, null);
    await t.click('btn.stab.done');
    await t.skip(Math.ceil(job.left) + 5);
    await t.click('btn.reveal.' + job.id);
    check(t, !(await t.has('btn.reveal.skip')), 'reduced motion skips the build-up');
    await shot(t, 'reduced-reveal');
    await t.click('btn.reveal.ok');
  }
  await t.cheat('do=pref&k=reduced&v=0');
}

async function play(width, log) {
  fs.mkdirSync(path.join(SHOTS, DIR), { recursive: true });
  const t = await open({ url: URL, width });
  t.rawClick = t.click;
  t.click = async (id, o) => { await clearToasts(t); return t.rawClick(id, o); };
  try {
    await fresh(t);
    await tutorialPath(t, log);

    log('mid game: laboratories, a breeding chamber and a handful of specimens');
    await t.cheat('do=labkit&kit=mid');
    await t.calm();
    await specimens(t, log, 'mid');
    await genetics(t, log, 'mid', { needle: false });
    await genetics(t, log, 'mid2', { needle: true });
    await breeding(t, log, 'mid');
    await codex(t, log, 'mid');
    await shareCard(t, log, 'mid');

    await lateGame(t, log);

    const s = await t.state();
    check(t, s.errors === 0, 'the server recorded no exceptions (' + s.errors + ')');
    check(t, s.artErrors === 0, 'no art exceptions (' + s.artErrors + ')');
  } catch (e) {
    t.problems.push('playtest aborted: ' + e.message);
    try { await shot(t, 'aborted'); } catch (e2) { /* the page may be gone */ }
  }
  const problems = await t.finish();
  return { problems, shots: t.shots.length };
}

(async () => {
  const widths = arg('width', null) ? [parseInt(arg('width', '1280'), 10)] : [1280, 1560];
  let failed = false;
  for (const w of widths) {
    console.log('=== ' + w + ' × 720 against ' + URL + ' ===');
    const r = await play(w, m => console.log(m));
    console.log(r.shots + ' screenshots in dotnet/out/shots/' + DIR + '/');
    if (r.problems.length) { failed = true; console.log('PROBLEMS (' + r.problems.length + '):'); for (const p of r.problems) console.log('  - ' + p); }
    else console.log('no problems');
  }
  process.exit(failed ? 1 : 0);
})();
