/**
 * The FileUpload component as the browser runs it, over stand-ins for the two capabilities it asks
 * for: a picker that answers with chosen files and an IUploads whose uploads a test moves by hand. What
 * the component promises is asserted here: a row per file with its progress and its controls, a refusal
 * shown in its row before anything is sent, every arrival handed to the page once, and an area drawn
 * disabled where it cannot send.
 */

import { afterEach, describe, expect, it } from 'vitest';
import { configureServices, resetServiceProvider } from '../core/service-provider';
import { FileUpload } from './components/FileUpload';
import { PickedFile } from './picked-file';
import { FileFilter, UploadedFile, UploadPolicy } from './primitive-values';
import { Upload } from './upload';
import { installCulture } from '../utils/culture';

const nextFrame = () =>
  new Promise<void>((resolve) => requestAnimationFrame(() => requestAnimationFrame(() => resolve())));

const models = new UploadPolicy('models', [new FileFilter('3D models', ['stl', 'obj'])], 250n * 1024n * 1024n);

const file = (name: string, size: number) =>
  PickedFile.fromFile(new File([new Uint8Array(size)], name, { type: 'model/stl' }));

/** An Upload whose state the test sets, and which tells its subscribers as the real one does. */
class HeldUpload extends Upload {
  paused = false;
  cancelled = false;

  move(state: 'sending' | 'completed' | 'failed', sent = 0n, error: string | null = null): void {
    Object.assign(this as unknown as Record<string, unknown>, { _state: state, _sent: sent, _error: error });
    if (state === 'completed')
      Object.assign(this as unknown as Record<string, unknown>, {
        _result: new UploadedFile('f00d', this.file.name, this.file.mimeType, this.file.size, this.policy.name),
      });
    (this as unknown as { notify(): void }).notify();
  }

  override pause(): void {
    this.paused = true;
  }

  override cancel(): void {
    this.cancelled = true;
  }
}

class HeldUploads {
  readonly started: HeldUpload[] = [];
  constructor(readonly isAvailable = true) {}

  start(picked: PickedFile, policy: UploadPolicy): Upload {
    const upload = new HeldUpload(picked, policy);
    // As the browser's Upload does: a file the policy refuses fails before it is sent, with no words of its own.
    if (policy.refusalOf(picked.name, picked.size) === null) this.started.push(upload);
    else Object.assign(upload as unknown as Record<string, unknown>, { _state: 'failed' });
    return upload;
  }
}

class Picker {
  asked: unknown[] = [];
  constructor(
    readonly answer: PickedFile[],
    readonly isAvailable = true,
  ) {}

  async pickFilesAsync(filters: unknown): Promise<PickedFile[]> {
    this.asked.push(filters);
    return this.answer;
  }

  async pickFileAsync(filters: unknown): Promise<PickedFile | null> {
    this.asked.push(filters);
    return this.answer[0] ?? null;
  }
}

/** Mounts the area and waits for the build its mount asks for: the first one draws it as the server did. */
async function mount(component: FileUpload, picker: Picker | null, uploads: HeldUploads | null) {
  resetServiceProvider();
  configureServices((services) => {
    if (picker) services.registerInstance('IFilePicker', picker);
    if (uploads) services.registerInstance('IUploads', uploads);
  });
  const container = document.createElement('div');
  document.body.appendChild(container);
  component.mount(container);
  await nextFrame();
  return container;
}

const choose = (container: HTMLElement) =>
  [...container.querySelectorAll('button')].find((button) => button.textContent?.includes('Choose')) as HTMLButtonElement;

