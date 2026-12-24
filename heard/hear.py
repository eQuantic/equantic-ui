"""What a screen reader says while the dashboard sample's sheet is moved in, for each way the move could be announced (#1444).

The sample is served on 5200, and the same sample without the change on 5201. This script stands before them on 5300 and 5301,
adding one script to the page that turns the announcement into the shape named in the address: "now" leaves the page as it is,
and "marked" ends what the status is given with "from status", which tells it from the same words read from the field, and
"empty-field" keeps the field's text out of the page, so the status alone speaks (#2842). The rest point the field at an element that holds the cell, with the status silent (POINTED). The keys are the system's own, so the reader sees them as a person's."""
import http.client, json, os, pathlib, re, shutil, subprocess, sys, tempfile, threading, time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

WINDOWS = sys.platform == "win32"
OUT = pathlib.Path("heard"); OUT.mkdir(exist_ok=True)
REHEARSAL = "--rehearse" in sys.argv
events = []

PAGE = """
<script>(() => {
  const asked = new URLSearchParams(location.search), shape = asked.get('shape');
  if (!shape) return;
  const status = () => document.querySelector('.eq-sheet-surface > .eq-announcement');
  const log = text => fetch('/__log', { method: 'POST', body: text });
  let moved = null;
  // Each says a move by pointing the field at an element that holds the cell: the field's role, what it points into, and how.
  const row = id => '<div role="row"><div role="gridcell" id="' + id + '"></div></div>', option = id => '<div role="option" id="' + id + '"></div>';
  const cell = id => '<div role="row"><div role="gridcell" aria-selected="true" id="' + id + '"></div></div>', image = id => '<div role="img" id="' + id + '"></div>';
  const placed = id => '<div role="row" aria-rowindex="1"><div role="gridcell" aria-colindex="1" id="' + id + '"></div></div>';
  const unsized = id => '<div role="option" aria-setsize="-1" id="' + id + '"></div>';
  const POINTED = {
    'field-to-grid': { list: 'grid', item: row }, 'field-to-options': { list: 'listbox', item: option },
    'combobox-to-grid': { role: 'combobox', list: 'grid', item: row }, 'field-to-selected-cell': { list: 'grid', item: cell },
    'field-to-group': { list: 'group', item: image },
    // The third round: the cell's own place, one place for both cells, or none, and the field holds the entry while it is typed.
    'placed-grid': { list: 'grid', item: placed, place: true, holds: true }, 'still-grid': { list: 'grid', item: placed, holds: true },
    'unsized-options': { list: 'listbox', item: unsized, holds: true },
    // The fourth round: Chrome counts a row on from the one before it when its index is not greater, so a grid holds one row at
    // rest, made for each move, or the last two in the sheet's own order.
    'replaced-grid': { list: 'grid', item: () => '', place: true, holds: true, made: true }, 'sorted-grid': { list: 'grid', item: () => '', place: true, holds: true, made: true, two: true },
    // The fifth round: the cell before is kept beside the new one until the next move, each at its own place, two cells of
    // one row in one row, so no row is counted wrong and the cell a reader stands on never leaves the page as it moves.
    'kept-cells': { list: 'grid', item: () => '', holds: true, kept: true },
  };
  // The sixth round: no copy of the cell. The field points at the sheet's own current cell, in its own grid, and the status
  // speaks only what no cell says, a range of more than one. "named" gives that cell the words the status had.
  for (const own of ['own-cell', 'own-cell-named', 'own-cell-placed', 'own-cell-placed-plain']) POINTED[own] = { list: 'grid', item: () => '', holds: true, own: true, named: own.endsWith('named'), placed: own.includes('placed'), plain: own.endsWith('plain') };
  const pointed = POINTED[shape];
  if (pointed) setTimeout(() => {
    const surface = document.querySelector('.eq-sheet-surface'), door = surface.querySelector('textarea'), cells = document.createElement('div');
    cells.id = 'heard-cells'; cells.style.cssText = 'position:absolute;width:1px;height:1px;overflow:hidden;clip-path:inset(50%);white-space:nowrap';
    cells.setAttribute('role', pointed.list); cells.innerHTML = pointed.item('heard-0') + pointed.item('heard-1');
    if (!pointed.own) surface.append(cells);
    if (pointed.role) { door.setAttribute('role', pointed.role); door.setAttribute('aria-expanded', 'true'); door.setAttribute('aria-haspopup', pointed.list); }
    door.setAttribute('aria-controls', 'heard-cells');
    let at = 0, typed = '';
    const text = Object.getOwnPropertyDescriptor(HTMLTextAreaElement.prototype, 'value');
    if (pointed.holds) Object.defineProperty(HTMLTextAreaElement.prototype, 'value', { ...text, set(words) { text.set.call(this, this === door && typed ? typed : words); } });
    moved = words => {
      typed = '';
      if (pointed.own) {
        const cell = surface.querySelector('[role=gridcell][aria-current=true]'), grid = surface.querySelector('[role=grid]');
        if (!cell || !grid) { log('no current cell for ' + words); return; }
        if (pointed.named) { for (const old of surface.querySelectorAll('[data-heard]')) if (old !== cell) { old.removeAttribute('aria-label'); old.removeAttribute('data-heard'); } cell.setAttribute('aria-label', words); cell.setAttribute('data-heard', ''); }
        // Its place as the sheet writes it, "2" and "B", where the grid's own count has the headers in it; and "plain" without the mark of the current cell, which a reader says every time.
        const [, letters, line] = /^([A-Z]+)([0-9]+)/.exec(words) || [];
        if (pointed.placed && letters) { cell.setAttribute('aria-rowindextext', line); cell.setAttribute('aria-colindextext', letters); }
        if (pointed.plain) cell.removeAttribute('aria-current');
        grid.id = grid.id || 'heard-grid'; door.setAttribute('aria-controls', grid.id); door.setAttribute('aria-activedescendant', cell.id);
        log('pointed at ' + cell.id + ' ' + cell.getAttribute('data-eq-cell') + ' ' + JSON.stringify(cell.textContent) + ' row ' + (surface.querySelector('[role=row][aria-owns~="' + cell.id + '"]') || document.body).getAttribute('aria-rowindex')); return;
      }
      if (pointed.kept) {
        const [, letters, line] = /^([A-Z]+)([0-9]+)/.exec(words) || [, 'A', '1'];
        const column = [...letters].reduce((sum, letter) => sum * 26 + letter.charCodeAt(0) - 64, 0), before = cells.lastMade;
        for (const old of [...cells.querySelectorAll('[role=gridcell]')]) if (old !== before) { const row = old.parentElement; old.remove(); if (!row.children.length) row.remove(); }
        const made = document.createElement('div');
        made.setAttribute('role', 'gridcell'); made.id = 'heard-' + (++at); made.setAttribute('aria-colindex', column); made.textContent = words;
        let row = [...cells.children].find(one => one.getAttribute('aria-rowindex') === line);
        if (!row) {
          row = document.createElement('div'); row.setAttribute('role', 'row'); row.setAttribute('aria-rowindex', line);
          cells.insertBefore(row, [...cells.children].find(one => Number(one.getAttribute('aria-rowindex')) > Number(line)) || null);
        }
        row.insertBefore(made, [...row.children].find(one => Number(one.getAttribute('aria-colindex')) >= column) || null);
        cells.lastMade = made;
        door.setAttribute('aria-activedescendant', made.id); log('pointed at ' + words + ' of ' + cells.innerHTML.replace(/<div role="row"/g, '\\n<row').length); return;
      }
      if (pointed.made) {
        const before = cells.lastMade, holder = document.createElement('div');
        holder.innerHTML = placed('heard-' + (++at));
        const row = holder.firstChild;
        if (!pointed.two) cells.replaceChildren(row);
        else {
          for (const old of [...cells.children]) if (old !== before) old.remove();
          const line = said => Number((/^[A-Z]+([0-9]+)/.exec(said) || [])[1] || 0);
          if (before && line(words) < line(before.textContent)) cells.insertBefore(row, before); else cells.append(row);
        }
        cells.lastMade = row;
      } else at = 1 - at;
      const to = document.getElementById('heard-' + at);
      const [, letters, line] = /^([A-Z]+)([0-9]+)/.exec(words) || [];
      if (pointed.place && letters) {
        to.parentElement.setAttribute('aria-rowindex', line);
        to.setAttribute('aria-colindex', String([...letters].reduce((sum, letter) => sum * 26 + letter.charCodeAt(0) - 64, 0)));
      }
      if (pointed.list === 'group') to.setAttribute('aria-label', words); else to.textContent = words;
      door.setAttribute('aria-activedescendant', 'heard-' + at); log('pointed at ' + words);
    };
    // An entry is typed into the field itself, so while one is open the field points at nothing.
    door.addEventListener('beforeinput', event => {
      if (!pointed.holds) { door.removeAttribute('aria-activedescendant'); return; }
      if (!event.data) return;
      typed += event.data;
      // After the sheet's own reading of this render is written (readAfterRender, 48 ms), so the field already holds the entry.
      setTimeout(() => { text.set.call(door, typed); door.setSelectionRange(typed.length, typed.length); door.removeAttribute('aria-activedescendant'); }, 80);
    }, true);
    moved(door.value);
  }, 3900);
  if (shape === 'application') setTimeout(() => document.querySelector('.eq-sheet-surface > textarea').setAttribute('role', 'application'), 3900);
  if (shape === 'marked' || pointed) {
    const mark = (node, words) => {
      const host = node.nodeType === 1 ? node : node.parentElement;
      if (!words || !host || !host.classList.contains('eq-announcement')) return words;
      if (shape === 'marked') return words + ' from status';
      if (moved) moved(words);
      return pointed && pointed.own && /^[A-Z]+[0-9]+:/.test(words) ? words : '';
    };
    for (const [owner, name] of [[Node.prototype, 'nodeValue'], [Node.prototype, 'textContent'], [CharacterData.prototype, 'data']]) {
      const own = Object.getOwnPropertyDescriptor(owner, name);
      Object.defineProperty(owner, name, { ...own, set(words) { own.set.call(this, mark(this, words)); } });
    }
  }
  if (shape === 'empty-field') {
    const own = Object.getOwnPropertyDescriptor(HTMLTextAreaElement.prototype, 'value');
    Object.defineProperty(HTMLTextAreaElement.prototype, 'value', { ...own, set(words) { own.set.call(this, this.closest('.eq-sheet-surface') ? '' : words); } });
  }
  setTimeout(() => {
    const door = document.querySelector('.eq-sheet-surface > textarea');
    if (!door || !status()) { log('missing door ' + !!door + ' status ' + !!status()); return; }
    if (shape === 'empty-field') door.value = '';
    document.addEventListener('keydown', event => setTimeout(() =>
      log('key ' + event.key + ' door=' + JSON.stringify(door.value) + ' status=' + JSON.stringify(status().textContent)
        + ' focus=' + (document.activeElement === door)), 60), true);
    document.addEventListener('keydown', event => setTimeout(() =>
      log('later ' + event.key + ' status=' + JSON.stringify(status().textContent)), 1200), true);
    setTimeout(() => { door.focus(); log('ready ' + shape + ' ' + navigator.userAgent);
      if (asked.has('press')) door.dispatchEvent(new KeyboardEvent('keydown', { key: 'ArrowDown', code: 'ArrowDown', bubbles: true, cancelable: true })); }, 1500);
  }, 4000);
})();</script>
"""

