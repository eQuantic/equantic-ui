import { describe, expect, it } from 'vitest';
import { back, hand, take } from './handed-starts';

/** What eqc writes for a base whose constructor reads what a derived type supplies (#2772). */
class Shell {
  slug: string;
  constructor(inside?: () => unknown) {
    take(this, new.target, Shell);
    inside?.();
    this.slug = `${this.title}`;
  }
  get title(): unknown {
    return 'none';
  }
}

class Home extends Shell {
  declare $title: string;
  override get title(): unknown {
    return this.$title;
  }
  constructor(title = 'home', inside?: () => unknown) {
    const handed = hand(Home, function (this: unknown) {
      (this as Home).$title = title;
    });
    try {
      super(inside);
    } finally {
      back(handed);
    }
  }
}

class Inner extends Home {
  declare $title$Inner: string;
  override get title(): unknown {
    return `${this.$title$Inner}/${this.$title}`;
  }
  constructor(title = 'inner', inside?: () => unknown) {
    const handed = hand(Inner, function (this: unknown) {
      (this as Inner).$title$Inner = title;
    });
    try {
      super('outer', inside);
    } finally {
      back(handed);
    }
  }
}

/** A type between with nothing to start hands nothing. */
class Plain extends Home {}

class Bottom extends Plain {
  declare $title$Bottom: string;
  override get title(): unknown {
    return `${this.$title$Bottom}<${this.$title}`;
  }
  constructor() {
    const handed = hand(Bottom, function (this: unknown) {
      (this as Bottom).$title$Bottom = 'bottom';
    });
    try {
      super();
    } finally {
      back(handed);
    }
  }
}

const fails = (): never => {
  throw new Error('stopped');
};

describe('the first values a derived type hands to its base', () => {
  it('are written before the base reads them, at every level', () => {
    expect(new Shell().slug).toBe('none');
    expect(new Home().slug).toBe('home');
    expect(new Inner().slug).toBe('inner/outer');
    expect(new Bottom().slug).toBe('bottom<home');
  });

  it('are each instance’s own, whatever is built meanwhile', () => {
    const built: string[] = [];
    const inside = (): void => {
      built.push(new Home('nested').slug, new Shell().slug, new Inner('in').slug);
    };

    expect(new Home('outside', inside).slug).toBe('outside');
    expect(built).toEqual(['nested', 'none', 'in/outer']);
  });

  it('wait for their own instance while an argument of the call builds another', () => {
    class Holding extends Shell {
      declare $title: string;
      override get title(): unknown {
        return this.$title;
      }
      constructor(build: () => string) {
        const handed = hand(Holding, function (this: unknown) {
          (this as Holding).$title = 'holding';
        });
        try {
          const seen = build();
          super(() => seen);
        } finally {
          back(handed);
        }
      }
    }

    expect(new Holding(() => new Home('argument').slug + new Shell().slug).slug).toBe('holding');
  });

  it('leave nothing behind when the construction stops', () => {
    expect(() => new Inner('lost', fails)).toThrow('stopped');
    class Early extends Home {
      constructor() {
        const handed = hand(Early, () => {
          throw new Error('written on another instance');
        });
        try {
          super(fails());
        } finally {
          back(handed);
        }
      }
    }
    expect(() => new Early()).toThrow('stopped');

    expect(new Shell().slug).toBe('none');
    expect(new Inner().slug).toBe('inner/outer');
  });
});
