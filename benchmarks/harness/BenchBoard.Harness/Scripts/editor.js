// What the harness watches an editor's page with. It is the same for the three and does not know which one it is in: it
// reads the text the page drew inside #editor and when, and never asks an editor anything. Installed before the page's own
// scripts run.
//
// A frame is timed in the message that its first animation callback posts, which the browser handles after it painted that
// frame. A key pressed between the two belongs to the next frame.
(() => {
  const bb = (window.__bbEditor = { firstLine: null, firstKey: null });
  const channel = new MessageChannel();
  const host = () => document.getElementById('editor');
  // Monaco draws a space as a no-break one.
  const plain = (text) => text.replace(/\u00a0/g, ' ');

  /** The drawn text nodes of the editor that hold any of the texts: on the page, inside the editor's box and not hidden. */
  const drawn = (texts) => {
    const root = host();
    if (!root) return [];
    const box = root.getBoundingClientRect();
    const found = [];
    // By element, since a line is many text nodes: the deepest element whose own text is the line.
    const walk = (element) => {
      const text = plain(element.textContent);
      if (!texts.some((wanted) => text.includes(wanted))) return;
      const before = found.length;
      for (const child of element.children) walk(child);
      if (found.length > before) return;
      const at = element.getBoundingClientRect();
      const inside = at.width > 8 && at.height > 4 && at.bottom > box.top && at.top < box.bottom && at.right > box.left && at.left < box.right;
      if (inside && element.checkVisibility({ opacityProperty: true, visibilityProperty: true })) found.push(element);
    };
    walk(root);
    return found;
  };

  let layer = null;

  /** The element whose children are the lines, from two lines that are drawn now. */
  const findLayer = (one, other) => {
    const first = drawn([one])[0];
    const second = drawn([other]).find((element) => element !== first);
    if (!first || !second) throw new Error(`The editor does not draw both '${one}' and '${other}'.`);
    let common = first;
    while (!common.contains(second)) common = common.parentElement;
    layer = common;
  };

  const text = () => {
    if (!layer?.isConnected) throw new Error('The element the lines were drawn in is gone.');
    return plain(layer.textContent);
  };

  /** The lines drawn: the layer's children no taller than two lines, which leaves out what stands for the lines not built. */
  const rows = (lineHeight) => [...layer.children].map((row) => row.getBoundingClientRect()).filter((at) => at.height > 0 && at.height < 2 * lineHeight);

  // ---- frames ----
  let frame = 0;
  let skipped = -1; // the frame being painted when the last key went down
  let painting = false;
  const watchers = new Set();

  channel.port1.onmessage = (event) => {
    painting = false;
    if (event.data === skipped) return;
    const now = performance.now();
    for (const watcher of [...watchers]) watcher(now);
  };
  const tick = () => {
    if (watchers.size === 0) return;
    frame++;
    painting = true;
    channel.port2.postMessage(frame);
    requestAnimationFrame(tick);
  };
  /** Calls it after each painted frame, until what this answers is called. */
  const watch = (each) => {
    if (watchers.size === 0) requestAnimationFrame(tick);
    watchers.add(each);
    return () => watchers.delete(each);
  };

  /** Resolves with the time of the first painted frame in which the test holds. */
  const shown = (test, what, timeoutMs) => new Promise((resolve, reject) => {
    const until = performance.now() + timeoutMs;
    const stop = watch((now) => {
      let holds;
      try { holds = test(); } catch (error) { stop(); reject(error); return; }
      if (holds) { stop(); resolve(now); }
      else if (now > until) { stop(); reject(new Error(`${what} was not shown in ${timeoutMs} ms`)); }
    });
  });

  // ---- opening ----
  /** Watches for the first line, then for the first key that writes before it. */
  const opening = (first) => {
    const stop = watch((now) => {
      const root = host();
      if (!root) return;
      const all = plain(root.textContent);
      if (bb.firstLine === null && all.includes(first) && drawn([first]).length > 0) bb.firstLine = now;
      if (bb.firstLine !== null && all.includes('z' + first) && drawn(['z' + first]).length > 0) { bb.firstKey = now; stop(); }
    });
  };

  // ---- typing ----
  const presses = []; // the keys to come, in order
  addEventListener('keydown', (event) => {
    if (painting) skipped = frame;
    if (presses.length > 0 && presses[0].key === event.key) {
      const press = presses.shift();
      press.trusted = event.isTrusted;
      press.at = event.timeStamp;
    }
  }, { capture: true });

  const count = (all, wanted) => {
    let found = 0;
    for (let from = all.indexOf(wanted); from >= 0; from = all.indexOf(wanted, from + wanted.length)) found++;
    return found;
  };

  /**
   * Before the keys: each is timed from its own timestamp to the frame that draws its text at least so many times. Answers
   * a promise of the times, which `typed` hands out once the keys were sent.
   */
  let typing = null;
  const expect = (keys, times, timeoutMs) => {
    typing = Promise.allSettled(keys.map(async ([key, wanted]) => {
      const press = { key, at: null, trusted: false };
      presses.push(press);
      const at = await shown(() => press.at !== null && count(text(), wanted) >= times, `'${wanted}'`, timeoutMs);
      if (!press.trusted) throw new Error('A key was not the browser\u2019s own.');
      return at - press.at;
    }));
  };
  const typed = async () => {
    const all = await typing;
    presses.length = 0;
    const failed = all.find((press) => press.status === 'rejected');
    if (failed) throw failed.reason;
    return all.map((press) => press.value);
  };

  // ---- gestures ----
  /** Presses one of the page's own buttons and answers how long until the drawn text holds one thing and not another. */
  const press = async (id, holding, without, timeoutMs) => {
    const button = document.getElementById(id);
    if (!button) throw new Error(`The page has no '${id}'.`);
    const lacks = without ? new RegExp(`\\b${without}\\b`) : null;
    const started = performance.now();
    const at = shown(() => { const now = text(); return now.includes(holding) && !lacks?.test(now); }, `'${holding}' after ${id}`, timeoutMs);
    button.click();
    return (await at) - started;
  };

  // ---- scrolling ----
  /**
   * Records the frames until it is stopped: when each was painted, and whether every one of eight points down the middle of
   * the view had a line drawn over it.
   */
  const scroll = (lineHeight) => {
    const frames = [];
    const stop = watch((now) => {
      const box = host().getBoundingClientRect();
      const lines = layer.isConnected ? rows(lineHeight) : [];
      let covered = 0;
      for (let i = 0; i < 8; i++) {
        const y = box.top + box.height / 2 + (i - 3.5) * lineHeight;
        if (lines.some((at) => at.top <= y && y < at.bottom)) covered++;
      }
      frames.push([now, covered]);
    });
    return () => { stop(); return frames; };
  };
  let stopScroll = null;

  Object.assign(bb, {
    opening, findLayer, expect, typed, press,
    startScroll: (lineHeight) => { stopScroll = scroll(lineHeight); },
    endScroll: () => stopScroll(),
    /** Two frames with nothing asked, so what a gesture left to do is done. */
    settle: () => new Promise((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => setTimeout(resolve, 0)))),
    /** The lines whole inside the view: how many, how tall, and the text of the first. */
    view: () => {
      const box = host().getBoundingClientRect();
      const all = [...layer.children].map((row) => [row.getBoundingClientRect(), plain(row.textContent)])
        .filter(([at]) => at.height > 0 && at.height < 60 && at.top >= box.top - 0.5 && at.bottom <= box.bottom + 0.5)
        .sort((a, b) => a[0].top - b[0].top);
      return { lines: all.length, height: all.length ? all[0][0].height : 0, first: all.length ? all[0][1] : '' };
    },
  });
})();
