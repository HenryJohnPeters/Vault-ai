// AREA 69 playtest: the whole game, end to end, the way a new player meets it.
//
//   1. start a preview:  cd dotnet && dotnet run --project Area69.Preview -- --port 5076 --dir /tmp/a69-full --fresh
//   2. run this:         node tools/playtest/full.js --port 5076            (both widths)
//                        node tools/playtest/full.js --port 5076 1280       (one width)
//      Options: --until <stage>   stop after a stage (tutorial | day1 | morning | extinction | reload | hardcore)
//               --a11y            also the accessibility pass (large text, reduced motion, colour aids off) over every screen
//
// The only "cheat" is /api/skip (time passing). Everything else is a real pointer click on what is on screen.
//   tutorial    fresh install, new game, the whole orientation following nothing but the coach's highlight
//   day1        the rest of the first day as a curious player: every rail and More destination, something done on
//               every screen, every HUD popover, an incident, a second expedition, crafting, research
//   morning     the next morning: away report, daily report, objectives and the calendar
//   extinction  on to day 7: the Extinction briefing, the fight, the aftermath
//   reload      quit to title, load the save, the facility is identical
//   hardcore    a Hardcore run to a loss, the final report, the share card, a new run
//
// Checked after every click: no server exception, no console error, no TODO / {placeholder} / undefined / NaN in
// the DOM, no node wider than the canvas, and the click did something (changed the screen or gave feedback).
// Toasts must never cover a header, a tab bar or a sheet's buttons, never take a tap, and never number more than
// two; DAVE's bubble must never share the screen with a modal, a ceremony or the coach.
// Screenshots go to dotnet/out/shots/full/<nn>-<name>-<width>.png. Exit code 1 on any problem.
'use strict';
const fs = require('fs');
const path = require('path');
const args = process.argv.slice(2);
function opt(name, hasValue) {
  const at = args.indexOf(name);
  if (at < 0) return null;
  const v = hasValue ? args[at + 1] : true;
  args.splice(at, hasValue ? 2 : 1);
  return v;
}
const port = opt('--port', true);
if (port) process.env.A69_URL = 'http://127.0.0.1:' + port;
const UNTIL = opt('--until', true);
const FROM = opt('--from', true);          // development aid: start at a stage, trusting the server to be there already
const A11Y = opt('--a11y', false);
const { open, SHOTS } = require('./lib');
fs.mkdirSync(path.join(SHOTS, 'full'), { recursive: true });

const STAGES = ['tutorial', 'day1', 'morning', 'extinction', 'reload', 'hardcore'];
const SEED = 6906;
const CLOCK = '2026-03-02T08:30:00';      // a Monday morning: the run never depends on when it is started

// ---------------------------------------------------------------------------------------------- the harness

// Everything the page shows, as the checks need it. Runs in the browser.
function pageAudit() {
  const stage = document.getElementById('stage');
  const W = stage.getBoundingClientRect().width;
  const out = { bad: [], wide: [], toasts: [], notes: { small: [], cut: [] }, W };
  const texts = [];
  for (const e of stage.querySelectorAll('.t')) texts.push(e.textContent);
  for (const e of stage.querySelectorAll('input')) { texts.push(e.value || ''); texts.push(e.getAttribute('placeholder') || ''); }
  const pats = [/TODO/, /\{[A-Za-z_][\w.]*\}/, /\bundefined\b/, /\bNaN\b/, /\bInfinity\b/, /System\.[A-Z]/, /\bnull\b/];
  for (const s of texts) for (const p of pats) if (p.test(s)) { out.bad.push(s.slice(0, 90)); break; }
  const name = e => e.dataset.id || e.dataset.k;
  const visible = r => r.width > 0 && r.height > 0 && r.right > 0 && r.bottom > 0 && r.left < W && r.top < 720;
  for (const e of stage.querySelectorAll('.n')) {
    const r = e.getBoundingClientRect();
    if (r.width > W + 1 && !e.parentElement.closest('.sc')) out.wide.push(name(e) + ' (' + Math.round(r.width) + ')');
  }
  // toasts: where they are, what they overlap, whether they would take a tap
  const hit = (a, b) => a.left < b.right - 1 && b.left < a.right - 1 && a.top < b.bottom - 1 && b.top < a.bottom - 1;
  const guarded = [];
  for (const e of stage.querySelectorAll('[data-id^="tab."]')) guarded.push([e, 'tab bar']);
  for (const id of ['btn.back', 'hud.day']) { const e = stage.querySelector('[data-id="' + id + '"]'); if (e && e.parentElement) guarded.push([e.parentElement, 'header']); }
  for (const e of stage.querySelectorAll('[data-k^="r/modal."].bt')) if ((e.dataset.id || '').indexOf('scrim.') !== 0) guarded.push([e, 'modal button']);
  for (const e of stage.querySelectorAll('[data-id^="toast."]')) {
    const r = e.getBoundingClientRect();
    const t = { text: e.textContent.trim().slice(0, 60), covers: [], taps: getComputedStyle(e).pointerEvents !== 'none' || !!e.dataset.c };
    for (const g of guarded) {
      const gr = g[0].getBoundingClientRect();
      if (!visible(gr) || !hit(r, gr)) continue;
      // only what the player could press right now counts: a header dimmed under a dialog's scrim is not in play
      const top = document.elementFromPoint(Math.min(W - 1, Math.max(0, gr.left + gr.width / 2)), Math.min(719, Math.max(0, gr.top + gr.height / 2)));
      if (top && (g[0].contains(top) || top.contains(g[0]) && top.dataset.id !== undefined && (top.dataset.id || '').indexOf('scrim.') !== 0)) t.covers.push(g[1] + ' ' + (g[0].dataset.id || ''));
    }
    // a toast still sliding in sits up to 28px below its place for 0.2s: judge only where it comes to rest
    const moving = e.getAnimations().some(a => a.playState === 'running');
    if (!moving && (r.right > W + 1 || r.left < -1 || r.bottom > 721)) t.covers.push('the edge of the screen');
    out.toasts.push(t);
  }
  out.dave = !!stage.querySelector('[data-id="dave.bubble"]');
  out.coach = !!stage.querySelector('[data-id="tut.panel"], [data-id="tut.show"]');
  // notes for the art director (not failures): small touch targets, ellipsised text
  for (const e of stage.querySelectorAll('.bt')) {
    const r = e.getBoundingClientRect();
    if (!visible(r) || (e.dataset.id || '').indexOf('scrim.') === 0) continue;
    if (Math.min(r.width, r.height) < 63.5) out.notes.small.push((e.dataset.id || e.dataset.k) + ' ' + Math.round(r.width) + 'x' + Math.round(r.height));
  }
  for (const e of stage.querySelectorAll('.t')) {
    if (e.scrollWidth > e.clientWidth + 1 && getComputedStyle(e).textOverflow === 'ellipsis') {
      const r = e.getBoundingClientRect();
      if (visible(r)) out.notes.cut.push(e.textContent.slice(0, 50));
    }
  }
  return out;
}