# Where the region a carry speaks through may stand (Sortable, DropZone): made as it speaks its first words, in the page
# from the start, and behind or inside a modal dialog. Enter on the button says one step.
REGIONS = ["made-as-it-speaks", "in-the-page", "behind-a-dialog", "inside-the-dialog"]
SAID_PAGE = """<!doctype html><html lang="en"><head><meta charset="utf-8"><title>Steps</title></head><body>
<main><h1>The page behind</h1><p>Some words of the page.</p><button id="outside">Card</button></main>
<div id="dialog" role="dialog" aria-modal="true" aria-label="Board" tabindex="-1" hidden><button id="inside">Card</button></div>
<script>(() => {
  const shape = new URLSearchParams(location.search).get('shape');
  const log = text => fetch('/__log', { method: 'POST', body: text });
  const dialog = document.getElementById('dialog'), modal = shape.endsWith('dialog');
  dialog.hidden = !modal;
  const button = document.getElementById(modal ? 'inside' : 'outside');
  let region = null, clear = 0, step = 0;
  const make = () => {
    region = document.createElement('div');
    region.setAttribute('role', 'status'); region.setAttribute('aria-live', 'polite'); region.setAttribute('aria-atomic', 'true');
    region.style.cssText = 'position:absolute;width:1px;height:1px;overflow:hidden;clip-path:inset(50%);white-space:nowrap';
    (shape === 'inside-the-dialog' ? dialog : document.body).appendChild(region);
  };
  if (shape !== 'made-as-it-speaks') make();
  button.addEventListener('click', () => {
    if (!region) make();
    region.textContent = 'Moved to place ' + (++step) + ' of 4';
    clearTimeout(clear); clear = setTimeout(() => { region.textContent = ''; }, 500);
    log('said ' + region.textContent + ' focus=' + (document.activeElement === button));
  });
  setTimeout(() => { button.focus(); log('ready ' + shape + ' ' + navigator.userAgent); }, 2500);
})();</script></body></html>"""

