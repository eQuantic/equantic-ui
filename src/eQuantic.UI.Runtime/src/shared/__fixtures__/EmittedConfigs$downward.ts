import { $eq, Color, ColorToken, GradientLine, GradientStop, LinearGradient } from "@equantic/runtime";

export function EmittedConfigs$downward() {
    return $eq.withPatch(new LinearGradient(GradientLine.fromGradientDirection('toBottom'), $eq.held([GradientStop.fromColorToken(new ColorToken(Color.black)), GradientStop.fromColorToken(new ColorToken(Color.white))], '<>z__ReadOnlyArray`1[eQuantic.UI.Primitives.GradientStop]')), { clipTo: 'padding' });
}

