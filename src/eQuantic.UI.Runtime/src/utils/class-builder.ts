/**
 * ClassBuilder - Fluent builder for combining CSS classes
 *
 * The twin of the C# `eQuantic.UI.Web.Styling.ClassBuilder`, member for member. Every C# `params` parameter is the array
 * it is there (#2852), so a page's call hands one.
 */
import { exception } from './exceptions';
import { hasNonWhiteSpace } from './white-space';

/** What a C# `params string?[]` hands. */
type Classes = readonly (string | null | undefined)[];

export class ClassBuilder {
  private readonly classes: string[] = [];
  private readonly added = new Set<string>();

  /** C# `ClassBuilder.Create()` and `Create(params string?[])`. */
  static create(initialClasses: Classes = []): ClassBuilder {
    return new ClassBuilder().add(initialClasses);
  }

  /** C#'s conversion to a string: `string css = ClassBuilder.Create("flex");`. */
  static toString(builder: ClassBuilder): string {
    return builder.build();
  }

  /** Adds each class once, in the order given: a null or a blank one adds nothing. */
  add(classes: Classes): this {
    for (const className of classes) {
      if (!hasNonWhiteSpace(className) || this.added.has(className)) continue;
      this.added.add(className);
      this.classes.push(className);
    }
    return this;
  }

  /** Adds the classes when the condition holds: `.when(isActive, ['bg-blue-600', 'text-white'])`. */
  when(condition: boolean, classes: Classes): this {
    return condition ? this.add(classes) : this;
  }

  /** Adds each class with a prefix, each one of a string that holds several: `.withPrefix('dark:', ['from-a via-b'])`
   * adds `dark:from-a dark:via-b`. */
  withPrefix(prefix: string | null, classes: Classes): this {
    for (const className of classes)
      if (hasNonWhiteSpace(className))
        for (const one of className.split(/[ \t\n\r]+/)) if (one.length > 0) this.add([(prefix ?? '') + one]);
    return this;
  }

  /** Adds the classes with the `hover:` prefix. */
  hover(classes: Classes): this {
    return this.withPrefix('hover:', classes);
  }

  /** Adds the classes with the `focus:` prefix. */
  focus(classes: Classes): this {
    return this.withPrefix('focus:', classes);
  }

  /** Adds the classes with the `active:` prefix. */
  active(classes: Classes): this {
    return this.withPrefix('active:', classes);
  }

  /** Adds the classes with the `focus-within:` prefix. */
  focusWithin(classes: Classes): this {
    return this.withPrefix('focus-within:', classes);
  }

  /** Adds the classes with the `placeholder:` prefix. */
  placeholder(classes: Classes): this {
    return this.withPrefix('placeholder:', classes);
  }

  /** Adds the classes with the `visited:` prefix. */
  visited(classes: Classes): this {
    return this.withPrefix('visited:', classes);
  }

  /** Adds the classes with the `disabled:` prefix. */
  disabled(classes: Classes): this {
    return this.withPrefix('disabled:', classes);
  }

  /** Adds the classes with the `odd:` prefix. */
  odd(classes: Classes): this {
    return this.withPrefix('odd:', classes);
  }

  /** Adds the classes with the `even:` prefix. */
  even(classes: Classes): this {
    return this.withPrefix('even:', classes);
  }

  /** Adds the classes with the `first:` prefix. */
  first(classes: Classes): this {
    return this.withPrefix('first:', classes);
  }

  /** Adds the classes with the `last:` prefix. */
  last(classes: Classes): this {
    return this.withPrefix('last:', classes);
  }

  /** Adds the classes with the `before:` prefix. */
  before(classes: Classes): this {
    return this.withPrefix('before:', classes);
  }

  /** Adds the classes with the `after:` prefix. */
  after(classes: Classes): this {
    return this.withPrefix('after:', classes);
  }

  /** Adds the classes with the `group-hover:` prefix. */
  groupHover(classes: Classes): this {
    return this.withPrefix('group-hover:', classes);
  }

  /** Adds the classes with the `dark:` prefix. */
  dark(classes: Classes): this {
    return this.withPrefix('dark:', classes);
  }

  /** Adds the classes with the `sm:` prefix. */
  sm(classes: Classes): this {
    return this.withPrefix('sm:', classes);
  }

  /** Adds the classes with the `md:` prefix. */
  md(classes: Classes): this {
    return this.withPrefix('md:', classes);
  }

  /** Adds the classes with the `lg:` prefix. */
  lg(classes: Classes): this {
    return this.withPrefix('lg:', classes);
  }

  /** Adds the classes with the `xl:` prefix. */
  xl(classes: Classes): this {
    return this.withPrefix('xl:', classes);
  }

  /** Adds the classes with the `2xl:` prefix. */
  xl2(classes: Classes): this {
    return this.withPrefix('2xl:', classes);
  }

  /** The classes in one string, a space between two. */
  build(): string {
    return this.classes.join(' ');
  }

  toString(): string {
    return this.build();
  }
}

/** C# `ClassBuilderExtensions.JoinClasses`: the strings that hold something, a space between two, and a null list refused
 * by the name LINQ gives it there. */
export function joinClasses(classes: Classes | null): string {
  if (classes == null) throw exception('System.ArgumentNullException', "Value cannot be null. (Parameter 'source')");
  return classes.filter(hasNonWhiteSpace).join(' ');
}

/** C# `ClassBuilderExtensions.WhenClass`: `className` when the condition holds, else `fallback`. */
export function whenClass(condition: boolean, className: string | null, fallback: string | null = null): string | null {
  return condition ? className : fallback;
}