BOARD_PAGE = """
<script>(() => {
  const asked = new URLSearchParams(location.search), shape = asked.get('shape');
  if (!shape) return;
  const log = text => fetch('/__log', { method: 'POST', body: text });
  const heard = () => { const all = [...document.querySelectorAll('[data-eq-sort-announcer]')].map(r => (r.parentElement === document.body ? 'body' : 'dialog') + '=' + r.textContent); return JSON.stringify(all.join(' | ')); };
  setTimeout(() => {
    const card = document.querySelector('[data-eq-sort-item="c1"]');
    if (!card) { log('missing card'); return; }
    const stop = card.matches('[tabindex], button, a') ? card : card.querySelector('[tabindex], button, a');
    if (shape === 'dialog') {
      let page = card.closest('[data-eq-sort]'); while (page.parentElement && page.querySelectorAll('[data-eq-sort]').length < 3) page = page.parentElement;
      page.setAttribute('role', 'dialog'); page.setAttribute('aria-modal', 'true'); page.setAttribute('aria-label', 'Board');
    }
    document.addEventListener('keydown', event => { const at = event.key; setTimeout(() => log('key ' + at + ' region=' + heard() + ' on=' + JSON.stringify(document.activeElement.textContent.slice(0, 30))), 60); }, true);
    log('before the focus region=' + heard());
    setTimeout(() => { stop.focus(); log('ready ' + shape + ' region=' + heard() + ' ' + navigator.userAgent);
      if (asked.has('press')) stop.dispatchEvent(new KeyboardEvent('keydown', { key: ' ', code: 'Space', bubbles: true, cancelable: true })); }, 1500);
  }, 4000);
})();</script>
"""

