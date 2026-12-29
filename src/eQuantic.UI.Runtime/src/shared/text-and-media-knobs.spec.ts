import { describe, expect, it } from 'vitest';
import { UI$avatar } from './components/UI$avatar';
import { UI$badge } from './components/UI$badge';
import { UI$image } from './components/UI$image';
import { UI$pageIndicator } from './components/UI$pageIndicator';
import { UI$text } from './components/UI$text';
import { Brush, GradientLine, GradientStop } from './vocabulary';
import { TransitionSpec } from './transition-spec';
import { ColorToken, CornerRadii, ImageSource, Point, SizeValue } from './value-types';

/**
 * Every knob of a text, an image, a badge, an avatar and a page indicator is a constructor argument the factory
 * mirrors, in the C# order (#2147). The transpiled factory hands them on by position, so a twin whose parameters stood
 * in another order would set one knob from another's value: each knob here gets a value no other one has, and each is
 * read back from the node.
 */
describe('text, media and status take every knob through their factory', () => {
  it("a text's five knobs reach the node, each from its own argument", () => {
    const runs = [{ content: 'Read ', color: null, mono: false }];
    const ink = (r: number) => new GradientStop(new ColorToken({ r, g: 0x40, b: 0x60, a: 255 }));
    const gradient = Brush.linear(new GradientLine(), [ink(0x20), ink(0xf0)]);
    const transition = new TransitionSpec(1, 120);
    const text = UI$text('x', null, null, null, null, false, false, null, 0, true, false, runs as never, gradient, transition);

    expect(text.italic).toBe(true);
    expect(text.excludeFromSemantics).toBe(false);
    expect(text.spans).toBe(runs);
    expect(text.gradient).toBe(gradient);
    expect(text.transition).toBe(transition);

    const hidden = UI$text('x', null, null, null, null, false, false, null, 0, false, true);
    expect(hidden.excludeFromSemantics).toBe(true);
    expect(hidden.italic).toBe(false);
  });

  it("an image's four knobs reach the node, and an image left alone is framed at its centre and its fit", () => {
    const radius = new CornerRadii(6, 6, 6, 6);
    const focal = new Point(0.2, 0.8);
    const image = UI$image(new ImageSource('a.png'), SizeValue.fixed(40), SizeValue.fixed(30), 'cover', '', new ImageSource('a-dark.png'), radius, focal, 2);

    expect(image.darkSource?.location).toBe('a-dark.png');
    expect(image.cornerRadius).toBe(radius);
    expect(image.focalPoint).toBe(focal);
    expect(image.zoom).toBe(2);

    const plain = UI$image(new ImageSource('a.png'), SizeValue.fixed(40), SizeValue.fixed(30));
    expect(plain.darkSource).toBeNull();
    expect(plain.focalPoint).toEqual({ x: 0.5, y: 0.5 });
    expect(plain.zoom).toBe(1);
  });

  it("a badge's three looks each come from their own argument, and an avatar and a page indicator take theirs", () => {
    const neutral = UI$badge(3, 99, 'destructive', null, true, false, false);
    expect([neutral.neutral, neutral.dot, neutral.ring]).toEqual([true, false, false]);
    const dot = UI$badge(0, 99, 'destructive', null, false, true, false);
    expect([dot.neutral, dot.dot, dot.ring]).toEqual([false, true, false]);
    const ring = UI$badge(3, 99, 'destructive', null, false, false, true);
    expect([ring.neutral, ring.dot, ring.ring]).toEqual([false, false, true]);

    const avatar = UI$avatar(null, 'medium', 'Ana', null, new ImageSource('ana.jpg'), 'online');
    expect(avatar.imageSource?.location).toBe('ana.jpg');
    expect(avatar.status).toBe('online');

    expect(UI$pageIndicator(3, 0, null, null, 'secondary').variant).toBe('secondary');
    expect(UI$pageIndicator(3, 0).variant).toBe('primary');
  });
});
