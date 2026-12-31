import { describe, it, expect, beforeEach, afterEach, vi } from 'vitest';
import { PickedFile } from './picked-file';
import { FileFilter, UploadPolicy, UploadedFile } from './primitive-values';
import { Upload, UploadSlots, type UploadOptions } from './upload';
import { WebUploads } from './devices/uploads';
import { installCulture } from '../utils/culture';
import { CancellationTokenSource } from '../utils/cancellation';

/**
 * The browser's `Upload`, against a tus server of its own in memory. What a page relies on is the
 * CONTRACT: the file reaches the server whole, in parts; a part that fails is sent again from where the
 * server stands; a reloaded page goes on with the upload it remembered; a cancel removes what arrived;
 * and a refusal reaches the page in the server's words, or the policy's before anything is sent.
 */

interface Received {
  method: string;
  url: string;
  headers: Record<string, string>;
  offset?: number;
  length?: number;
  /** When the server read it, in milliseconds of the page's clock. */
  at: number;
}

/** The server: its uploads by id, every request it received, and failures a test plans. */
class TusServer {
  readonly uploads = new Map<string, { length: number; bytes: number[] }>();
  readonly received: Received[] = [];
  /** For each creation the browser sent, how many creations had been answered when it was sent. */
  readonly answeredWhenCreated: number[] = [];
  answeredCreations = 0;
  /** How long the server takes to answer a creation it already made, in milliseconds. */
  creationTakes = 0;
  /** Answers the next requests of a method with this, before the server reads them. */
  readonly planned: { method: string; status: number; body?: string; headers?: Record<string, string> }[] = [];
  private next = 0;

  answer(xhr: FakeXhr, body: Blob | null): void {
    const { method, url, headers } = xhr;
    const offset = headers['Upload-Offset'];
    this.received.push({
      method,
      url,
      headers,
      offset: offset === undefined ? undefined : Number(offset),
      length: body?.size,
      at: performance.now(),
    });
    const plan = this.planned.findIndex((planned) => planned.method === method);
    if (plan >= 0) {
      const [planned] = this.planned.splice(plan, 1);
      if (planned.status === 0) return xhr.fail();
      return xhr.reply(planned.status, planned.headers ?? {}, planned.body ?? '');
    }

    const id = url.split('/').pop() as string;
    switch (method) {
      case 'POST': {
        const created = `${(++this.next).toString(16).padStart(32, '0')}`;
        this.uploads.set(created, { length: Number(headers['Upload-Length']), bytes: [] });
        const answer = () => xhr.reply(201, { Location: `http://localhost/api/_equantic/uploads/${created}` });
        if (this.creationTakes === 0) return answer();
        setTimeout(answer, this.creationTakes);
        return;
      }
      case 'HEAD': {
        const upload = this.uploads.get(id);
        if (!upload) return xhr.reply(404, {});
        return xhr.reply(200, {
          'Upload-Offset': String(upload.bytes.length),
          'Upload-Length': String(upload.length),
        });
      }
      case 'PATCH': {
        const upload = this.uploads.get(id);
        if (!upload) return xhr.reply(404, {});
        if (Number(offset) !== upload.bytes.length) return xhr.reply(409, {});
        void (body as Blob).arrayBuffer().then((buffer) => {
          const bytes = Array.from(new Uint8Array(buffer));
          xhr.progress(bytes.length);
          upload.bytes.push(...bytes);
          xhr.reply(204, { 'Upload-Offset': String(upload.bytes.length) });
        });
        return;
      }
      case 'DELETE':
        this.uploads.delete(id);
        return xhr.reply(204, {});
    }
  }
}

let server: TusServer;

/** An XMLHttpRequest whose requests the in-memory server answers, a tick later. */
class FakeXhr {
  method = '';
  url = '';
  headers: Record<string, string> = {};
  status = 0;
  responseText = '';
  withCredentials = false;
  private responseHeaders: Record<string, string> = {};
  private done = false;
  readonly upload: { onprogress: ((event: ProgressEvent) => void) | null } = { onprogress: null };
  onload: (() => void) | null = null;
  onerror: (() => void) | null = null;
  ontimeout: (() => void) | null = null;
  onabort: (() => void) | null = null;