class Proxy(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"
    def log_message(self, *args): pass
    def answer(self):
        length = int(self.headers.get("Content-Length") or 0)
        body = self.rfile.read(length) if length else None
        if self.path == "/__log":
            events.append((time.time(), body.decode("utf-8", "replace")))
            self.send_response(204); self.send_header("Content-Length", "0"); self.end_headers(); return
        if self.path.startswith("/__said"):
            data = SAID_PAGE.encode()
            self.send_response(200); self.send_header("Content-Type", "text/html; charset=utf-8"); self.send_header("Content-Length", str(len(data))); self.end_headers(); self.wfile.write(data); return
        upstream = http.client.HTTPConnection("127.0.0.1", self.server.server_port - 100, timeout=60)
        headers = {k: v for k, v in self.headers.items() if k.lower() not in ("host", "accept-encoding", "connection")}
        headers["Host"] = f"localhost:{self.server.server_port}"
        try:
            upstream.request(self.command, self.path, body, headers)
            reply = upstream.getresponse(); data = reply.read()
        except OSError as error:
            data = str(error).encode(); self.send_response(502); self.send_header("Content-Length", str(len(data))); self.end_headers(); self.wfile.write(data); return
        if "text/html" in (reply.getheader("Content-Type") or ""):
            data = data.replace(b"</body>", (BOARD_PAGE if self.path.startswith("/board") else PAGE).encode() + b"</body>")
        self.send_response(reply.status)
        for key, value in reply.getheaders():
            if key.lower() not in ("content-length", "transfer-encoding", "connection", "content-security-policy"): self.send_header(key, value)
        self.send_header("Content-Length", str(len(data))); self.end_headers()
        if self.command != "HEAD": self.wfile.write(data)
    do_GET = do_POST = do_HEAD = answer

def wait_for(words, seconds):
    until = time.time() + seconds
    while time.time() < until:
        for at, text in list(events):
            if text.startswith(words): return text
        time.sleep(0.1)
    return None

if WINDOWS:
    import ctypes
    user32 = ctypes.windll.user32
    CODES = {"down": (0x28, 0x50, 1), "up": (0x26, 0x48, 1), "right": (0x27, 0x4D, 1), "left": (0x25, 0x4B, 1), "enter": (0x0D, 0x1C, 0), "5": (0x35, 0x06, 0), "shift": (0x10, 0x2A, 0)}
    def stroke(name, up): code, scan, extended = CODES[name]; user32.keybd_event(code, scan, (1 if extended else 0) | (2 if up else 0), 0)
    def press(name, shift=False):
        if shift: stroke("shift", False)
        stroke(name, False); time.sleep(0.03); stroke(name, True)
        if shift: stroke("shift", True)
    NVDA_LOG = pathlib.Path(r"C:\nvda.log")
    def said_since(mark):
        text = NVDA_LOG.read_text("utf-8", "replace")
        part = text[mark:]
        return re.findall(r"^(?:Speaking (\[.*\])|Input: (.*))$", part, re.M), len(text)
    def mark_now(): return len(NVDA_LOG.read_text("utf-8", "replace"))
    def found(paths): return next((p for p in paths if os.path.exists(p)), None)
    BROWSERS = {
        "chrome": found([r"C:\Program Files\Google\Chrome\Application\chrome.exe"]),
        "firefox": found([r"C:\Program Files\Mozilla Firefox\firefox.exe"]),
    }
    def open_browser(name, url):
        profile = tempfile.mkdtemp()
        if name == "chrome":
            return subprocess.Popen([BROWSERS[name], f"--user-data-dir={profile}", "--no-first-run", "--no-default-browser-check", "--start-maximized", url])
        pathlib.Path(profile, "user.js").write_text("\n".join(f"user_pref({json.dumps(k)}, {json.dumps(v)});" for k, v in {
            "browser.aboutwelcome.enabled": False, "browser.startup.homepage_override.mstone": "ignore", "browser.shell.checkDefaultBrowser": False,
            "datareporting.policy.dataSubmissionEnabled": False, "termsofuse.bypassNotification": True, "browser.sessionstore.resume_from_crash": False,
            "startup.homepage_welcome_url": "", "trailhead.firstrun.didSeeAboutWelcome": True, "browser.preonboarding.enabled": False}.items()))
        return subprocess.Popen([BROWSERS[name], "-no-remote", "-profile", profile, url])
    def close_browser(name, process): subprocess.run(["taskkill", "/T", "/F", "/IM", os.path.basename(BROWSERS[name])], capture_output=True)
    def front():
        handle = user32.GetForegroundWindow(); text = ctypes.create_unicode_buffer(200); user32.GetWindowTextW(handle, text, 200); return text.value
    def picture(name):
        subprocess.run(["powershell", "-NoProfile", "-Command", "Add-Type -AssemblyName System.Windows.Forms,System.Drawing; $b=[System.Windows.Forms.Screen]::PrimaryScreen.Bounds; $m=New-Object System.Drawing.Bitmap $b.Width,$b.Height; [System.Drawing.Graphics]::FromImage($m).CopyFromScreen(0,0,0,0,$m.Size); $m.Save($env:SHOT)"], env={**os.environ, "SHOT": str((OUT / name).resolve())}, capture_output=True)
else:
    CODES = {"down": 125, "up": 126, "right": 124, "left": 123, "enter": 36, "5": 23, "space": 49}
    def run(*command, limit=15):
        """A command with a limit of its own: one that waited for ever took the whole job with it."""
        try: return subprocess.run(command, capture_output=True, text=True, timeout=limit)
        except subprocess.TimeoutExpired: print("NO ANSWER in", limit, "s:", " ".join(command)[:140], flush=True); return subprocess.CompletedProcess(command, 1, "", "no answer")
    def script(text): return run("osascript", "-e", text)
    def press(name, shift=False):
        done = script(f'tell application "System Events" to key code {CODES[name]}' + (" using shift down" if shift else ""))
        if done.returncode: print("KEY REFUSED", done.stderr.strip(), flush=True)
    START = """ObjC.bindFunction('dlopen', ['void *', ['char *', 'int']]);
$.dlopen('/usr/lib/libScreenReader.dylib', 1);
ObjC.bindFunction('_ScreenReaderStart', ['void', ['int']]);
$._ScreenReaderStart(0);"""
    def start_reader():
        """Starts VoiceOver as Command-F5 does, and waits until it answers."""
        for attempt in range(3):
            subprocess.run(["osascript", "-l", "JavaScript", "-e", START], capture_output=True)
            until = time.time() + 45
            while time.time() < until:
                if subprocess.run(["pgrep", "-x", "VoiceOver"], capture_output=True).returncode == 0:
                    asked = subprocess.run(["osascript", "-e", 'with timeout of 2 seconds\ntell application "VoiceOver" to return enabled of caption window\nend timeout'], capture_output=True, text=True)
                    if asked.returncode == 0: print("VoiceOver answers", asked.stdout.strip(), flush=True); return True
                    refusal = asked.stderr.strip()
                time.sleep(1)
            print("VoiceOver does not answer yet", locals().get("refusal"), flush=True)
        return False
    phrases = []
    def listen():
        reader = subprocess.Popen(["osascript", "-l", "JavaScript", "-e",
            "const vo = Application('VoiceOver'); let last = ''; while (true) { let p = ''; try { p = vo.lastPhrase.content(); } catch (e) { p = 'ERROR ' + e; } if (p !== last) { last = p; console.log(p); } delay(0.03); }"],
            stderr=subprocess.PIPE, text=True)
        for line in reader.stderr: phrases.append((time.time(), line.strip()))
    def mark_now(): return len(phrases)
    def said_since(mark): return [(text, "") for _, text in phrases[mark:]], len(phrases)
    CHROME = "/Applications/Google Chrome.app/Contents/MacOS/Google Chrome"
    BROWSERS = {"chrome": "Google Chrome" if os.path.exists(CHROME) else None, "safari": "Safari"}
    def open_browser(name, url):
        process = None
        if name == "safari": run("open", "-a", "Safari", url)
        else: process = subprocess.Popen([CHROME, f"--user-data-dir={tempfile.mkdtemp()}", "--no-first-run", "--no-default-browser-check", "--use-mock-keychain", "--password-store=basic", "--disable-search-engine-choice-screen", url],
            stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=open(OUT / "chrome.log", "a"), start_new_session=True)
        time.sleep(3)
        print("  opened", name, "code", process.poll() if process else "-", flush=True)
        script(f'tell application "System Events" to set frontmost of (first process whose name is "{BROWSERS[name]}") to true')
        return process
    def close_browser(name, process): run("pkill", "-x", BROWSERS[name]); time.sleep(2)
    def front(): return script('tell application "System Events" to name of first process whose frontmost is true').stdout.strip()
    def picture(name): run("screencapture", "-x", str(OUT / name))

STEPS = [("down", False), ("down", False), ("right", False), ("5", False), ("enter", False), ("down", True), ("up", False)]

POINTED = ("kept-cells",)
# Two characters: the first leaves the cell for the field, and the second is typed in the field.
TYPED = [step for step in STEPS for _ in range(2 if step[0] == "5" else 1)] + [("up", False), ("left", False)]
CARRIED = [("space", False), ("down", False), ("right", False), ("space", False), ("space", False), ("down", False)]
ASKED = [(5300, "/sheet?shape=own-cell-placed", "own cell placed", TYPED), (5300, "/board?shape=page", "board", CARRIED), (5300, "/board?shape=dialog", "board in a dialog", CARRIED),
         (5300, "/sheet?shape=own-cell-named", "own cell named", TYPED), (5300, "/sheet?shape=kept-cells", "kept cells", TYPED)]
PAGES = FOR_A_MAC = ASKED

for port in (5300, 5301): threading.Thread(target=ThreadingHTTPServer(("127.0.0.1", port), Proxy).serve_forever, daemon=True).start()
if REHEARSAL:
    # The pages alone, in a browser with no window: every one of them has to be ready before a Mac is asked to listen.
    chrome, silent = sys.argv[sys.argv.index("--rehearse") + 1], []
    for port, path, shape, steps in PAGES:
        events.clear()
        process = subprocess.Popen([chrome, "--headless=new", f"--user-data-dir={tempfile.mkdtemp()}", "--no-first-run", "--no-sandbox", f"http://localhost:{port}{path}&press=1"], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
        ready, moved = wait_for(("ready", "missing"), 40), wait_for("key", 5)
        process.terminate(); process.wait()
        print(shape, "->", ready, "|", moved, flush=True)
        right = {"kept cells": 'status=""', "own cell placed": 'status=""', "own cell named": 'status=""', "board": 'region="body=Picked up', "board in a dialog": 'region="dialog=Picked up'}[shape]
        if not (ready or "").startswith("ready") or right not in (moved or ""): silent.append(shape)
    sys.exit(f"not as they should be: {silent}" if silent else 0)
if not WINDOWS and not start_reader(): picture("no-reader.png"); sys.exit("VoiceOver never answered")
if not WINDOWS: threading.Thread(target=listen, daemon=True).start()
report = []
def give_up():
    print("OUT OF TIME", flush=True); picture("out-of-time.png"); save(); os._exit(3)
def save():
    (OUT / "report.json").write_text(json.dumps(report, indent=1, ensure_ascii=False), "utf-8")
    if not WINDOWS: (OUT / "phrases.txt").write_text("\n".join(f"{at:.2f} {text}" for at, text in list(phrases)), "utf-8")
if not WINDOWS: limit = threading.Timer(430, give_up); limit.daemon = True; limit.start()
for browser, there in BROWSERS.items():
    if not there: print("NO", browser, flush=True); continue
    # Safari was heard whole on 24 December (run 51563847700): only what #2842 asks is left of it.
    for port, path, shape, steps in ([page for page in FOR_A_MAC if page in ASKED] if browser == "safari" else ASKED if WINDOWS else FOR_A_MAC):
        events.clear()
        start = mark_now()
        process = open_browser(browser, f"http://localhost:{port}{path}")
        ready = wait_for(("ready", "missing"), 60)
        time.sleep(3)
        said, at = said_since(start)
        print(f"\n===== {browser} / {shape} / front={front()!r} / {ready}", flush=True)
        print("  on arrival:", [s[0] for s in said if s[0]][-6:], flush=True)
        picture(f"{browser}-{shape.replace(', ', '-').replace(' ', '-')}.png")
        for name, shift in steps:
            events.clear(); mark = mark_now()
            press(name, shift); time.sleep(1.8)
            said, at = said_since(mark)
            page = [text for _, text in events]
            line = {"browser": browser, "shape": shape, "key": ("shift+" if shift else "") + name, "said": [s[0] for s in said if s[0]], "page": page}
            report.append(line)
            print(f"  {line['key']:<11} {line['said']}   page: {page}", flush=True)
        save(); close_browser(browser, process); time.sleep(1)
save()
if WINDOWS: shutil.copy(NVDA_LOG, OUT / "nvda.log")
heard = sum(1 for line in report if line["said"])
print(f"\n{heard} of {len(report)} keys were followed by speech", flush=True)
sys.exit(0 if heard else 1)