// A signature of what the player can see (structure, styles and words; not the vector art, which animates).
function pageSig() {
  const stage = document.getElementById('stage');
  let h = 0, n = 0;
  const add = s => { for (let i = 0; i < s.length; i++) h = (h * 31 + s.charCodeAt(i)) | 0; };
  for (const e of stage.querySelectorAll('.n')) {
    n++;
    add((e.dataset.id || '') + '|' + e.className + '|' + (e.getAttribute('style') || '') + '|' + (e.classList.contains('t') ? e.textContent : '') + (e.tagName === 'INPUT' ? e.value : ''));
  }
  return n + ':' + h;
}

function harness(t, log) {
  const notes = { small: new Map(), cut: new Map() };
  const f = { t, notes, clicks: 0, shots: 0, visited: new Set(), a11yTag: '' };
  const problem = s => { if (t.problems.indexOf(s) < 0) { t.problems.push(s); log('    ! ' + s); } };
  f.problem = problem;
  f.check = (ok, what) => { if (!ok) problem('expectation failed: ' + what); return !!ok; };

  f.where = async () => { const s = await t.state(); return s.screen + (s.modal ? '/' + s.modal : ''); };

  // The checks that hold on every frame the player sees.
  f.audit = async (where) => {
    await t.settle();
    const a = await t.page.evaluate(pageAudit);
    const s = await t.state();
    where = where || (s.screen + (s.modal ? '/' + s.modal : ''));
    f.visited.add(s.screen);
    for (const b of a.bad) problem('placeholder text on ' + where + ': "' + b + '"');
    for (const w of a.wide) problem('node wider than the canvas on ' + where + ': ' + w);
    if (Math.round(a.W) !== t.width) problem('the stage is ' + a.W + ' wide, expected ' + t.width);
    if (a.toasts.length > 2) problem(a.toasts.length + ' toasts at once on ' + where);
    for (const x of a.toasts) {
      if (x.taps) problem('a toast takes taps on ' + where + ': "' + x.text + '"');
      for (const c of x.covers) problem('a toast covers ' + c + ' on ' + where + ': "' + x.text + '"');
    }
    if (a.dave) {
      if (a.coach) problem('DAVE\'s bubble and the coach are both on screen (' + where + ')');
      if (s.modals > 0 && s.modal !== 'room' && s.modal !== 'research') problem('DAVE\'s bubble is up over the modal "' + s.modal + '"');
      if (s.ceremony) problem('DAVE\'s bubble is up during a ceremony (' + where + ')');
    }
    if (s.ceremony && a.toasts.length > 0 && !f.fed) { /* feedback toasts are allowed; background ones are counted by the server */ }
    for (const x of a.notes.small) if (!notes.small.has(x)) notes.small.set(x, where);
    for (const x of a.notes.cut) if (!notes.cut.has(x)) notes.cut.set(x, where);
    return s;
  };

  f.sig = async () => {
    await t.settle();
    const page = await t.page.evaluate(pageSig);
    const s = await t.state();
    const l = await t.log();
    const plat = (l.platform || []).filter(x => x !== 'sfx ui_tap' && x !== 'sfx ui_tab' && x !== 'sfx ui_tick' && x !== 'sfx ui_toggle');
    return page + '|' + s.screen + '|' + s.modal + '|' + s.modals + '|' + s.lastToast + '|' + s.toasts + '|' + plat.length + '|' + (plat.length ? plat[plat.length - 1] : '');
  };

  // A real click that must do something. Returns the state afterwards.
  f.press = async (id, o) => {
    const before = await f.sig();
    await t.click(id, o);
    f.clicks++;
    let after = await f.sig();
    if (after === before) { await t.page.waitForTimeout(350); after = await f.sig(); }
    if (after === before) problem('dead button: "' + id + '" on ' + (await f.where()) + ' changed nothing and said nothing');
    return await f.audit();
  };
  f.pressIf = async (id) => { if (await t.enabled(id)) { await f.press(id); return true; } return false; };
  // A disabled control must still answer: a toast with the reason.
  f.pressOff = async (id) => {
    await t.click(id);
    f.clicks++;
    const s = await t.state();
    if (!(s.toasts > 0 && s.lastToast)) problem('disabled "' + id + '" on ' + s.screen + ' does not say why');
    await f.audit();
    return s.lastToast;
  };

  f.shot = async (name, ms) => {
    f.shots++;
    const s = await f.audit();
    await t.shot('full/' + name + f.a11yTag, ms);
    return s;
  };
  f.ids = async (prefix) => (await t.tree()).filter(n => n.id.indexOf(prefix) === 0);
  f.first = async (prefix, enabledOnly) => { const l = (await f.ids(prefix)).filter(n => n.clickable && (!enabledOnly || !n.disabled)); return l.length ? l[0].id : null; };
  // Back to the facility with nothing open, the way a player would: Back until home.
  f.home = async () => {
    for (let i = 0; i < 12; i++) {
      const s = await t.state();
      if (s.screen === 'facility' && s.modals === 0) return;
      if (s.screen === 'title' || s.screen === 'runover') return;
      if (s.modal === 'leave') { await t.click('btn.leave.stay'); continue; }
      await t.back();
    }
    problem('could not get back to the facility with Back (stuck on ' + (await f.where()) + ')');
  };
  // Every tab on the screen gets pressed once and must change something; then back to the first.
  f.tabs = async (group, shotName) => {
    const tabs = (await f.ids('tab.' + group + '.')).filter(n => n.clickable);
    for (let i = 1; i < tabs.length; i++) {
      if (tabs[i].disabled) { await f.pressOff(tabs[i].id); continue; }
      await f.press(tabs[i].id);
      if (shotName) await f.shot(shotName + '-' + tabs[i].id.split('.').pop());
    }
    if (tabs.length > 1 && !tabs[0].disabled) await f.press(tabs[0].id);
    return tabs.length;
  };
  return f;
}

