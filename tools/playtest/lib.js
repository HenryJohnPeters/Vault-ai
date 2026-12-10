// Shared helpers for AREA 69 playtests against the headless preview host (dotnet/Area69.Preview).
// Everything is driven the way a player would: real pointer clicks on elements found by data-id.
'use strict';
const { chromium } = require('playwright');
const fs = require('fs');
const path = require('path');

const ROOT = path.resolve(__dirname, '..', '..');
const SHOTS = path.join(ROOT, 'dotnet', 'out', 'shots');

async function open(opts) {
  opts = opts || {};
  const url = opts.url || process.env.A69_URL || 'http://127.0.0.1:5069';
  const width = opts.width || 1280, height = opts.height || 720;
  fs.mkdirSync(SHOTS, { recursive: true });
  const browser = await chromium.launch();
  const context = await browser.newContext({ viewport: { width, height }, deviceScaleFactor: opts.dpr || 1 });
  const page = await context.newPage();
  const problems = [];
  page.on('console', m => { if (m.type() === 'error') problems.push('console: ' + m.text()); });
  page.on('pageerror', e => problems.push('pageerror: ' + e.message));

  const t = {
    browser, page, problems, url, width, height, shots: [],
    async api(p, method) {
      const r = await page.request.fetch(url + p, { method: method || 'POST' });
      const text = await r.text();
      if (r.status() >= 500) problems.push('server ' + r.status() + ' on ' + p + ': ' + text.split('\n')[0]);
      try { return JSON.parse(text); } catch (e) { return text; }
    },
    state() { return t.api('/api/state', 'GET'); },
    log() { return t.api('/api/log', 'GET'); },
    tree() { return t.api('/api/tree', 'GET'); },
    // Wait until the page has caught up with the server (no request in flight, one more poll done).
    async settle(ms) {
      await page.waitForFunction(() => window.__a69 && window.__a69.pending() === 0);
      await page.evaluate(() => window.__a69.post('/api/frame?v={v}'));
      if (ms) await page.waitForTimeout(ms);
      const banner = await page.evaluate(() => { const e = document.getElementById('err'); return e && e.style.display === 'block' ? e.textContent : ''; });
      if (banner) { problems.push('server exception: ' + banner.split('\n').slice(0, 3).join(' | ')); await page.evaluate(() => { document.getElementById('err').style.display = 'none'; }); }
    },
    sel(id) { return '[data-id="' + id + '"]'; },
    async has(id) { await t.settle(); return (await page.locator(t.sel(id)).count()) > 0; },
    async enabled(id) { await t.settle(); const l = page.locator(t.sel(id)); return (await l.count()) > 0 && !(await l.first().evaluate(e => e.classList.contains('off'))); },
    async text(id) { await t.settle(); const l = page.locator(t.sel(id)); return (await l.count()) > 0 ? (await l.first().innerText()) : null; },
    // A real click, so hit-testing, overlays and scroll position all have to be right.
    async click(id, o) {
      await t.settle();
      const l = page.locator(t.sel(id)).first();
      try {
        await l.click({ timeout: (o && o.timeout) || 4000 });
      } catch (e) {
        const s = await t.state();
        throw new Error('could not click "' + id + '" (screen ' + s.screen + ', modal "' + s.modal + '", tutorial ' + s.tutorial + '): ' + e.message.split('\n')[0]);
      }
      await t.settle();
    },
    // Things that leave by themselves (DAVE's bubble, toasts) may be gone by the time the pointer arrives: that is fine.
    async clickIf(id) {
      if (!(await t.has(id))) return false;
      try { await t.click(id, { timeout: 1500 }); return true; }
      catch (e) { if (await t.has(id)) throw e; return false; }
    },
    async type(id, value) {
      await t.settle();
      const l = page.locator(t.sel(id)).first();
      await l.click();
      await l.fill(value);
      await t.settle();
    },
    async skip(seconds, away) { await t.api('/api/skip?seconds=' + seconds + (away ? '&away=1' : '')); await t.settle(); },
    async give(res, n) { await t.api('/api/give?res=' + res + '&n=' + n); await t.settle(); },
    async cheat(q) { await t.api('/api/cheat?' + q); await t.settle(); },
    async back() { await page.keyboard.press('Escape'); await t.settle(); },
    // Close whatever is on top (DAVE bubble, toasts, modals) without failing if nothing is.
    async calm() {
      for (let i = 0; i < 12; i++) {
        const s = await t.state();
        if (s.dave && await t.clickIf('dave.bubble')) continue;
        if (s.modals > 0) { await t.back(); continue; }
        break;
      }
    },
    async shot(name, settleMs) {
      await t.settle(settleMs === undefined ? 350 : settleMs);
      const file = path.join(SHOTS, name + '-' + width + '.png');
      await page.screenshot({ path: file });
      t.shots.push(file);
      return file;
    },
    async finish() {
      const log = await t.log();
      for (const e of (log.errors || [])) problems.push('server exception: ' + e.split('\n')[0]);
      for (const e of (log.artErrors || [])) problems.push('art exception: ' + e);
      await browser.close();
      return problems;
    },
  };
  await page.goto(url + '/');
  await page.waitForFunction(() => window.__a69 && window.__a69.version() >= 0);
  await page.evaluate(() => document.fonts.ready);
  await t.settle(200);
  return t;
}

module.exports = { open, ROOT, SHOTS };