  open(method: string, url: string): void {
    this.method = method;
    this.url = url;
  }

  setRequestHeader(name: string, value: string): void {
    this.headers[name] = value;
  }

  getResponseHeader(name: string): string | null {
    return this.responseHeaders[name] ?? null;
  }

  send(body: Blob | null): void {
    if (this.method === 'POST') server.answeredWhenCreated.push(server.answeredCreations);
    setTimeout(() => {
      if (!this.done) server.answer(this, body);
    }, 0);
  }

  abort(): void {
    if (this.done) return;
    this.done = true;
    this.onabort?.();
  }

  progress(loaded: number): void {
    if (!this.done) this.upload.onprogress?.({ loaded } as ProgressEvent);
  }

  reply(status: number, headers: Record<string, string>, text = ''): void {
    if (this.done) return;
    this.done = true;
    if (this.method === 'POST') server.answeredCreations++;
    this.status = status;
    this.responseHeaders = headers;
    this.responseText = text;
    this.onload?.();
  }

  fail(): void {
    if (this.done) return;
    this.done = true;
    this.onerror?.();
  }
}

const models = new UploadPolicy('models', [new FileFilter('3D models', ['stl', 'obj'])], 1000n);
/** Small parts, no pauses, a second of the server's Retry-After as a millisecond, and the test's own turns. */
let quick: UploadOptions;

function file(name: string, length: number, lastModified = 1): PickedFile {
  const bytes = Uint8Array.from({ length }, (_, index) => index % 251);
  return PickedFile.fromFile(new File([bytes], name, { type: 'model/stl', lastModified }));
}

/** Resolves when the upload reaches one of these states. */
function settled(upload: Upload, ...states: string[]): Promise<Upload> {
  return new Promise((resolve) => {
    if (states.includes(upload.state)) return resolve(upload);
    const subscription = upload.subscribe((changed) => {
      if (!states.includes(changed.state)) return;
      subscription.dispose();
      resolve(changed);
    });
  });
}

const patches = () => server.received.filter((request) => request.method === 'PATCH');
const requests = (method: string) => server.received.filter((request) => request.method === method);

/** Resolves once the server holds this many of the upload's bytes. */
function holding(upload: Upload, bytes: bigint): Promise<void> {
  return new Promise((resolve) => {
    const subscription = upload.subscribe((changed) => {
      if (changed.sent < bytes) return;
      subscription.dispose();
      resolve();
    });
  });
}

const milliseconds = (time: number) => new Promise((resolve) => setTimeout(resolve, time));

