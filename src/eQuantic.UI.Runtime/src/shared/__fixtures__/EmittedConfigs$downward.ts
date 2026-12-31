import { Color, ColorToken, GradientLine, GradientStop, LinearGradient } from "@equantic/runtime";
import { held as $eq$held } from "../../utils/marks";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export function EmittedConfigs$downward() {
    return $eq$withPatch(new LinearGradient(GradientLine.fromGradientDirection('toBottom'), $eq$held([GradientStop.fromColorToken(new ColorToken(Color.black)), GradientStop.fromColorToken(new ColorToken(Color.white))], '<>z__ReadOnlyArray`1[eQuantic.UI.Primitives.GradientStop]')), { clipTo: 'padding' });
}

