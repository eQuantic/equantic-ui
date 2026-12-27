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

  /**
   * That element as the page has it now. An editor may make it again for a gesture, which is in what the gesture took, and
   * the new one looks as the old did: the same tag and classes, and of those the one that holds the most.
   */
  const lines = () => {
    if (layer.isConnected) return layer;
    const alike = [...host().getElementsByTagName(layer.tagName)].filter((element) => element.className === layer.className);
    if (alike.length === 0) throw new Error('The element the lines were drawn in is gone.');
    layer = alike.reduce((most, element) => (element.children.length > most.children.length ? element : most));
    return layer;
  };

  const text = () => {
    // A line apart from the next, or a space typed at the end of one would be seen in the indent of the other.
    return [...lines().children].map((row) => plain(row.textContent)).join('\n');
  };

  /** The lines drawn: the layer's children no taller than two lines, which leaves out what stands for the lines not built. */
  const rows = (lineHeight) => [...lines().children].map((row) => row.getBoundingClientRect()).filter((at) => at.height > 0 && at.height < 2 * lineHeight);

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

  /** How many letters the opening wrote before the first line, once what it left to do is done. */
  const leading = async (first) => {
    await settle();
    const all = plain(host().textContent);
    let at = all.indexOf(first);
    let written = 0;
    while (at > 0 && all[at - 1] === 'z') { at--; written++; }
    return written;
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
   * Before the keys: each is timed from its own timestamp to the frame that draws its text at least so many times more than
   * it is drawn now. `typed` hands the times out once the keys were sent.
   */
  let typing = null;
  const expect = (keys, times, timeoutMs) => {
    typing = Promise.allSettled(keys.map(async ([key, wanted]) => {
      const press = { key, at: null, trusted: false };
      presses.push(press);
      const least = count(text(), wanted) + times;
      const at = await shown(() => press.at !== null && count(text(), wanted) >= least, `'${wanted}'`, timeoutMs);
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
  // Pressed from here and not by the pointer, so the keyboard stays where it was.
  const click = (id) => {
    const button = document.getElementById(id);
    if (!button) throw new Error(`The page has no '${id}'.`);
    button.click();
  };

  /**
   * Presses one of the page's own buttons and answers how long until the drawn text holds one thing and not another, each a
   * pattern or null.
   */
  const press = async (id, holding, without, timeoutMs) => {
    const holds = holding && new RegExp(holding);
    const lacks = without && new RegExp(without);
    const started = performance.now();
    const at = shown(() => { const now = text(); return (!holds || holds.test(now)) && !lacks?.test(now); },
      `${id}: ${holding ?? ''} and not ${without ?? ''}`, timeoutMs);
    click(id);
    return (await at) - started;
  };

  /** Two frames with nothing asked, so what a gesture left to do is done. */
  const settle = () => new Promise((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => setTimeout(resolve, 0))));

  /** What the page says of its editor, by its own `read`. */
  const read = async () => {
    await settle();
    click('read');
    await settle();
    return document.getElementById('state').textContent;
  };

  /** Follows the frames for a while with no key, as typing does, so what that costs can be taken away. */
  const rest = (ms) => {
    const until = performance.now() + ms;
    return new Promise((resolve) => {
      const stop = watch((now) => { if (now > until) { stop(); resolve(); } });
    });
  };

  // ---- scrolling ----
  /**
   * Records the frames until it is stopped: when each was painted, how many of eight points down the middle of the view had
   * a line drawn over them, and whether the lines moved since the one before.
   */
  const scroll = (lineHeight) => {
    const frames = [];
    let last = null;
    const stop = watch((now) => {
      const box = host().getBoundingClientRect();
      const seen = rows(lineHeight);
      let covered = 0;
      for (let i = 0; i < 8; i++) {
        const y = box.top + box.height / 2 + (i - 3.5) * lineHeight;
        if (seen.some((at) => at.top <= y && y < at.bottom)) covered++;
      }
      const place = seen.length > 0 ? seen[0].top + seen[seen.length - 1].bottom : null;
      frames.push([now, covered, last !== null && place !== last ? 1 : 0]);
      last = place;
    });
    return () => { stop(); return frames; };
  };
  let stopScroll = null;

  /** Resolves once no line has moved for eight frames, so an editor that draws after the scroll is waited for. */
  const still = (timeoutMs) => {
    let last = null;
    let same = 0;
    return shown(() => {
      const now = [...lines().children].map((row) => row.getBoundingClientRect().top + row.textContent).join();
      same = now === last ? same + 1 : 0;
      last = now;
      return same >= 8;
    }, 'the end of the scroll', timeoutMs);
  };

  Object.assign(bb, {
    opening, leading, findLayer, expect, typed, press, read, rest, settle, still,
    click: async (id) => { click(id); await settle(); },
    startScroll: (lineHeight) => { stopScroll = scroll(lineHeight); },
    endScroll: () => stopScroll(),
    /** The lines whole inside the view: how tall one is, how far the first is from the top, and the text of each. */
    view: async () => {
      await settle();
      const box = host().getBoundingClientRect();
      const all = [...lines().children].map((row) => [row.getBoundingClientRect(), plain(row.textContent)])
        .filter(([at]) => at.height > 0 && at.height < 60 && at.top >= box.top - 0.5 && at.bottom <= box.bottom + 0.5)
        .sort((a, b) => a[0].top - b[0].top);
      if (all.length === 0) throw new Error('No line is drawn whole in the view.');
      return { height: all[0][0].height, top: all[0][0].top - box.top, texts: all.map(([, line]) => line) };
    },
  });
})();
