/**
 * A browser's 2D matrix for the specs: happy-dom has none. It reads the transforms a computed style writes, one after another,
 * and answers what the runtime asks of `DOMMatrixReadOnly`. A spec puts it there with `vi.stubGlobal`.
 */
export class TestMatrix {
  a = 1;
  b = 0;
  c = 0;
  d = 1;
  e = 0;
  f = 0;

  constructor(from: string | readonly number[] = []) {
    const at = typeof from === 'string' ? steps(from) : from;
    if (at.length === 6) [this.a, this.b, this.c, this.d, this.e, this.f] = at;
  }

  multiply({ a, b, c, d, e, f }: TestMatrix): TestMatrix {
    return new TestMatrix([
      this.a * a + this.c * b,
      this.b * a + this.d * b,
      this.a * c + this.c * d,
      this.b * c + this.d * d,
      this.a * e + this.c * f + this.e,
      this.b * e + this.d * f + this.f,
    ]);
  }

  inverse(): TestMatrix {
    const { a, b, c, d, e, f } = this;
    const by = a * d - b * c;
    return new TestMatrix([d, -b, -c, a, c * f - d * e, b * e - a * f].map((value) => value / by));
  }

  transformPoint({ x, y }: { x: number; y: number }): { x: number; y: number } {
    return { x: this.a * x + this.c * y + this.e, y: this.b * x + this.d * y + this.f };
  }
}

function steps(transforms: string): number[] {
  let all = new TestMatrix();
  for (const [, name, inside] of transforms.matchAll(/(\w+)\(([^)]*)\)/g)) {
    const [x, y] = inside.split(',').map((value) => Number.parseFloat(value));
    if (name === 'matrix') all = all.multiply(new TestMatrix(inside.split(',').map(Number)));
    else if (name === 'translate') all = all.multiply(new TestMatrix([1, 0, 0, 1, x, y ?? 0]));
    else if (name === 'scale') all = all.multiply(new TestMatrix([x, 0, 0, y ?? x, 0, 0]));
    else if (name === 'rotate') {
      const [cos, sin] = [Math.cos((x * Math.PI) / 180), Math.sin((x * Math.PI) / 180)];
      all = all.multiply(new TestMatrix([cos, sin, -sin, cos, 0, 0]));
    } else throw new Error(`${name} is not read here`);
  }
  return [all.a, all.b, all.c, all.d, all.e, all.f];
}
