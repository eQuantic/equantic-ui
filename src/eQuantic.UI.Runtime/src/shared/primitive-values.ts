/**
 * Client twins of the Primitives VALUE types a page can name.
 *
 * eqc routes the whole `eQuantic.UI.Primitives` namespace to `@equantic/runtime` implicitly, so
 * naming one of these in a page emits an import of that name. Without a twin the page dies at
 * hydration on "does not provide an export named 'X'" while SSR keeps answering 200 with correct
 * markup — the failure `RouteValues` shipped with, and the reason `primitives-exports.spec.ts`
 * exists.
 *
 * These are the ones a page reaches for on its own: a picked photo, a location fix, a network
 * reading, a motion sample, a spring. Shapes only — the behaviour lives on the capability
 * interfaces, which are resolved by name and never imported.
 */

import { toBase64String } from '../utils/convert-encoding';
import {
  int64Text,
  throwIfNegative,
  throwIfNegativeOrZero,
  throwIfNull,
  throwIfNullOrEmpty,
  throwIfNullOrWhiteSpace,
} from '../utils/guards';
import { valueTwins } from './value-twins';
import { endsWith } from '../utils/string-search';
import type { HydrationSpec } from '../utils/hydrate';
import type { CurveValue } from './nodes';
import { NO_CURVE } from './value-types';
import type { PasskeyOutcomeValue, UploadRefusalValue } from './enums.generated';

/** The C# `ImageData` — a picture the user chose, as bytes plus what they are. */
export class ImageData {
  constructor(
    readonly bytes: Uint8Array,
    readonly mimeType: string,
    readonly width = 0,
    readonly height = 0,
    readonly name: string | null = null,
  ) {}

  /** How big the file is. Useful before deciding to upload it. */
  get byteCount(): number {
    return this.bytes.length;
  }

  /** The bytes as an `Image` source (C# `ImageData.ToDataUri`). */
  toDataUri(): string {
    return `data:${this.mimeType};base64,${toBase64String(this.bytes)}`;
  }
}

/**
 * The C# `FileFilter` — one entry of a picker's format list: the label a person reads and the
 * extensions it stands for, without the dot. C# takes the extensions as `params`, and eqc passes each
 * one as an argument of its own, so they are gathered here as C# gathers them.
 */
export class FileFilter {
  readonly extensions: readonly string[];

  constructor(
    readonly label: string,
    ...extensions: string[]
  ) {
    this.extensions = extensions;
  }
}

/** The C# `GeoLocation` — one position fix, with how much to trust it. */
export class GeoLocation {
  constructor(
    readonly latitude: number,
    readonly longitude: number,
    readonly accuracyMeters: number,
  ) {}

  /** C# `default(GeoLocation)`. */
  static $zero(): GeoLocation {
    return new GeoLocation(0, 0, 0);
  }
}

/** The C# `MotionVector` — one axis triple, of singles: a sensor's double is rounded here, as `Point` rounds a DOM's. */
export class MotionVector {
  readonly x: number;
  readonly y: number;
  readonly z: number;

  constructor(x: number, y: number, z: number) {
    this.x = Math.fround(x);
    this.y = Math.fround(y);
    this.z = Math.fround(z);
  }

  /** C# `default(MotionVector)`. */
  static $zero(): MotionVector {
    return new MotionVector(0, 0, 0);
  }
}

/** The C# `MotionReading` — the accelerometer and gyroscope, fused by the platform. */
export class MotionReading {
  constructor(
    readonly acceleration: MotionVector,
    readonly gravity: MotionVector,
    readonly rotationRate: MotionVector,
  ) {}

  /** C# `default(MotionReading)`. */
  static $zero(): MotionReading {
    return new MotionReading(MotionVector.$zero(), MotionVector.$zero(), MotionVector.$zero());
  }
}

/**
 * The C# `NetworkState` — reachable or not, and through what. `kind` is the `NetworkKind` enum as
 * its wire string ('none' | 'wifi' | 'cellular' | 'wired' | 'other').
 */