describe('Upload', () => {
  beforeEach(() => {
    quick = { partSize: 8, retryDelays: [0, 0, 0], second: 1, slots: new UploadSlots(3) };
    server = new TusServer();
    vi.stubGlobal('XMLHttpRequest', FakeXhr);
    localStorage.clear();
  });
  afterEach(() => {
    vi.unstubAllGlobals();
    localStorage.clear();
  });

  it('sends the file in parts, and completes with the UploadedFile a Server Action receives', async () => {
    const upload = new Upload(file('bracket.stl', 20), models, quick).begin();
    const seen: bigint[] = [];
    upload.subscribe((changed) => seen.push(changed.sent));

    await settled(upload, 'completed', 'failed');

    expect(upload.state).toBe('completed');
    const create = server.received[0];
    expect(create.method).toBe('POST');
    expect(create.headers['Tus-Resumable']).toBe('1.0.0');
    expect(create.headers['Upload-Length']).toBe('20');
    expect(create.headers['Upload-Metadata']).toBe(
      `policy ${btoa('models')},filename ${btoa('bracket.stl')},filetype ${btoa('model/stl')}`,
    );
    expect(patches().map((request) => [request.offset, request.length])).toEqual([
      [0, 8],
      [8, 8],
      [16, 4],
    ]);
    expect(patches()[0].headers['Content-Type']).toBe('application/offset+octet-stream');
    const [id, stored] = [...server.uploads.entries()][0];
    expect(stored.bytes).toEqual(Array.from({ length: 20 }, (_, index) => index));
    expect(upload.sent).toBe(20n);
    expect(seen).toContain(8n);
    expect(upload.result).toBeInstanceOf(UploadedFile);
    expect(upload.result).toMatchObject({ id, name: 'bracket.stl', mimeType: 'model/stl', size: 20n, policy: 'models' });
    expect(localStorage.length).toBe(0);
  });

  it('sends a part that failed again, from the offset the server reports', async () => {
    server.planned.push({ method: 'PATCH', status: 0 });
    server.planned.push({ method: 'PATCH', status: 503 });

    const upload = new Upload(file('bracket.stl', 12), models, quick).begin();
    await settled(upload, 'completed', 'failed');

    expect(upload.state).toBe('completed');
    expect(server.received.map((request) => request.method)).toEqual([
      'POST',
      'PATCH', // nothing answered
      'HEAD',
      'PATCH', // 503
      'HEAD',
      'PATCH',
      'PATCH',
    ]);
    expect([...server.uploads.values()][0].bytes).toHaveLength(12);
  });

  it('fails, in its own words, when the connection does not come back', async () => {
    for (let i = 0; i < 4; i++) server.planned.push({ method: 'POST', status: 0 });

    const upload = new Upload(file('bracket.stl', 12), models, quick).begin();
    await settled(upload, 'completed', 'failed');

    expect(upload.state).toBe('failed');
    expect(upload.error).toBe('The connection to the server was lost.');
    expect(server.received.filter((request) => request.method === 'POST')).toHaveLength(4);
  });

  it('goes on after a reload with the upload it remembered for the same file', async () => {
    const first = new Upload(file('bracket.stl', 20), models, quick).begin();
    await new Promise<void>((resolve) => {
      const subscription = first.subscribe((changed) => {
        if (changed.sent < 8n) return;
        subscription.dispose();
        resolve();
      });
    });
    // The page goes away mid-upload: nothing of it survives but what it remembered.
    first.pause();
    expect(localStorage.length).toBe(1);
    const [id] = [...server.uploads.keys()];
    const held = server.uploads.get(id)!.bytes.length;
    expect(held).toBeGreaterThan(0);
    server.received.length = 0;

    const again = new Upload(file('bracket.stl', 20), models, quick).begin();
    await settled(again, 'completed', 'failed');

    expect(again.state).toBe('completed');
    expect(server.received[0].method).toBe('HEAD');
    expect(server.received.some((request) => request.method === 'POST')).toBe(false);
    expect(patches()[0].offset).toBe(held);
    expect(server.uploads.get(id)!.bytes).toEqual(Array.from({ length: 20 }, (_, index) => index));
    expect(again.result?.id).toBe(id);
    expect(localStorage.length).toBe(0);
  });

  it('starts over when the upload it remembered is gone from the server', async () => {
    localStorage.setItem(
      `eq-upload:${JSON.stringify(['models', 'bracket.stl', '4', 1])}`,
      'http://localhost/api/_equantic/uploads/expired',
    );

    const upload = new Upload(file('bracket.stl', 4), models, quick).begin();
    await settled(upload, 'completed', 'failed');

    expect(upload.state).toBe('completed');
    expect(server.received.map((request) => request.method)).toEqual(['HEAD', 'POST', 'PATCH']);
  });

  it('pauses, and resumes from where the server stands', async () => {
    const upload = new Upload(file('bracket.stl', 20), models, quick).begin();
    await new Promise<void>((resolve) => {
      const subscription = upload.subscribe((changed) => {
        if (changed.sent < 8n) return;
        subscription.dispose();
        resolve();
      });
    });

    upload.pause();
    expect(upload.state).toBe('paused');
    const before = server.received.length;
    await new Promise((resolve) => setTimeout(resolve, 10));
    expect(server.received.length).toBe(before);

    upload.resume();
    await settled(upload, 'completed', 'failed');
    expect(upload.state).toBe('completed');
    expect(server.received[before].method).toBe('HEAD');
    expect([...server.uploads.values()][0].bytes).toHaveLength(20);
  });

  it('cancels: the request in flight stops, and the server removes what arrived', async () => {
    const upload = new Upload(file('bracket.stl', 20), models, quick).begin();
    await new Promise<void>((resolve) => {
      const subscription = upload.subscribe((changed) => {
        if (changed.sent < 8n) return;
        subscription.dispose();
        resolve();
      });
    });

    upload.cancel();
    expect(upload.state).toBe('cancelled');
    await new Promise((resolve) => setTimeout(resolve, 10));

    const removal = server.received.find((request) => request.method === 'DELETE');
    expect(removal?.url).toMatch(/\/api\/_equantic\/uploads\/[0-9a-f]{32}$/);
    expect(server.uploads.size).toBe(0);
    expect(localStorage.length).toBe(0);
    upload.resume();
    expect(upload.state).toBe('cancelled');
  });

  it('asks again to remove a cancelled upload while the server is busy with it, or does not answer', async () => {
    // The server is still taking the part the cancel cut, and holds the upload while it does (#3387).
    server.planned.push({ method: 'DELETE', status: 423 }, { method: 'DELETE', status: 0 }, { method: 'DELETE', status: 503 });
    const upload = new Upload(file('bracket.stl', 20), models, quick).begin();
    await holding(upload, 8n);

    upload.cancel();
    expect(upload.state).toBe('cancelled');
    await vi.waitFor(() => expect(server.uploads.size).toBe(0));

    expect(requests('DELETE')).toHaveLength(4);
    expect(new Set(requests('DELETE').map((request) => request.url)).size).toBe(1);
    expect(upload.state).toBe('cancelled');
    expect(localStorage.length).toBe(0);
  });

  it('waits between the tries of a removal as between those of a part, and stops past the last', async () => {
    for (let i = 0; i < 9; i++) server.planned.push({ method: 'DELETE', status: 423 });
    const upload = new Upload(file('bracket.stl', 20), models, { ...quick, retryDelays: [0, 60, 0] }).begin();
    await holding(upload, 8n);

    upload.cancel();
    await vi.waitFor(() => expect(requests('DELETE')).toHaveLength(4));
    await milliseconds(20);
    // One and three more: what is left is the server's to remove at its expiry.
    const removals = requests('DELETE');
    expect(removals).toHaveLength(4);
    expect(removals[2].at - removals[1].at).toBeGreaterThanOrEqual(55);
  });

  it.each([204, 403, 404, 410])('asks once for a removal the server answers %i', async (status) => {
    server.planned.push({ method: 'DELETE', status });
    const upload = new Upload(file('bracket.stl', 20), models, quick).begin();
    await holding(upload, 8n);

    upload.cancel();
    await milliseconds(20);
    expect(requests('DELETE')).toHaveLength(1);
  });

  it('cancels while the server creates the upload, and removes what it made', async () => {
    server.creationTakes = 15;
    const upload = new Upload(file('bracket.stl', 20), models, quick).begin();
    await vi.waitFor(() => expect(server.uploads.size).toBe(1), { interval: 1 });

    upload.cancel();
    expect(upload.state).toBe('cancelled');
    await vi.waitFor(() => expect(requests('DELETE')).toHaveLength(1));

    expect(server.uploads.size).toBe(0);
    expect(patches()).toHaveLength(0);
    expect(localStorage.length).toBe(0);
  });

  it('pauses while the server creates the upload, and goes on with the one it made', async () => {
    server.creationTakes = 15;
    const upload = new Upload(file('bracket.stl', 20), models, quick).begin();
    await vi.waitFor(() => expect(server.uploads.size).toBe(1), { interval: 1 });

    upload.pause();
    await vi.waitFor(() => expect(localStorage.length).toBe(1));
    expect(upload.state).toBe('paused');
    expect(patches()).toHaveLength(0);

    upload.resume();
    await settled(upload, 'completed', 'failed');
    expect(requests('POST')).toHaveLength(1);
    expect([...server.uploads.values()].map((held) => held.bytes.length)).toEqual([20]);
  });

  it('resumes before the creation it was paused in is answered, and creates no other', async () => {
    server.creationTakes = 15;
    const upload = new Upload(file('bracket.stl', 20), models, quick).begin();
    await vi.waitFor(() => expect(server.uploads.size).toBe(1), { interval: 1 });

    upload.pause();
    upload.resume();
    await settled(upload, 'completed', 'failed');

    expect(upload.state).toBe('completed');
    expect(requests('POST')).toHaveLength(1);
    expect(patches().map((patch) => patch.offset)).toEqual([0, 8, 16]);
  });

  it("holds the next file until a visitor's first creation is answered, though the first was cancelled", async () => {
    server.creationTakes = 15;
    const uploads = ['a.stl', 'b.stl'].map((name) => new Upload(file(name, 8), models, quick).begin());
    await vi.waitFor(() => expect(server.uploads.size).toBe(1), { interval: 1 });

    uploads[0].cancel();
    await settled(uploads[1], 'completed', 'failed');

    // The answer to the first is what names the browser, so the second goes after it.
    expect(server.answeredWhenCreated).toEqual([0, 1]);
    await vi.waitFor(() => expect(server.uploads.size).toBe(1));
  });

  it('gives its turn back when the server never answers the creation it was cancelled in', async () => {
    // A connection that dropped without closing: nothing answers, and nothing fails either.
    server.creationTakes = 60_000;
    const uploads = ['a.stl', 'b.stl'].map((name) => new Upload(file(name, 8), models, { ...quick, creationGrace: 20 }).begin());
    await vi.waitFor(() => expect(server.uploads.size).toBe(1), { interval: 1 });

    server.creationTakes = 0;
    uploads[0].cancel();
    await vi.waitFor(() => expect(uploads[1].state).toBe('completed'));
    expect(uploads[0].state).toBe('cancelled');
  });

  it('creates again when it is resumed and the creation it was paused in is never answered', async () => {
    server.creationTakes = 60_000;
    const upload = new Upload(file('bracket.stl', 20), models, { ...quick, creationGrace: 20 }).begin();
    await vi.waitFor(() => expect(server.uploads.size).toBe(1), { interval: 1 });

    server.creationTakes = 0;
    upload.pause();
    upload.resume();
    await vi.waitFor(() => expect(upload.state).toBe('completed'));
    expect(requests('POST')).toHaveLength(2);
  });

  it.each(['cancel', 'pause'] as const)('leaves the address of the same file started again after a %s, when its own creation is answered late', async (stop) => {
    quick.slots?.open();
    server.creationTakes = 30;
    const first = new Upload(file('bracket.stl', 20), models, quick).begin();
    await vi.waitFor(() => expect(server.uploads.size).toBe(1), { interval: 1 });
    first[stop]();

    server.creationTakes = 0;
    const second = new Upload(file('bracket.stl', 20), models, quick).begin();
    await holding(second, 8n);
    second.pause();
    const remembered = () => localStorage.getItem(localStorage.key(0) as string);
    const held = remembered();
    expect(held).toMatch(/2$/);

    await vi.waitFor(() => expect(server.answeredCreations).toBe(2));
    await milliseconds(5);
    expect(localStorage.length).toBe(1);
    expect(remembered()).toBe(held);
  });

  describe('waitForEndAsync', () => {
    it('answers the uploaded file once the whole file arrived', async () => {
      const upload = new Upload(file('bracket.stl', 20), models, quick).begin();
      const uploaded = await upload.waitForEndAsync();

      expect(upload.state).toBe('completed');
      expect(uploaded).toBeInstanceOf(UploadedFile);
      expect(uploaded).toBe(upload.result);
      // Asked again of an upload that has ended, it answers at once.
      expect(await upload.waitForEndAsync()).toBe(uploaded);
    });

    it('answers null for an upload that failed, the policy having refused it or the server', async () => {
      const refused = new Upload(file('setup.exe', 20), models, quick).begin();
      expect(await refused.waitForEndAsync()).toBeNull();
      expect(refused.state).toBe('failed');

      server.planned.push({ method: 'POST', status: 429, body: 'At most 100 uploads may be kept at a time.' });
      const upload = new Upload(file('bracket.stl', 20), models, quick).begin();
      expect(await upload.waitForEndAsync()).toBeNull();
      expect(upload.error).toBe('At most 100 uploads may be kept at a time.');
    });

    it('answers null for an upload that was cancelled', async () => {
      const upload = new Upload(file('bracket.stl', 20), models, quick).begin();
      const ended = upload.waitForEndAsync();
      await holding(upload, 8n);
      upload.cancel();
      expect(await ended).toBeNull();
      expect(upload.state).toBe('cancelled');
    });

    it('goes on waiting while the upload is paused', async () => {
      const upload = new Upload(file('bracket.stl', 20), models, quick).begin();
      let ended = false;
      const waiting = upload.waitForEndAsync().then((uploaded) => {
        ended = true;
        return uploaded;
      });
      await holding(upload, 8n);
      upload.pause();
      await milliseconds(10);
      expect(ended).toBe(false);

      upload.resume();
      expect(await waiting).toBe(upload.result);
      expect(upload.state).toBe('completed');
    });

    it('ends the wait, and not the upload, when its token cancels', async () => {
      const upload = new Upload(file('bracket.stl', 20), models, quick).begin();
      const source = new CancellationTokenSource();
      const waiting = upload.waitForEndAsync(source.token);
      source.cancel();
      await expect(waiting).rejects.toMatchObject({ message: 'A task was canceled.', cancellationToken: source.token });
      await expect(upload.waitForEndAsync(source.token)).rejects.toMatchObject({ message: 'A task was canceled.' });

      expect(await upload.waitForEndAsync()).toBe(upload.result);
      expect(upload.state).toBe('completed');
      // An upload that has ended answers, whatever the token says, as Process.WaitForExitAsync does.
      expect(await upload.waitForEndAsync(source.token)).toBe(upload.result);
    });
  });

  it("shows the server's reason for a refusal, and does not try again", async () => {
    server.planned.push({ method: 'POST', status: 429, body: 'At most 100 uploads may be kept at a time.' });

    const upload = new Upload(file('bracket.stl', 4), models, quick).begin();
    await settled(upload, 'completed', 'failed');

    expect(upload.state).toBe('failed');
    expect(upload.error).toBe('At most 100 uploads may be kept at a time.');
    expect(server.received).toHaveLength(1);
  });

  it('waits for a limit the server says frees itself, and then creates the upload', async () => {
    const reason = 'At most 3 uploads may be unfinished at a time.';
    server.planned.push({ method: 'POST', status: 429, body: reason, headers: { 'Retry-After': '5' } });
    const states: string[] = [];

    const upload = new Upload(file('bracket.stl', 12), models, quick).begin();
    upload.subscribe((changed) => states.push(changed.state));
    await settled(upload, 'completed', 'failed');

    expect(upload.state).toBe('completed');
    expect(states).not.toContain('failed');
    expect(server.received.filter((request) => request.method === 'POST')).toHaveLength(2);
    expect([...server.uploads.values()][0].bytes).toHaveLength(12);
  });

  it('fails in the server\'s words once it waited ten minutes of its Retry-After', async () => {
    const reason = 'At most 3 uploads may be unfinished at a time.';
    for (let i = 0; i < 2; i++) server.planned.push({ method: 'POST', status: 429, body: reason, headers: { 'Retry-After': '600' } });

    const upload = new Upload(file('bracket.stl', 12), models, quick).begin();
    await settled(upload, 'completed', 'failed');

    expect(upload.state).toBe('failed');
    expect(upload.error).toBe(reason);
    expect(server.received.filter((request) => request.method === 'POST')).toHaveLength(2);
  });

  it('opens the turns when the first creation waits for the server', async () => {
    const reason = 'At most 3 uploads may be unfinished at a time.';
    server.planned.push({ method: 'POST', status: 429, body: reason, headers: { 'Retry-After': '5' } });
    const uploads = [0, 1, 2].map((i) => new Upload(file(`part-${i}.stl`, 20, i + 1), models, quick).begin());
    await Promise.all(uploads.map((upload) => settled(upload, 'completed', 'failed')));

    expect(uploads.every((upload) => upload.state === 'completed')).toBe(true);
    // The others were created while the first waited out the server's five seconds.
    const creations = server.received.filter((request) => request.method === 'POST').map((request) => request.headers['Upload-Metadata']);
    expect(creations.map((metadata) => metadata.includes(btoa('part-0.stl'))).lastIndexOf(true)).toBe(3);
  });

  it('gives its turn back at once when it is paused while it waits for the server', async () => {
    const slots = new UploadSlots(1);
    server.planned.push({ method: 'POST', status: 429, body: 'At most 3 uploads may be unfinished at a time.', headers: { 'Retry-After': '600' } });
    const waiting = new Upload(file('slow.stl', 20, 1), models, { ...quick, slots, second: 1000 }).begin();
    const next = new Upload(file('next.stl', 20, 2), models, { ...quick, slots }).begin();
    await settled(waiting, 'waiting');
    await new Promise((resolve) => setTimeout(resolve, 10));

    waiting.pause();
    await settled(next, 'completed', 'failed');

    expect(next.state).toBe('completed');
  });

  it('sends three files at a time, and the others wait their turn in the order they were started', async () => {
    const files = [0, 1, 2, 3, 4].map((i) => file(`part-${i}.stl`, 20, i + 1));

    const uploads = files.map((picked) => new Upload(picked, models, quick).begin());
    expect(uploads.map((upload) => upload.state)).toEqual(['waiting', 'waiting', 'waiting', 'waiting', 'waiting']);
    await Promise.all(uploads.map((upload) => settled(upload, 'completed', 'failed')));

    expect(uploads.every((upload) => upload.state === 'completed')).toBe(true);
    // Read back from what the server received: when each creation arrived, fewer than three uploads it
    // had created were still unfinished, and the creations came in the order the files were started.
    const unfinished = new Map<string, number>();
    let created = 0;
    for (const request of server.received) {
      if (request.method === 'POST') {
        expect(unfinished.size).toBeLessThan(3);
        expect(request.headers['Upload-Metadata']).toContain(btoa(`part-${created}.stl`));
        unfinished.set((++created).toString(16).padStart(32, '0'), 20);
      } else if (request.method === 'PATCH') {
        const id = request.url.split('/').pop() as string;
        const left = (unfinished.get(id) ?? 0) - (request.length ?? 0);
        if (left <= 0) unfinished.delete(id);
        else unfinished.set(id, left);
      }
    }
    expect(created).toBe(5);
  });

  it("sends a page's first creation alone, so the server names a visitor's browser once", async () => {
    const uploads = [0, 1, 2].map((i) => new Upload(file(`part-${i}.stl`, 20, i + 1), models, quick).begin());
    await Promise.all(uploads.map((upload) => settled(upload, 'completed', 'failed')));

    expect(uploads.every((upload) => upload.state === 'completed')).toBe(true);
    expect(server.answeredWhenCreated[0]).toBe(0);
    expect(server.answeredWhenCreated.slice(1).every((answered) => answered >= 1)).toBe(true);
  });

  it('gives its turn to the next file when it is cancelled before it starts', async () => {
    const uploads = [0, 1, 2, 3].map((i) => new Upload(file(`part-${i}.stl`, 20, i + 1), models, quick).begin());
    uploads[0].cancel();
    await Promise.all(uploads.slice(1).map((upload) => settled(upload, 'completed', 'failed')));

    expect(uploads[0].state).toBe('cancelled');
    expect(uploads.slice(1).every((upload) => upload.state === 'completed')).toBe(true);
    expect(server.received.filter((request) => request.method === 'POST')).toHaveLength(3);
  });

  it('refuses before sending what the policy does not accept, naming the rule for the page to say', () => {
    const wrong = new Upload(file('setup.exe', 4), models, quick).begin();
    const large = new Upload(file('bracket.STL', 1001), models, quick).begin();

    expect(wrong.state).toBe('failed');
    expect(wrong.refusal).toBe('format');
    expect(large.refusal).toBe('size');
    // No words of its own: the page says the refusal in its culture, as the server would (#2026).
    expect(wrong.error).toBeNull();
    expect(large.error).toBeNull();
    expect(server.received).toHaveLength(0);
  });

  it('names no refusal while it goes, nor when the server refused what the policy accepts', async () => {
    server.planned.push({ method: 'POST', status: 429, body: 'At most 2 uploads may be kept at a time.' });
    const upload = new Upload(file('bracket.stl', 20), models, quick).begin();
    expect(upload.refusal).toBeNull();

    await settled(upload, 'completed', 'failed');

    expect(upload.state).toBe('failed');
    expect(upload.refusal).toBeNull();
    expect(upload.error).toBe('At most 2 uploads may be kept at a time.');
  });

  it('names no refusal once it failed with a reason of its own, as the C# Refusal does', () => {
    const wrong = new Upload(file('setup.exe', 4), models, quick).begin();
    expect(wrong.refusal).toBe('format');

    Object.assign(wrong as unknown as Record<string, unknown>, { _error: 'This page cannot upload a file.' });
    expect(wrong.refusal).toBeNull();
  });

  it("creates the upload at an address that names the page's culture, the one the server answers in", async () => {
    installCulture('pt-PT', 'pt-PT', {});
    try {
      await settled(new Upload(file('bracket.stl', 20), models, quick).begin(), 'completed', 'failed');
    } finally {
      installCulture('', '', {});
    }

    expect(server.received[0].method).toBe('POST');
    expect(server.received[0].url).toBe('/api/_equantic/uploads?culture=pt-PT&ui-culture=pt-PT');
    // The parts go where the server's Location says, which names no culture.
    expect(patches().every((request) => /\/uploads\/[0-9a-f]{32}$/.test(request.url))).toBe(true);
  });

  it('is what the browser IUploads starts', async () => {
    const uploads = new WebUploads();
    expect(uploads.isAvailable).toBe(true);

    const upload = uploads.start(file('lid.obj', 3), models);
    expect(upload).toBeInstanceOf(Upload);
    await settled(upload, 'completed', 'failed');
    expect(upload.state).toBe('completed');
  });
});

describe('UploadPolicy', () => {
  it('accepts by the end of the name, without case, and a policy without filters accepts anything', () => {
    const archives = new UploadPolicy('archives', [new FileFilter('Archives', ['.tar.gz', 'ZIP'])], 10n);

    expect(archives.accepts('backup.TAR.GZ')).toBe(true);
    expect(archives.accepts('backup.gz')).toBe(false);
    expect(archives.accepts('photos.zip')).toBe(true);
    expect(new UploadPolicy('any', [], 1n).accepts('anything')).toBe(true);
    expect(archives.refusalOf('a.rar', 1n)).toBe('format');
    expect(archives.refusalOf('a.zip', 11n)).toBe('size');
    expect(archives.refusalOf('a.zip', 10n)).toBeNull();
  });
});