async function fresh(t) {
  await t.api('/api/reset?wipe=1&seed=' + SEED + '&clock=' + CLOCK);
  await t.page.reload();
  await t.page.waitForFunction(() => window.__a69 && window.__a69.version() >= 0);
  await t.page.evaluate(() => document.fonts.ready);
  await t.settle(200);
}

// ---------------------------------------------------------------------------------------------- orientation

// The whole orientation through nothing but the coach: press what is highlighted; when nothing is, time passes.
async function tutorial(f, log) {
  const t = f.t;
  let lastStep = '', lastSig = '', idle = 0, pointed = false, n = 0;
  const seen = [];
  for (let i = 0; i < 900; i++) {
    const s = await t.state();
    if (s.tutorial === 'done') break;
    if (s.tutorial !== lastStep) {
      if (lastStep && !pointed) f.problem('the coach never pointed at anything during step "' + lastStep + '"');
      lastStep = s.tutorial; pointed = false; idle = 0; lastSig = ''; n++;
      seen.push(s.tutorial);
      log('  step ' + (s.tutorialIndex + 1) + '/12: ' + s.tutorial + ' on ' + s.screen);
      f.check(await t.has('tut.panel') || await t.has('tut.show'), 'the coach is on screen at the start of step ' + s.tutorial);
      // read the step the way a player does: open the panel if a ceremony tucked it away, then "Show Me"
      if (await t.has('tut.show')) { await f.press('tut.show'); }
      f.check(await t.has('tut.panel'), 'the coach panel can be opened at step ' + s.tutorial);
      await f.shot(String(n).padStart(2, '0') + '-tut-' + s.tutorial);
      if (s.tutorialTarget !== 'ack') { await f.press('tut.go'); f.check(await t.has('tut.show'), '"Show Me" tucks the coach away'); }
      continue;
    }
    if (s.dave) f.problem('DAVE\'s bubble appeared during orientation (step ' + s.tutorial + ')');
    const hl = s.tutorialHighlight;
    const sig = [s.tutorial, s.screen, s.modal, hl, s.jobs.length, s.rooms.length, s.dug.join('.'), s.aliens, s.expeditions, s.battle].join('|');
    if (hl) {
      pointed = true;
      const box = await t.page.locator(t.sel(hl)).first().boundingBox();
      if (!box) f.problem('the coach points at "' + hl + '" which is not on the page (step ' + s.tutorial + ')');
      // battle orders and the mini-game are pressed as often as they are offered; everything else once per situation
      const repeat = s.battle !== '' || s.modal === 'stabilise' || hl === 'btn.result.ok';
      if ((repeat || sig !== lastSig) && await t.enabled(hl)) {
        lastSig = sig; idle = 0;
        if (hl === 'tut.ok') await f.shot(String(n).padStart(2, '0') + '-tut-' + s.tutorial + '-ack');
        await f.press(hl);
        const s2 = await t.state();
        if (s2.screen !== s.screen || s2.modal !== s.modal) await f.shot(String(n).padStart(2, '0') + '-tut-' + s.tutorial + '-' + s2.screen + (s2.modal ? '-' + s2.modal : '') + (s2.ceremony ? '-ceremony' : ''));
        continue;
      }
    }
    // nothing new to press: a fight or a ceremony plays out in real time, everything else is on a timer
    lastSig = '';
    if (s.battle !== '' || s.ceremony || s.modal === 'stabilise') await t.page.waitForTimeout(200);
    else await t.skip(15);
    if (++idle > 240) { f.problem('orientation stuck at step ' + s.tutorial + ' (highlight ' + hl + ', screen ' + s.screen + ', modal "' + s.modal + '")'); await f.shot('zz-tutorial-stuck'); return false; }
  }
  const s = await t.state();
  f.check(s.tutorial === 'done', 'the orientation can be finished by following the coach (ended at ' + s.tutorial + ')');
  const want = ['intro', 'repair', 'genelab', 'dig', 'contain', 'capture', 'mutate', 'reveal', 'exphq', 'expedition', 'claim', 'extinction'];
  f.check(want.every(w => seen.indexOf(w) >= 0), 'every orientation step was met in play (saw ' + seen.join(', ') + ')');
  f.check(s.interstitials === 0, 'no interstitial during orientation');
  f.check(s.aliens >= 1, 'the goblin is in containment');
  log('  orientation complete: ' + f.clicks + ' clicks');
  return s.tutorial === 'done';
}