describe('FileUpload', () => {
  afterEach(() => {
    document.body.innerHTML = '';
    resetServiceProvider();
  });

  it('says what the policy accepts, and asks the picker for its formats', async () => {
    const picker = new Picker([]);
    const container = await mount(new FileUpload(models, () => {}), picker, new HeldUploads());

    expect(container.textContent).toContain('Drop files here, or choose them');
    expect(container.textContent).toContain('STL, OBJ, up to 250 MB');
    choose(container).click();
    await nextFrame();
    expect(picker.asked).toEqual([models.filters]);
  });

  it('shows a row per file with its progress, and hands the page each arrival once', async () => {
    const uploads = new HeldUploads();
    const arrived: UploadedFile[] = [];
    const container = await mount(
      new FileUpload(models, (uploaded: UploadedFile) => arrived.push(uploaded)),
      new Picker([file('bracket.stl', 2048), file('lid.obj', 10)]),
      uploads,
    );

    choose(container).click();
    await nextFrame();
    expect(uploads.started.map((upload) => upload.file.name)).toEqual(['bracket.stl', 'lid.obj']);
    expect(container.textContent).toContain('bracket.stl');
    expect(container.querySelectorAll('[role="progressbar"]')).toHaveLength(2);

    uploads.started[0].move('sending', 1024n);
    await nextFrame();
    expect(container.textContent).toContain('1 KB of 2 KB');
    const bar = container.querySelector('[role="progressbar"]') as HTMLElement;
    expect(bar.getAttribute('aria-label')).toBe('Uploading bracket.stl');
    expect(bar.getAttribute('aria-valuenow')).toBe('0.5');
    [...container.querySelectorAll('button')].find((button) => button.textContent === 'Pause')!.click();
    expect(uploads.started[0].paused).toBe(true);

    uploads.started[0].move('completed', 2048n);
    uploads.started[0].move('completed', 2048n);
    await nextFrame();
    expect(arrived.map((uploaded) => uploaded.name)).toEqual(['bracket.stl']);
    expect(container.textContent).toContain('Uploaded');
    expect(container.querySelector('[aria-live]')?.textContent).toContain('bracket.stl uploaded.');
  });

  it('refuses in the row, in the SDK words, a file it does not accept', async () => {
    const uploads = new HeldUploads();
    const container = await mount(new FileUpload(models, () => {}), new Picker([file('setup.exe', 4)]), uploads);

    choose(container).click();
    await nextFrame();

    expect(uploads.started).toHaveLength(0);
    expect(container.textContent).toContain('Only STL, OBJ files are accepted here.');
    expect(container.querySelector('[aria-live]')?.textContent).toContain(
      'setup.exe was not uploaded: Only STL, OBJ files are accepted here.',
    );
  });

  it('names a size refused in the unit its hint uses', async () => {
    const small = new UploadPolicy('small', [new FileFilter('3D models', ['stl'])], 25n * 1024n * 1024n);
    const container = await mount(
      new FileUpload(small, () => {}),
      new Picker([file('bracket.stl', 25 * 1024 * 1024 + 1)]),
      new HeldUploads(),
    );

    choose(container).click();
    await nextFrame();

    expect(container.textContent).toContain('STL, up to 25 MB');
    expect(container.textContent).toContain('The file is larger than the 25 MB accepted here.');
  });

  it("refuses in the page's culture, from the SDK's catalogue the page holds (#2026)", async () => {
    installCulture('pt-PT', 'pt-PT', {
      'SdkResources/UploadChooseFiles': 'Escolher ficheiros',
      'SdkResources/UploadRefusedFormat': 'Aqui só se aceitam ficheiros {0}.',
      'SdkResources/UploadAnnounceFailed': '{0} não foi enviado: {1}',
    });
    try {
      const container = await mount(new FileUpload(models, () => {}), new Picker([file('setup.exe', 4)]), new HeldUploads());

      [...container.querySelectorAll('button')].find((button) => button.textContent === 'Escolher ficheiros')!.click();
      await nextFrame();

      expect(container.textContent).toContain('Aqui só se aceitam ficheiros STL, OBJ.');
      expect(container.textContent).not.toContain('accepted here');
      expect(container.querySelector('[aria-live]')?.textContent).toContain(
        'setup.exe não foi enviado: Aqui só se aceitam ficheiros STL, OBJ.',
      );
    } finally {
      installCulture('', '', {});
    }
  });

  it('takes one file when it is not multiple', async () => {
    const uploads = new HeldUploads();
    const container = await mount(
      new FileUpload(models, () => {}, false),
      new Picker([file('bracket.stl', 1), file('lid.obj', 1)]),
      uploads,
    );

    expect(choose(container).textContent).toBe('Choose a file');
    choose(container).click();
    await nextFrame();
    expect(uploads.started.map((upload) => upload.file.name)).toEqual(['bracket.stl']);
  });

  it('draws the same area, disabled, where there is nothing to send with', async () => {
    // A browser with nothing to send with answers so itself: the page always has one to ask (#2340).
    const container = await mount(new FileUpload(models, () => {}), new Picker([]), new HeldUploads(false));

    expect(container.textContent).toContain('Drop files here, or choose them');
    expect(choose(container).disabled).toBe(true);
    expect(container.querySelector('[data-eq-drop]')?.getAttribute('data-eq-drop')).toBe('off');
  });

  it("draws its first build as the server's, and enables itself once it is mounted", async () => {
    resetServiceProvider();
    configureServices((services) => {
      services.registerInstance('IFilePicker', new Picker([]));
      services.registerInstance('IUploads', new HeldUploads());
    });
    const container = document.createElement('div');
    document.body.appendChild(container);
    new FileUpload(models, () => {}).mount(container);

    // Hydration adopts the server's markup as it is, so the first build must be that markup.
    expect(choose(container).disabled).toBe(true);
    await nextFrame();
    expect(choose(container).disabled).toBe(false);
  });

  it('pauses what is still on its way when it leaves the screen', async () => {
    const uploads = new HeldUploads();
    const component = new FileUpload(models, () => {});
    const container = await mount(component, new Picker([file('bracket.stl', 10)]), uploads);
    choose(container).click();
    await nextFrame();

    // What the lifecycle calls when the component's position leaves the tree (lifecycle.spec.ts proves
    // the call; this, what the component does with it).
    component.onUnmount();

    expect(uploads.started[0].paused).toBe(true);
  });
});
