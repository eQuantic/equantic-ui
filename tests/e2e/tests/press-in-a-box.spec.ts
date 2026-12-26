import { expect, test } from '@playwright/test';

/**
 * A press is as tall as what it holds, in the cell a `Positioned` lowers to and in a box (#2763). A button is inline to
 * the browser, so a parent that is a plain block laid it on a line of text: the cell was as tall as that line, and the
 * press stood on its baseline, up to 4px off the edge it was given.
 *
 * jsdom lays nothing out, so this is the browser's own answer, under the page's own stylesheet. The cell is written as
 * both lowerings write it, an absolute box at its edges, and the press carries the class both write on every one.
 */
// Firefox too: where a button stands on a line of text, and how wide it is as a block, is each engine's own answer (#2763).
test('a press stands at the offset its Positioned gives it (#2763)', async ({ page }) => {
  await page.goto('/');
  const off = await page.evaluate(() => {
    const stage = document.createElement('div');
    document.body.append(stage);
    Object.assign(stage.style, { position: 'relative', width: '200px', height: '100px' });

    const contents = {
      'an icon': '<div style="width:16px;height:16px"></div>',
      'a box': '<div style="width:40px;height:40px"></div>',
      'a line of text': '<div style="font-size:13px;line-height:18px">line</div>',
    };
    const wrong: string[] = [];
    const says = (what: string, got: number, wanted: number) => {
      if (Math.abs(got - wanted) > 0.1) wrong.push(`${what}: ${got} and not ${wanted}`);
    };
    for (const [name, content] of Object.entries(contents)) {
      const press = `<button class="eq-press">${content}</button>`;
      for (const across of ['inset-inline-start', 'inset-inline-end']) {
        for (const down of ['top', 'bottom']) {
          stage.innerHTML = `<div style="position:absolute;${down}:10px;${across}:20px">${press}</div>`;
          const held = stage.querySelector('button')!.firstElementChild!.getBoundingClientRect();
          const room = stage.getBoundingClientRect();
          const where = `${name} at ${down} 10, ${across} 20`;
          says(`${where}, down`, down === 'top' ? held.top - room.top : room.bottom - held.bottom, 10);
          says(`${where}, across`, across === 'inset-inline-start' ? held.left - room.left : room.right - held.right, 20);
        }
      }
      stage.innerHTML = `<div class="eq-box">${press}</div>`;
      const box = stage.firstElementChild!.getBoundingClientRect();
      const held = stage.querySelector('button')!.firstElementChild!.getBoundingClientRect();
      says(`the height of a box around ${name}`, box.height, held.height);
      says(`the start of ${name} in a box`, held.left, box.left);
      // It takes no width it was not given: a press in a box is as wide as what it holds, as on Photon.
      const pressed = stage.querySelector('button')!.getBoundingClientRect();
      if (pressed.width > 100) wrong.push(`${name} in a box is ${pressed.width} wide`);
    }
    // Around one control it yields the button and is a span, which hugs the control and stands where the control does.
    const control = '<button class="eq-press"><div style="width:40px;height:40px"></div></button>';
    for (const [where, css, tall] of [['a box', '', 40], ['a cell at the bottom', 'position:absolute;bottom:0', 40]] as const) {
      stage.innerHTML = `<div class="eq-box" style="${css}"><span class="eq-press eq-press-around">${control}</span></div>`;
      says(`the height of ${where} around a press around a control`, stage.firstElementChild!.getBoundingClientRect().height, tall);
      const hugged = stage.querySelector('span')!.getBoundingClientRect();
      says(`the width of a press around a control in ${where}`, hugged.width, 40);
      says(`the height of a press around a control in ${where}`, hugged.height, 40);
    }
    // A control as wide as its parent keeps that width inside a press, which is a block there.
    stage.innerHTML = '<div style="width:200px"><span class="eq-press"><button class="eq-press" style="width:100%">Save</button></span></div>';
    says('the width of a press around a control that fills', stage.querySelector('button')!.getBoundingClientRect().width, 200);
    // One whose content fills takes the room between two edges.
    stage.innerHTML = `<div style="position:absolute;top:0;bottom:0;inset-inline-start:10px;inset-inline-end:10px">
      <button class="eq-press" style="width:100%;height:100%"><div style="width:100%;height:100%"></div></button></div>`;
    const filled = stage.querySelector('button')!.getBoundingClientRect();
    says('the width of a press that fills', filled.width, 180);
    says('the height of a press that fills', filled.height, 100);
    stage.remove();
    return wrong;
  });
  expect(off).toEqual([]);
});