export class NetworkState {
  constructor(
    readonly online: boolean,
    readonly kind: string,
  ) {}

  static readonly offline = new NetworkState(false, 'none');

  /** C# `default(NetworkState)`: offline. */
  static $zero(): NetworkState {
    return new NetworkState(false, 'none');
  }
}

/**
 * The C# `PasskeyResult` — how a passkey ceremony ended, and on success the credential as the
 * relying party's Web Authentication JSON. `outcome` is the `PasskeyOutcome` enum as its wire string,
 * and `'unavailable'`, the enum's zero, is what a result nobody filled in reads as.
 */
export class PasskeyResult {
  constructor(
    readonly outcome: PasskeyOutcomeValue = 'unavailable',
    readonly credential: string | null = null,
  ) {}

  /** C# `default(PasskeyResult)`: unavailable, with no credential. */
  static $zero(): PasskeyResult {
    return new PasskeyResult();
  }
}

/** The C# `SpringSpec` — a spring by its physics, not by a duration. */
export class SpringSpec {
  constructor(
    readonly stiffness: number,
    readonly damping: number,
    readonly mass: number,
  ) {}

  static readonly default = new SpringSpec(380, 34, 1);

  /** C# `default(SpringSpec)`. */
  static $zero(): SpringSpec {
    return new SpringSpec(0, 0, 0);
  }
}

/** The C# `MotionSpec` — a duration and the curve it runs on, the curve's own data (`Curve.standard`
 * is `{ x1: 0.2…, y1: 0, x2: 0, y2: 1 }`). It was declared a preset NAME until #518, a shape no C#
 * `MotionSpec` has. The design system's motion roles (`Motion.press` …) are instances of it. */
export class MotionSpec {
  constructor(
    readonly durationMs: number,
    readonly curve: CurveValue,
  ) {}

  /** C# `default(MotionSpec)`. */
  static $zero(): MotionSpec {
    return new MotionSpec(0, NO_CURVE);
  }
}

/**
 * The C# `WindowSizeClasses` — the two thresholds and the classification, so a page can ask the
 * same question the adaptive nodes ask.
 */
export class WindowSizeClasses {
  static readonly mediumMinDp = 600;
  static readonly expandedMinDp = 840;

  /** 'compact' | 'medium' | 'expanded' — the `WindowSizeClass` enum as its wire string. */
  static fromWidth(dp: number): string {
    if (dp >= WindowSizeClasses.expandedMinDp) return 'expanded';
    if (dp >= WindowSizeClasses.mediumMinDp) return 'medium';
    return 'compact';
  }
}

/**
 * The C# `ServerTopic<T>` — a topic's name, and the hydration spec of what it carries. `T` is erased
 * here, so eqc passes its spec after the name (`[HydratesTypeArgument]`), the one a Server Action's
 * result is revived with, and `IServerEvents` revives every payload published to the topic with it.
 * Null where the payload needs no revival. Two topics are equal when their names and specs are, as two
 * C# topics are when their names and payload types are.
 */
export class ServerTopic {
  constructor(
    readonly name: string,
    readonly spec: HydrationSpec | null = null,
  ) {
    // `ArgumentException.ThrowIfNullOrEmpty(name)`, as the C# constructor refuses it.
    throwIfNullOrEmpty(name, 'name');
  }

  toString(): string {
    return this.name;
  }

  /** Where a topic that crossed the wire keeps the spec it revives with (`hydrate`). */
  static readonly $typeArguments = ['spec'] as const;
}

/**
 * The C# `ServerConnection` — where the page's connection to the server's events stands, as the
 * `ServerConnectionState` enum's wire string ('disconnected' | 'connecting' | 'connected' |
 * 'reconnecting'), and the id of the last event received.
 */
export class ServerConnection {
  constructor(
    readonly state: string = 'disconnected',
    readonly lastEventId: string | null = null,
  ) {}

  static readonly disconnected = new ServerConnection();

  /** C# `default(ServerConnection)`: disconnected, no event received. */
  static $zero(): ServerConnection {
    return new ServerConnection();
  }
}

