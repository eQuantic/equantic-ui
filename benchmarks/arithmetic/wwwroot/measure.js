// Measures the page's kernels in this browser. Each cell (a kernel, who wrote it, which arrays it holds) runs in a
// frame of its own, so no cell warms or spoils the code of another. Open /measure.html?engine=<name>: what it
// measured is posted to the server, which writes <name>.json.

const engine = new URLSearchParams(location.search).get('engine') ?? 'browser';
const plan = await (await fetch('/plan.json')).json();
const shell = new DOMParser().parseFromString(await (await fetch('/')).text(), 'text/html');
const imports = shell.querySelector('script[type=importmap]').textContent;

// Inside a frame: `load` answers run(kernel, cars, count, rate).
const loaders = {
  hand: `const load = async () => (await import('${location.origin}/by-hand.js')).run;`,
  eqc: `const load = async () => {
    const module = await import(PAGE);
    const page = new module.KernelsPage();
    return (kernel, cars, count, rate) => page.run(kernel, cars, count, rate);
  };`,
};

// What #1628 would write: the module eqc wrote, with each array of numbers as the typed array of its width.
async function typed(kernel, page) {
  const kind = kernel.endsWith('-float') ? 'Float32Array' : 'Float64Array';
  const seen = new Map();
  let changed = 0;
  const rewrite = async (url) => {
    if (seen.has(url)) return seen.get(url);
    let text = await (await fetch(url)).text();
    // `new Array(n).fill(0)`, which bun writes `[,,].fill(0)` for a small n, and a literal of numbers in a field.
    text = text.replace(/(?:new )?Array\(([^()]*(?:\([^()]*\))?[^()]*)\)\.fill\(0\)/g, (_, size) => { changed++; return `new ${kind}(${size})`; });
    text = text.replace(/\[(,+)\]\.fill\(0\)/g, (_, holes) => { changed++; return `new ${kind}(${holes.length})`; });
    text = text.replace(/=(\[-?[\d.]+(?:,-?[\d.]+)+\])/g, (_, numbers) => { changed++; return `=new ${kind}(${numbers})`; });
    if (text.includes('.fill(0)')) throw new Error('An array of numbers was left as it was: the compiler writes one of them another way now.');
    for (const found of new Set([...text.matchAll(/(["'])(\.\/[^"']+\.js)\1/g)].map((match) => match[2])))
      text = text.replaceAll(found, await rewrite(new URL(found, url).href));
    const made = URL.createObjectURL(new Blob([text], { type: 'text/javascript' }));
    seen.set(url, made);
    return made;
  };
  const made = await rewrite(new URL(page, location.origin).href);
  if (changed === 0) throw new Error('No array of numbers was found to type: the compiler writes them another way now.');
  return { made, changed };
}

function cell(kernel, writer, page) {
  return new Promise((resolve, reject) => {
    const frame = document.createElement('iframe');
    const heard = (event) => {
      if (event.source !== frame.contentWindow) return;
      removeEventListener('message', heard);
      frame.remove();
      event.data.error ? reject(new Error(`${kernel.name} by ${writer}: ${event.data.error}`)) : resolve(event.data);
    };
    addEventListener('message', heard);
    frame.srcdoc = `<script type="importmap">${imports}</script><script type="module">
      const PAGE = ${JSON.stringify(page)};
      try {
        ${loaders[writer]}
        const run = await load(), args = ${JSON.stringify([kernel.runs, kernel.cars, kernel.count, kernel.rate])};
        const until = performance.now() + ${plan.warmMs};
        do run(...args); while (performance.now() < until);
        const times = []; let sum = 0;
        for (let round = 0; round < ${plan.rounds}; round++) {
          // Several runs a round: WebKit's and Firefox's clocks move a whole millisecond at a time.
          const started = performance.now();
          for (let repeat = 0; repeat < ${plan.repeats}; repeat++) sum = run(...args);
          times.push((performance.now() - started) / ${plan.repeats});
        }
        // Asked after the timing, so counting costs it nothing: does the kernel make typed arrays at all?
        let made = 0;
        for (const kind of ['Float64Array', 'Float32Array']) {
          const Real = globalThis[kind];
          globalThis[kind] = class extends Real { constructor(...of) { super(...of); made++; } };
        }
        run(args[0], args[1], 1, args[3]);
        parent.postMessage({ sum, times, made }, '*');
      } catch (error) { parent.postMessage({ error: String(error && error.stack || error) }, '*'); }
    </script>`;
    document.body.append(frame);
  });
}

const log = document.getElementById('log');
const page = [...shell.querySelectorAll('link[rel=modulepreload]')]
  .map((link) => new URL(link.getAttribute('href'), location.origin).href)
  .find((href) => href.includes('/KernelsPage'));

const cells = [];
try {
  if (!page) throw new Error('The shell names no module for KernelsPage.');
  if (document.visibilityState !== 'visible') throw new Error('The page is hidden, and a browser runs a hidden page at a slower pace.');
  for (const kernel of plan.kernels) {
    const rewritten = await typed(kernel.name, page);
    const runs = [['eqc', 'array', page], ['eqc', 'typed', rewritten.made]];
    if (!kernel.name.endsWith('-float')) runs.push(['hand', 'typed', page]);
    for (const [writer, arrays, module] of runs) {
      const measured = await cell(kernel, writer, module);
      if ((measured.made > 0) !== (arrays === 'typed')) throw new Error(`${kernel.name} by ${writer} was to hold ${arrays} arrays and made ${measured.made} typed ones.`);
      cells.push({ kernel: kernel.name, writer, arrays, ...measured });
      log.textContent += `\n${kernel.name} ${writer} ${arrays} ${Math.min(...measured.times).toFixed(2)} ms, sum ${measured.sum}`;
    }
  }
  await fetch(`/measured/${engine}`, { method: 'POST', body: JSON.stringify({ engine: navigator.userAgent, cells }) });
  log.textContent += '\ndone';
} catch (error) {
  await fetch(`/measured/${engine}`, { method: 'POST', body: JSON.stringify({ engine: navigator.userAgent, error: String(error.stack || error), cells }) });
  log.textContent += `\n${error.stack || error}`;
}
