import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { test, expect } from '@playwright/test';

// Firefox too: what Tab stops at is each engine's own answer (#2124).

/**
 * What Tab does with an element (#2124), asked of the browser: the driver of the focus manager and both lowerings read
 * one table of cases (`tab-stops.fixture.json`), and this is what holds the table to being the browser's answer rather
 * than ours. Chromium and Firefox both run it. It asks a page of its own, with nothing of the SDK in it.
 */

interface Tree {
  tag: string;
  attributes: Record<string, string>;
  children?: Tree[];
}

const fixture = join(__dirname, '../../../src/eQuantic.UI.Runtime/src/shared/tab-stops.fixture.json');
const { cases } = JSON.parse(readFileSync(fixture, 'utf8')) as { cases: { name: string; tree: Tree; tab: boolean }[] };

test('each case of the table is what Tab does', async ({ page }) => {
  const answers: Record<string, boolean> = {};
  for (const { name, tree } of cases) {
    await page.setContent('<button id="before">before</button><div id="case"></div><button id="after">after</button>');
    await page.evaluate((written) => {
      const make = ({ tag, attributes, children }: Tree): Element => {
        const element = document.createElement(tag);
        for (const [attribute, value] of Object.entries(attributes)) element.setAttribute(attribute, value);
        if (children) element.append(...children.map(make));
        else if (!['input', 'select', 'textarea'].includes(tag)) element.textContent = 'x';
        return element;
      };
      document.getElementById('case')!.append(make(written));
    }, tree);
    await page.focus('#before');
    await page.keyboard.press('Tab');
    const landed = await page.evaluate(() => ({
      inside: document.getElementById('case')!.contains(document.activeElement),
      past: document.activeElement?.id === 'after',
    }));
    // A Tab that landed on neither says nothing about the case.
    expect(landed.inside || landed.past, `${name}: Tab lands on the case or past it`).toBe(true);
    answers[name] = landed.inside;
  }
  expect(answers).toEqual(Object.fromEntries(cases.map(({ name, tab }) => [name, tab])));
});