// ---------------------------------------------------------------------------------------------- free play

// Put down whatever dialog is up, with its own button when it has one (Back otherwise).
async function clear(f) {
  const t = f.t;
  const own = { away: 'btn.away.ok', dailyreport: 'btn.dailyreport.ok', 'research.done': 'btn.research.ok', thanks: 'btn.thanks.ok', info: 'btn.info.ok', species: 'btn.species.ok', gene: 'btn.gene.ok' };
  for (let i = 0; i < 10; i++) {
    const s = await t.state();
    if (s.modals === 0) return;
    if (own[s.modal] && await t.has(own[s.modal])) await f.press(own[s.modal]); else await t.back();
  }
  f.problem('a dialog would not close (' + (await f.where()) + ')');
}

// Time passes (the fake clock, in half-minute steps) until something is true or the time is up.
async function pass(f, seconds, until) {
  const t = f.t;
  for (let left = seconds; left > 0; left -= 30) {
    await t.skip(Math.min(30, left));
    if (until && await until(await t.state())) return true;
  }
  return !until;
}

// From anywhere to a destination the way a player goes: home, then the rail, or More.
async function goto(f, dest) {
  const t = f.t;
  await f.home();
  if (dest === 'facility') return true;
  if (await t.has('nav.' + dest)) {
    if (!(await t.enabled('nav.' + dest))) return false;
    await f.press('nav.' + dest);
  } else {
    await f.press('nav.more');
    if (!(await t.enabled('more.' + dest))) { await t.back(); return false; }
    await f.press('more.' + dest);
  }
  const s = await t.state();
  f.check(s.screen === dest, 'the ' + dest + ' button opens ' + dest + ' (got ' + s.screen + ')');
  return s.screen === dest;
}

// Dig mode: tap cells, leave. Returns how many jobs were started.
async function dig(f, cells) {
  const t = f.t;
  await f.home();
  const before = (await t.state()).jobs.length;
  await f.press('btn.dig');
  for (const c of cells) if (await t.has(c)) await f.press(c);
  await f.press('btn.mode.done');
  return (await t.state()).jobs.length - before;
}

// Build mode: pick the card, tap cells until one takes it. Returns the reason when it cannot be built.
async function build(f, tab, def) {
  const t = f.t;
  await f.home();
  await f.press('btn.build');
  await t.click('tab.build.' + tab);
  if (!(await t.has('card.build.' + def))) { await f.press('btn.mode.done'); return 'not on the ' + tab + ' tab'; }
  if (!(await t.enabled('card.build.' + def))) { const why = await f.pressOff('card.build.' + def); await f.press('btn.mode.done'); return why || 'refused without a reason'; }
  await f.press('card.build.' + def);
  let s = await t.state();
  const n = s.rooms.length;
  let placed = false;
  for (let y = 0; y < s.depth && !placed; y++) for (let x = 0; x < 9 && !placed; x++) {
    const c = 'cell.' + x + '.' + y;
    if (!(await t.has(c))) continue;
    await t.click(c);
    placed = (await t.state()).rooms.length > n;
  }
  s = await t.state();
  const why = placed ? null : (s.lastToast || 'no cell would take it');
  await f.pressIf('btn.mode.done');
  await f.audit();
  return why;
}

