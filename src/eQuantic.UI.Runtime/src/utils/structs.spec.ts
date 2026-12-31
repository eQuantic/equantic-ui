import { describe, expect, it } from 'vitest';
import { boundDelegate } from './delegates';
import { boxStruct, isStructBox, ownStruct, structOf } from './structs';

class Cell {
  constructor(public n: number) {}

  static $zero(): Cell {
    return new Cell(0);
  }

  $clone(): Cell {
    return new Cell(this.n);
  }

  step(): number {
    return ++this.n;
  }
}

class Node {
  n = 1;
}

describe('a struct where its type is not known (#3363)', () => {
  it('is copied before it is written, and nothing else is', () => {
    const cell = new Cell(1);
    const own = ownStruct(cell);
    own.n = 9;
    expect([cell.n, own.n]).toEqual([1, 9]);
    const node = new Node();
    expect(ownStruct(node)).toBe(node);
    for (const plain of [1, 'a', null, undefined]) expect(ownStruct(plain)).toBe(plain);
  });

  it('is one object once it is in a box, which every write is made into', () => {
    const cell = new Cell(1);
    const box = boxStruct(cell);
    expect(box).not.toBe(cell);
    expect(ownStruct(box)).toBe(box);
    expect(boxStruct(box)).toBe(box);
    expect([isStructBox(cell), isStructBox(box)]).toEqual([false, true]);
    const node = new Node();
    expect(boxStruct(node)).toBe(node);
    expect(isStructBox(node)).toBe(false);
    for (const plain of [1, 'a', null, undefined]) expect(boxStruct(plain)).toBe(plain);
  });

  it('is a struct again out of its box', () => {
    const box = boxStruct(new Cell(1));
    const out = structOf(box);
    expect(out).not.toBe(box);
    expect(isStructBox(out)).toBe(false);
    expect(structOf(out)).toBe(out);
  });

  it('has a delegate made over the box it is in, and over a box of its own where it is in none', () => {
    const cell = new Cell(1);
    expect(boundDelegate(cell, cell.step, true)()).toBe(2);
    expect(cell.n).toBe(1);
    const box = boxStruct(cell);
    const step = boundDelegate(box, box.step, true);
    expect(boundDelegate(box, box.step, true)).toBe(step);
    expect([step(), box.n]).toEqual([2, 2]);
  });
});
