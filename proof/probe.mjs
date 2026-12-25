import { chromium } from '@playwright/test';
const said = (text) => [...new Set(text.match(/(LibraryPrivate|LibraryProtected|LibraryProperty|OwnPrivate|PageOnLibraryPrivate): \w+/g) ?? [])].join(' | ');
const browser = await chromium.launch();
for (const path of ['/probe', '/probe-page']) {
  const html = await (await fetch('http://localhost:5300' + path)).text();
  console.log('== served', path, said(html.replace(/<!--.*?-->/g, '')));
  console.log('== state', path, (html.match(/__INITIAL_STATE__\s*=\s*(.{0,900})/) ?? [])[1] ?? html.match(/.{0,40}LOADED.{0,60}/g));
  const page = await browser.newPage();
  page.on('console', (m) => console.log('   console', m.type(), m.text().slice(0, 200)));
  page.on('pageerror', (e) => console.log('   pageerror', String(e).slice(0, 200)));
  await page.goto('http://localhost:5300' + path);
  await page.waitForFunction(() => '__EQ_HYDRATION__' in window, null, { timeout: 15000 }).catch((e) => console.log('   never hydrated'));
  await page.waitForTimeout(500);
  console.log('== hydrated', path, said(await page.evaluate(() => document.body.innerText)));
  if (path === '/probe') { await page.getByRole('button', { name: 'Taps 0' }).click(); await page.waitForTimeout(300); console.log('== after a tap', said(await page.evaluate(() => document.body.innerText))); }
}
await browser.close();