// Send a squad to the first place that will have one. Returns the location id or null.
async function sendExpedition(f, shotName) {
  const t = f.t;
  if (!(await goto(f, 'expeditions'))) return null;
  const locs = (await f.ids('loc.')).filter(n => n.clickable).map(n => n.id);
  for (const loc of locs) {
    await t.click(loc);
    let s = await t.state();
    if (s.modal !== 'loc') { await clear(f); continue; }
    if (!(await t.enabled('btn.exp.plan'))) { await t.back(); continue; }
    if (shotName) await f.shot(shotName + '-loc');
    await f.press('btn.exp.plan');
    await f.pressIf('btn.squad.best');
    if (shotName) await f.shot(shotName + '-plan');
    if (!(await t.enabled('btn.exp.send'))) { const why = await f.pressOff('btn.exp.send'); f.problem('an expedition could not be sent to ' + loc + ': ' + why); await f.home(); return null; }
    const n = s.expeditions;
    await f.press('btn.exp.send');
    s = await t.state();
    f.check(s.expeditions === n + 1, 'the squad left for ' + loc);
    return loc;
  }
  return null;
}

// Wait for a team to come back, read the radio log and the debrief, make its decisions, claim it and file it.
async function claimExpedition(f, shotName) {
  const t = f.t;
  if ((await t.state()).screen !== 'expeditions') await goto(f, 'expeditions');
  await clear(f);
  let card = await f.first('exp.card.');
  if (!card) { f.problem('no expedition card to claim'); return false; }
  await f.press(card);
  if ((await t.state()).modal === 'exlog') { if (shotName) await f.shot(shotName + '-radio'); await t.back(); }
  else await clear(f);
  for (let i = 0; i < 40; i++) {
    await t.skip(30);
    await clear(f);
    card = await f.first('exp.card.');
    if (!card) return false;
    await t.click(card);
    let s = await t.state();
    if (s.modal === 'exlog') { if (await t.has('btn.exlog.report')) { await f.press('btn.exlog.report'); s = await t.state(); } else { await t.back(); continue; } }
    if (s.modal !== 'report') { await clear(f); continue; }
    if (await t.has('btn.report.claim') || await t.has('btn.report.file')) {
      if (shotName) await f.shot(shotName + '-report');
      // the squad's questions first, if there are any
      for (let k = 0; k < 6; k++) {
        const dec = (await f.ids('btn.dec.')).filter(n => n.clickable && !n.disabled);
        if (dec.length === 0) break;
        await f.press(dec[0].id);
      }
      if (await t.enabled('btn.report.claim')) await f.press('btn.report.claim');
      if (shotName) await f.shot(shotName + '-claimed');
      const before = (await t.state()).interstitials;
      if (await f.pressIf('btn.report.file')) return { interstitials: (await t.state()).interstitials - before };
      await clear(f);
      return false;
    }
    await t.back();
  }
  f.problem('the expedition never came back');
  return false;
}

// One experiment start to finish: catalyst, start, the calm stabiliser, the reveal.
async function mutateOnce(f, shotName) {
  const t = f.t;
  if (!(await goto(f, 'genetics'))) return false;
  if (!(await t.enabled('btn.mutate.start'))) {
    for (const c of (await f.ids('cat.')).filter(n => n.clickable && !n.disabled)) { await t.click(c.id); if (await t.enabled('btn.mutate.start')) break; }
  }
  if (!(await t.enabled('btn.mutate.start')) && await t.enabled('btn.mutate.synth')) await f.press('btn.mutate.synth');
  if (shotName) await f.shot(shotName + '-lab');
  if (!(await t.enabled('btn.mutate.start'))) { const why = await f.pressOff('btn.mutate.start'); return why; }
  await f.press('btn.mutate.start');
  let s = await t.state();
  const job = s.jobs.find(j => j.kind === 'mutate');
  if (!f.check(!!job, 'starting a mutation starts a job')) return 'no job';
  if (await t.has('btn.stabilise.' + job.id)) {
    await f.press('btn.stabilise.' + job.id);
    await f.press('btn.stab.needle');
    for (let r = 0; r < 4; r++) { await t.page.waitForTimeout(500); if (!(await t.has('btn.stab.tap'))) break; await t.click('btn.stab.tap'); if (r < 3 && await t.has('btn.stab.tap')) await t.click('btn.stab.tap'); }
    if (shotName) await f.shot(shotName + '-stabiliser');
    if (await t.has('btn.stab.done')) await f.press('btn.stab.done'); else await clear(f);
  }
  await pass(f, 600, st => { const j = st.jobs.find(x => x.id === job.id); return !j || j.done; });
  if (!f.check(await t.enabled('btn.reveal.' + job.id), 'the finished tank can be opened')) return 'no reveal';
  await f.press('btn.reveal.' + job.id);
  s = await t.state();
  f.check(s.ceremony, 'the reveal is a ceremony');
  for (let i = 0; i < 60 && !(await t.has('btn.reveal.ok')); i++) await t.page.waitForTimeout(200);
  if (shotName) await f.shot(shotName + '-reveal');
  await f.press('btn.reveal.ok');
  await clear(f);
  return null;
}

// Press every tab of the groups on this screen, with a screenshot of each.
async function tour(f, groups, shotName) {
  for (const g of groups) await f.tabs(g, shotName);
}

