/**
 * The lowering of a camera preview (C# twin: `WebLoweringVisitor.Graphics.cs`, `LowerCameraPreview`).
 */

import type { HtmlNode } from '../../core/types';
import type { CameraPreviewNode } from '../nodes';
import { afterWrite } from '../after-write';
import { attachCameraStreams } from '../devices/camera';
import { registerSurface } from '../surfaces';
import { type LoweringStrategy, registerLowering } from './registry';
import { INK, atomicAttrs, px, radiusValue } from './styles';

/**
 * The live surface (C# twin: `WebLoweringVisitor.LowerCameraPreview`). Without a session it is the SAME
 * SurfaceSubtle placeholder Image degrades to — both realizers must agree, or hydration does not.
 * With one, a muted autoplaying video the after-pass sweep wires to its MediaStream by id.
 */
export function lowerCameraPreview(node: CameraPreviewNode): HtmlNode {
  const radius = node.cornerRadius;
  const hasRadius =
    !!radius &&
    (radius.topLeft > 0 || radius.topRight > 0 || radius.bottomRight > 0 || radius.bottomLeft > 0);
  const sizing = atomicAttrs({
    width: px(node.width),
    height: px(node.height),
    'border-radius': hasRadius && radius ? radiusValue(radius) : undefined,
    'object-fit': 'cover',
    background: 'var(--eq-color-surface-subtle)',
  }, INK);

  if (!node.session) {
    return { tag: 'div', attributes: { ...sizing }, events: {}, children: [] };
  }
  return {
    tag: 'video',
    attributes: {
      ...sizing,
      'data-eq-camera': node.session.id,
      autoplay: '',
      muted: '',
      playsinline: '',
      ...(node.label ? { 'aria-label': node.label } : {}),
    },
    events: {},
    children: [],
  };
}

/**
 * C# twin: `WebLoweringVisitor.Graphics.cs`, `LowerCameraPreview`.
 */
const cameraPreviewStrategy: LoweringStrategy<'cameraPreview'> = { lower: (node) => lowerCameraPreview(node) };

registerLowering('cameraPreview', cameraPreviewStrategy);

// A preview lowered this pass has a fresh <video>, which exists once the pass is written: the stream attaches then (#1830).
registerSurface('camera', { settle: () => afterWrite(attachCameraStreams) });
