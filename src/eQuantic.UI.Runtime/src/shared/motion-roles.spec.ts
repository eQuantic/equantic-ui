/**
 * `MotionRoles`, the twin of the roles a theme states (#1561), as `ThemeMotionRolesTests` holds the C# side: the design
 * system's own where a theme says nothing, laid over a theme by `with`, and read back from the bridge's payload.
 */

import { describe, expect, it } from 'vitest';
import { Curve, Motion, MotionRoles, photonTheme } from './design-system.generated';
import { IAppTheme } from './interface-defaults';
import { MotionSpec } from './primitive-values';
import { materializeTheme, type ThemeData } from './theme-bridge';
import photonData from './theme-bridge.photon.json';
import { AppThemeExtensions } from './theme-slots';
import type { AppTheme } from './value-types';

/** `theme.With(motion: roles)`: the slots and the scale before it left null. */
const withMotion = (theme: AppTheme, roles: MotionRoles): AppTheme =>
  (AppThemeExtensions.with as (...args: unknown[]) => AppTheme)(theme, ...Array<null>(20).fill(null), roles);

describe('the motion roles a theme states', () => {
  const quick = new MotionRoles({ flight: new MotionSpec(120, Curve.decelerate) });

  it("are the design system's own where it states none", () => {
    expect(photonTheme.motionRoles).toBe(MotionRoles.default);
    expect(MotionRoles.default.flight).toBe(Motion.flight);
    expect(new MotionRoles({}).flight).toBe(Motion.flight);
    expect(IAppTheme.motionRoles(photonTheme)).toBe(MotionRoles.default);
  });

  it('are laid over a theme whole, and kept through a further with', () => {
    const theme = withMotion(photonTheme, quick);

    expect(theme.motionRoles).toBe(quick);
    expect(AppThemeExtensions.with(theme).motionRoles).toBe(quick);
    expect(AppThemeExtensions.with(photonTheme).motionRoles).toBe(MotionRoles.default);
    expect(theme.background).toBe(photonTheme.background);
  });

  it('cross the bridge where the theme states its own, equal to the ones C# holds', () => {
    const data = photonData as unknown as ThemeData;

    expect(materializeTheme(data).motionRoles).toBe(MotionRoles.default);
    // What `ThemeBridge.SerializeJson` writes for MaterialTheme.
    const material = materializeTheme({ ...data, motionRoles: { flight: [500, 0.2, 0, 0, 1] } });
    expect(material.motionRoles).toEqual(new MotionRoles({ flight: new MotionSpec(500, Curve.standard) }));
  });
});