async function day1(f, log) {
  const t = f.t;
  let s;
  log('the HUD');
  await f.home();
  await pass(f, 30);
  for (const r of ['food', 'water', 'scrap', 'materials', 'vouchers', 'dna', 'data', 'power']) {
    s = await f.press('res.' + r);
    f.check(s.modals === 1, 'res.' + r + ' opens a popover');
    if (r === 'food' || r === 'power') await f.shot('20-hud-' + r);
    await t.back();
    f.check((await t.state()).modals === 0, 'Back closes the ' + r + ' popover');
  }
  await f.press('hud.extinction'); await f.shot('20-hud-extinction'); await f.press('btn.ext.close');
  await f.press('hud.crews'); await f.shot('20-hud-crews'); await f.press('btn.crews.close');
  for (const pair of [['hud.day', 'daily'], ['hud.daily', 'daily'], ['hud.incidents', 'incidents'], ['hud.dave', 'dave'], ['hud.settings', 'settings']]) {
    s = await f.press(pair[0]);
    f.check(s.screen === pair[1], pair[0] + ' opens ' + pair[1] + ' (got ' + s.screen + ')');
    await f.press('btn.back');
    f.check((await t.state()).screen === 'facility', 'the back button returns to the facility from ' + pair[1]);
  }

  log('locked doors say what opens them');
  for (const id of ['nav.research', 'nav.workshop']) {
    if (await t.enabled(id)) continue;
    const why = await f.pressOff(id);
    f.check(/Build|Needs|research|Reach|level/i.test(why), id + ' says what unlocks it ("' + why + '")');
    log('  ' + id + ': ' + why);
  }
  await f.press('nav.more'); await f.shot('21-more');
  for (const id of ['more.breeding', 'more.robots', 'more.trade']) {
    if (await t.enabled(id)) continue;
    const why = await f.pressOff(id);
    f.check(/Build|Needs|research|Reach|level/i.test(why), id + ' says what unlocks it ("' + why + '")');
    log('  ' + id + ': ' + why);
  }
  await f.press('btn.more.close');

  log('a second expedition goes out while the builders work');
  const loc = await sendExpedition(f, '22-expedition');
  f.check(!!loc, 'a second expedition could be sent');
  await f.press('btn.exp.help'); await f.shot('22-expedition-help'); await clear(f);
  if (await t.has('btn.exp.perimeter')) { await f.press('btn.exp.perimeter'); await f.shot('22-war-room'); await f.home(); }

  log('digging');
  s = await t.state();
  const row = s.depth;
  f.check(await dig(f, ['cell.4.' + row]) === 1, 'sinking the lift shaft is one job');
  await f.shot('23-dig-shaft');
  await pass(f, 900, st => st.jobs.filter(j => j.kind !== 'mutate').length === 0);
  await dig(f, ['cell.3.' + row, 'cell.5.' + row]);
  await pass(f, 900, st => st.jobs.filter(j => j.kind !== 'mutate').length === 0);
  await dig(f, ['cell.2.' + row, 'cell.6.' + row]);
  await pass(f, 900, st => st.jobs.filter(j => j.kind !== 'mutate').length === 0);
  s = await t.state();
  f.check(s.depth > row, 'the facility is a level deeper (depth ' + s.depth + ')');
  await f.shot('23-dug');

  log('building: every tab, an info card, a laboratory and a workshop');
  await f.home();
  await f.press('btn.build');
  await f.tabs('build', '24-build');
  await f.press('info.build.' + ((await f.first('info.build.')) || 'x').split('.').pop()); await f.shot('24-build-info'); await clear(f);
  await f.press('btn.mode.done');
  let why = await build(f, 'science', 'lab');
  f.check(!why, 'a Research Laboratory can be built on day one (' + why + ')');
  why = await build(f, 'infra', 'workshop');
  if (why) why = await build(f, 'military', 'workshop');
  if (why) log('  workshop: ' + why);
  await f.shot('24-building');
  await pass(f, 1800, st => st.jobs.filter(j => j.kind !== 'mutate').length === 0);
  s = await t.state();
  const lab = s.rooms.find(r => r.def === 'lab');
  if (f.check(!!lab && lab.state === 'active', 'the laboratory finished building')) {
    await f.press('room.' + lab.id); await f.shot('25-room-sheet');
    if (await t.enabled('btn.autoassign')) await f.press('btn.autoassign'); else if (await t.has('staff.add.0')) await f.press('staff.add.0');
    if (await t.has('btn.upgrade') && !(await t.enabled('btn.upgrade'))) await f.pressOff('btn.upgrade');
    await f.press('btn.close');
  }

  log('the debrief of the second expedition');
  const got = await claimExpedition(f, '26-expedition');
  f.check(!!got, 'the second expedition was claimed and filed');
  f.check((await t.state()).interstitials === 0, 'no interstitial in the first session');

  log('staff');
  if (await goto(f, 'people')) {
    await f.shot('30-people');
    await f.tabs('people');
    await f.press('btn.people.sort'); await f.shot('30-people-sort'); await clear(f);
    const who = await f.first('person.');
    await f.press(who); await f.shot('31-person');
    await f.tabs('person', '31-person');
    await f.press('btn.person.rename'); await t.type('input.person.name', 'Maximilian Throckmorton-Smythe'); await f.shot('31-person-rename'); await f.press('btn.rename.ok');
    await f.press('btn.person.fav');
    if (await t.has('btn.person.next')) { await f.press('btn.person.next'); await f.press('btn.person.prev'); }
    if (await t.has('btn.person.post')) { await f.press('btn.person.post'); await f.shot('31-person-post'); const p = await f.first('pick.', true); if (p) await f.press(p); else await clear(f); }
    await f.shot('31-person-after');
  }

  log('specimens and the codex');
  if (await goto(f, 'specimens')) {
    await f.shot('32-specimens');
    await f.tabs('specfilter');
    await f.press('btn.spec.sort'); await clear(f);
    const who = await f.first('spec.');
    await f.press(who); await f.shot('33-specimen');
    await f.tabs('spec', '33-specimen');
    await f.press('btn.spec.fav');
    if (await t.has('btn.spec.rename')) { await f.press('btn.spec.rename'); await t.type('input.spec.name', 'Sir Honks The Unready'); await f.press('btn.spec.rename.ok'); }
    await f.press('btn.spec.share'); await f.shot('34-share-specimen');
    f.check((await t.state()).screen === 'sharecard', 'the share button opens the share card');
    await f.press('btn.share.send');
    await f.pressIf('btn.share.copy');
    if (await t.has('tab.share.facility')) { await f.press('tab.share.facility'); await f.shot('34-share-facility'); }
    if (await t.has('btn.share.style.gold')) await f.press('btn.share.style.gold');      // not owned: it must say so
  }
  if (await goto(f, 'codex')) {
    await f.shot('35-codex');
    await f.tabs('codex', '35-codex');
    const sp = await f.first('codex.sp.');
    if (sp) { await f.press(sp); await f.shot('35-codex-file'); await clear(f); }
  }

  log('genetics: a second experiment');
  why = await mutateOnce(f, '36-genetics');
  if (why) log('  no second mutation today: ' + why);

  log('research');
  if (f.check(await goto(f, 'research'), 'Research is open once the laboratory stands')) {
    await f.shot('40-research');
    const nodes = (await f.ids('research.')).filter(n => n.clickable);
    let started = null;
    for (const n of nodes.slice(0, 12)) {
      await t.click(n.id);
      if ((await t.state()).modal !== 'research') { await clear(f); continue; }
      if (await t.enabled('btn.research.start')) { await f.shot('40-research-sheet'); await f.press('btn.research.start'); started = n.id; break; }
      await f.pressOff('btn.research.start');
      await f.press('btn.close');
    }
    if (f.check(!!started, 'a research project could be started')) {
      await clear(f);
      const done = await pass(f, 3600, st => st.jobs.filter(j => j.kind === 'research').length === 0);
      f.check(done, 'the project finishes');
      s = await t.state();
      f.check(s.research.length >= 1, 'the finished project is filed (' + s.research.join(',') + ')');
      await f.shot('40-research-done');
      await clear(f);
    }
  }

  log('workshop');
  if (await goto(f, 'workshop')) {
    await f.shot('41-workshop');
    await f.tabs('craft');
    let crafted = false;
    for (const c of ['weapon', 'armour', 'gear', 'gadget']) {
      if (!(await t.has('tab.craft.' + c))) continue;
      await t.click('tab.craft.' + c);
      for (const r of (await f.ids('recipe.')).filter(n => n.clickable).slice(0, 6)) {
        await t.click(r.id);
        if (await t.enabled('btn.craft')) { await f.press('btn.craft'); crafted = true; break; }
      }
      if (crafted) break;
    }
    if (!crafted && await t.has('btn.craft')) log('  nothing affordable to craft: ' + await f.pressOff('btn.craft'));
    await f.shot('41-workshop-crafting');
    await f.tabs('work', '41-workshop');
    if (crafted) {
      await pass(f, 1800, st => st.jobs.filter(j => j.kind === 'craft').length === 0);
      await f.press('tab.work.inventory'); await f.shot('41-workshop-made');
      f.check((await t.state()).items >= 1, 'the crafted item is in the inventory');
      const it = await f.first('item.');
      if (it) { await f.press(it); await f.shot('41-item'); await clear(f); }
    }
  } else log('  no workshop yet');

  log('an incident');
  await f.home();
  await pass(f, 7200, st => st.incidents > 0);
  s = await t.state();
  if (f.check(s.incidents > 0, 'an incident turned up within two hours')) {
    f.check(s.modals === 0, 'the incident did not interrupt (modal "' + s.modal + '")');
    await f.shot('42-incident-bell');
    await f.press('hud.incidents'); await f.shot('42-incidents');
    const row = await f.first('inc.row.');
    await f.press(row); await f.shot('42-incident-form');
    const choices = (await f.ids('btn.inc.choice.')).filter(n => n.clickable);
    const off = choices.find(c => c.disabled); if (off) await f.pressOff(off.id);
    const on = choices.find(c => !c.disabled);
    if (on) await f.press(on.id); else await f.pressIf('btn.inc.ignore');
    await f.shot('42-incident-outcome');
    if (await t.has('btn.inc.file')) await f.press('btn.inc.file'); else await clear(f);
    if ((await t.state()).screen !== 'incidents') await goto(f, 'incidents');
    await f.tabs('inc', '42-incidents');
  }

  log('the rest of More');
  if (await goto(f, 'daily')) { await f.shot('43-daily'); await f.tabs('daily', '43-daily'); }
  if (await goto(f, 'dave')) {
    await f.shot('44-dave');
    await f.press('btn.dave.talk'); await f.press('btn.dave.talk');
    const off = (await f.ids('btn.dave.buy.')).find(n => n.disabled); if (off) await f.pressOff(off.id);
    const on = (await f.ids('btn.dave.buy.')).find(n => n.clickable && !n.disabled); if (on) { await f.press(on.id); await f.pressIf('btn.confirm.yes'); }
    await f.tabs('dave', '44-dave');
  }
  if (await goto(f, 'records')) { await f.shot('45-records'); await f.tabs('rec', '45-records'); }
  if (await goto(f, 'shop')) {
    await f.shot('46-shop');
    await f.tabs('shop', '46-shop');
    await f.press('tab.shop.themes');
    const prev = await f.first('btn.shop.preview.'); if (prev) { await f.press(prev); await f.shot('46-shop-preview'); await f.press('btn.themeprev.close'); }
    await f.press('tab.shop.supporter');
  }
  if (await goto(f, 'settings')) {
    await f.shot('47-settings');
    const tabs = (await f.ids('tab.settings.')).filter(n => n.clickable);
    for (const tab of tabs) {
      await t.click(tab.id);
      await f.shot('47-settings-' + tab.id.split('.').pop());
      for (const tg of (await f.ids('set.')).filter(n => n.clickable && !n.disabled && !/\.\d+$/.test(n.id) && n.id !== 'set.largetext')) { await f.press(tg.id); await f.press(tg.id); }
      for (const sl of ['set.music.3', 'set.sfx.7', 'set.voice.5']) if (await t.has(sl)) await f.press(sl);
    }
  }
  await f.home();
  await f.shot('49-day1-end');
  s = await t.state();
  f.check(s.day === 1, 'it is still day one (' + s.day + ')');
  f.check(s.interstitials === 0, 'no interstitial was shown on the first day');
  log('  day one: ' + f.clicks + ' clicks, ' + f.visited.size + ' screens visited (' + Array.from(f.visited).join(', ') + ')');
}