/** The C# `ServerTopicRefusal` — a topic the server did not bind, and why, as the
 * `ServerTopicRefusalReason` enum's wire string ('forbidden' | 'unknown' | 'limitReached' | 'failed'). */
export class ServerTopicRefusal {
  readonly topic: string;
  readonly reason: string;

  constructor(topic: string | null = null, reason = 'forbidden') {
    this.topic = topic as string;
    this.reason = reason;
  }

  /** C# `default(ServerTopicRefusal)`: no topic, and the enum's first reason. */
  static $zero(): ServerTopicRefusal {
    return new ServerTopicRefusal();
  }
}

/**
 * The C# `UploadPolicy` — a kind of file the app takes from a person: its name, the formats it
 * accepts (empty for any file) and the largest file it takes, a `long` and so a BigInt here. The page
 * reads it to say what it accepts; the server holds every upload to it. It is a declaration rather than
 * a value, a class in C#, so two policies are equal when they are the same object.
 */
export class UploadPolicy {
  constructor(
    readonly name: string,
    readonly filters: readonly FileFilter[],
    readonly maxSize: bigint,
    readonly requireSignedIn = false,
  ) {
    // As the C# constructor refuses them, in its order.
    throwIfNullOrWhiteSpace(name, 'name');
    throwIfNull(filters, 'filters');
    throwIfNegativeOrZero(maxSize, 'maxSize', int64Text);
  }

  /**
   * Whether the policy accepts a file of this name: any file without filters, otherwise one whose name
   * ENDS in one of its extensions, compared without case, a leading dot in a filter read as absent. The
   * C# `Accepts`, which the server asks too.
   */
  accepts(fileName: string): boolean {
    throwIfNull(fileName, 'fileName');
    if (this.filters.length === 0) return true;
    for (const filter of this.filters)
      for (const extension of filter.extensions) {
        const bare = trimDots(extension);
        if (bare.length > 0 && endsWith(fileName, '.' + bare, 'ordinalIgnoreCase')) return true;
      }
    return false;
  }

  /**
   * The rule the policy refuses a file of this name and size by, or null when it accepts it: a format it
   * does not name first, then a size past its largest. A value, which the page says in its culture with
   * the SDK's words (`SdkStrings.uploadRefused`), as the server does. The C# `RefusalOf`.
   */
  refusalOf(fileName: string, size: bigint): UploadRefusalValue | null {
    if (!this.accepts(fileName)) return 'format';
    if (size > this.maxSize) return 'size';
    return null;
  }
}

/** `string.TrimStart('.')`. */
function trimDots(text: string): string {
  let start = 0;
  while (start < text.length && text[start] === '.') start++;
  return text.slice(start);
}

/**
 * The C# `UploadedFile` — a file a person uploaded, as the page knows it: the id the server gave the
 * upload, its name, type, size (a `long`, a BigInt here) and the name of its policy. A Server Action
 * that takes one is handed the id, and the server answers the rest from its own record. Reading the
 * content and deleting it are the server's (`[ServerOnly]`), so this twin has neither.
 */
export class UploadedFile {
  constructor(
    readonly id: string,
    readonly name: string,
    readonly mimeType: string,
    readonly size: bigint,
    readonly policy: string,
  ) {
    // As the C# constructor refuses them, in its order.
    throwIfNullOrWhiteSpace(id, 'id');
    throwIfNull(name, 'name');
    throwIfNull(mimeType, 'mimeType');
    throwIfNegative(size, 'size', int64Text);
    throwIfNull(policy, 'policy');
  }
}

/** The twins of the vocabulary's records and structs: each hashes by its members, as `equals`
 * compares it (`ValueTwinHashTests` holds this list to the C#). */
valueTwins({
  FileFilter,
  ImageData,
  GeoLocation,
  MotionVector,
  MotionReading,
  NetworkState,
  PasskeyResult,
  SpringSpec,
  MotionSpec,
  ServerTopic,
  ServerConnection,
  ServerTopicRefusal,
});
