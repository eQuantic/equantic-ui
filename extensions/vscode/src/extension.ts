import * as fs from 'fs';
import * as path from 'path';
import * as vscode from 'vscode';
import { LayersProvider } from './layers';
import { PreviewPanel } from './preview';
import { ProjectLayout, ProjectNotReady, resolveLayout } from './project';
import { Sidecar } from './sidecar';

let output: vscode.OutputChannel;
let diagnostics: vscode.DiagnosticCollection;

/** One design host per project, because the expensive thing it holds — the project's Roslyn
 * compilation — is per project and takes ~200 ms to build. */
const hosts = new Map<string, Sidecar>();
const panels = new Map<string, PreviewPanel>();

/** The preview the title-bar buttons act on. VS Code's own `activeWebviewPanelId` decides which
 * buttons are SHOWN; this is who they are sent to. */
let active: PreviewPanel | undefined;

/** The screen as a list, beside the screen as a picture. Fed by whichever preview is active. */
let layers: LayersProvider;

/** What the integration suite can ask about, and nothing else: the layers list lives in module scope
 * and a test running inside VS Code has no other way to see whether it was ever filled. */
export interface EquanticApi {
  layerCount(): number;
}

export function activate(context: vscode.ExtensionContext): EquanticApi {
  output = vscode.window.createOutputChannel('eQuantic UI');
  diagnostics = vscode.languages.createDiagnosticCollection('equanticUI');
  context.subscriptions.push(output, diagnostics);

  layers = new LayersProvider((origin) => active?.revealNode(origin));
  const tree = vscode.window.createTreeView('equanticUI.layers', { treeDataProvider: layers });
  context.subscriptions.push(tree);

  context.subscriptions.push(
    vscode.commands.registerCommand('equanticUI.openPreview', () => openPreview(context)),
    vscode.commands.registerCommand('equanticUI.revealLayer', (origin: string) => layers.pick(origin)),
    vscode.commands.registerCommand('equanticUI.startInspect', () => active?.setInspecting(true)),
    vscode.commands.registerCommand('equanticUI.stopInspect', () => active?.setInspecting(false)),
    vscode.commands.registerCommand('equanticUI.restartSidecar', () => restart()),
  );

  return { layerCount: () => layers.size };
}

function log(line: string): void {
  output.appendLine(`[${new Date().toISOString().slice(11, 19)}] ${line}`);
}

/**
 * The design host binary. Shipped inside the extension for a normal install; taken from the repo's
 * build output when someone is working ON the extension, which is the only reason the setting
 * exists.
 */
function resolveSidecar(context: vscode.ExtensionContext): string {
  const configured = vscode.workspace.getConfiguration('equanticUI').get<string>('sidecarPath', '');
  if (configured) return configured;

  const bundled = path.join(context.extensionPath, 'host', 'eqdesign.dll');
  // Developing the extension from the repo: src/eQuantic.UI.Design.Host builds beside extensions/vscode.
  const fromRepo = path.resolve(path.join(
    context.extensionPath, '..', '..', 'src', 'eQuantic.UI.Design.Host', 'bin', 'Debug', 'net10.0', 'eqdesign.dll'));

  // In DEVELOPMENT the repo's own build wins. Packaging leaves a Release host in host/, and preferring
  // it afterwards would run yesterday's host against today's source — silently, and only until
  // something the protocol gained since then is asked for.
  if (context.extensionMode === vscode.ExtensionMode.Development && fs.existsSync(fromRepo)) return fromRepo;

  return fs.existsSync(bundled) ? bundled : fromRepo;
}

/**
 * The fallback browser runtime, for projects with no wwwroot of their own (native ones). Same rule as
 * the design host: in development the repository's build wins, so a packaged copy from yesterday
 * cannot quietly answer for today's runtime source.
 */
function bundledRuntime(context: vscode.ExtensionContext): string {
  const fromRepo = path.resolve(path.join(
    context.extensionPath, '..', '..', 'src', 'eQuantic.UI.Server', 'wwwroot', 'runtime', 'runtime.js'));
  if (context.extensionMode === vscode.ExtensionMode.Development && fs.existsSync(fromRepo)) return fromRepo;

  const bundled = path.join(context.extensionPath, 'runtime', 'runtime.js');
  return fs.existsSync(bundled) ? bundled : fromRepo;
}

async function hostFor(context: vscode.ExtensionContext, layout: ProjectLayout): Promise<Sidecar> {
  const existing = hosts.get(layout.dir);
  if (existing) return existing;

  const dll = resolveSidecar(context);
  if (!fs.existsSync(dll)) {
    throw new ProjectNotReady(
      `The design host is missing at ${dll}. Build src/eQuantic.UI.Design.Host, or set equanticUI.sidecarPath.`);
  }

  const sidecar = new Sidecar(dll, (line) => log(line));
  sidecar.start();

  const result = await sidecar.initialize(layout.dir, layout.refsFile, layout.generatedDir, layout.runtimeModules);
  log(`design host ready for ${result.assemblyName}: ${result.sourceFiles} source files, ${result.references} references, ${result.elapsedMs} ms`);

  hosts.set(layout.dir, sidecar);
  return sidecar;
}

async function openPreview(context: vscode.ExtensionContext): Promise<void> {
  const editor = vscode.window.activeTextEditor;
  if (!editor || editor.document.languageId !== 'csharp') {
    void vscode.window.showInformationMessage('Open a C# component or page first.');
    return;
  }

  const key = editor.document.uri.toString();
  const open = panels.get(key);
  if (open) {
    open.reveal();
    return;
  }

  try {
    const layout = resolveLayout(
      editor.document.uri.fsPath,
      vscode.workspace.getConfiguration('equanticUI').get<string>('runtimePath', ''),
      bundledRuntime(context));
    const sidecar = await hostFor(context, layout);

    const panel = new PreviewPanel(
      editor.document, layout, sidecar, diagnostics, log, context.extensionUri,
      () => {
        panels.delete(key);
        if (active === panel) { active = undefined; layers.clear(); }
      },
      (focused) => { if (focused) active = panel; },
      layers);
    panels.set(key, panel);
    active = panel;
    await panel.prime();
  } catch (error) {
    const message = (error as Error).message;
    log(`preview could not open: ${message}`);
    // A missing build step is the common case and it has a specific fix, so it is said plainly
    // rather than as "something went wrong".
    void vscode.window.showErrorMessage(`eQuantic UI: ${message}`);
  }
}

function restart(): void {
  for (const host of hosts.values()) host.dispose();
  hosts.clear();
  log('design hosts stopped — the next preview will start a fresh one');
}

export function deactivate(): void {
  for (const panel of panels.values()) panel.dispose();
  panels.clear();
  restart();
}