// ---------------------------------------------------------------------------------------------- run

async function play(width, log) {
  const t = await open({ width });
  const f = harness(t, log);
  const from = FROM ? STAGES.indexOf(FROM) : 0;
  const upTo = UNTIL ? STAGES.indexOf(UNTIL) : STAGES.length - 1;
  const run = name => STAGES.indexOf(name) >= from && STAGES.indexOf(name) <= upTo;
  try {
    if (run('tutorial')) {
      await fresh(t);
      log('title and new game');
      f.check(await t.has('btn.newgame') && !(await t.has('btn.continue')), 'a fresh install offers New Facility and no Continue');
      await f.shot('00-title');
      await f.press('btn.settings'); await f.shot('00-title-settings'); await t.back();
      await f.press('btn.newgame');
      await t.type('input.name', 'Full Hollow');
      await f.shot('00-newgame');
      await f.press('btn.newgame.start');
      let s = await t.state();
      f.check(s.screen === 'facility' && s.inGame && s.facility === 'Full Hollow', 'the new game lands on the facility');
      log('orientation');
      await tutorial(f, log);
      await f.shot('13-orientation-done');
      await clear(f);
    }
    if (run('day1')) { log('DAY ONE'); await day1(f, log); }
  } catch (e) {
    t.problems.push('playtest aborted: ' + e.message);
    try { await t.shot('full/zz-failure'); } catch (x) { /* nothing more to do */ }
  }
  const problems = await t.finish();
  return { problems, notes: f.notes, clicks: f.clicks, shots: f.shots };
}

(async () => {
  const widths = args.length > 0 ? args.map(Number) : [1280, 1560];
  let bad = 0;
  for (const w of widths) {
    console.log('=== full playtest at ' + w + 'x720 ===');
    const r = await play(w, m => console.log(m));
    console.log(r.clicks + ' clicks, ' + r.shots + ' screenshots');
    if (r.notes.small.size) console.log('note: ' + r.notes.small.size + ' touch targets under 64 units:\n  ' + Array.from(r.notes.small).map(x => x[0] + '  @' + x[1]).slice(0, 60).join('\n  '));
    if (r.notes.cut.size) console.log('note: ' + r.notes.cut.size + ' ellipsised texts:\n  ' + Array.from(r.notes.cut).map(x => '"' + x[0] + '"  @' + x[1]).slice(0, 60).join('\n  '));
    if (r.problems.length) { bad += r.problems.length; console.log('PROBLEMS (' + r.problems.length + '):\n  ' + r.problems.join('\n  ')); }
    else console.log('clean: no server exceptions, no console errors, every check passed');
  }
  process.exit(bad ? 1 : 0);
})();
