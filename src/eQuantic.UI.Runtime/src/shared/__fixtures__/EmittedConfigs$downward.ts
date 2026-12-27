import { $eq$withPatch } from "../../semantics/core";
import { Color, ColorToken, GradientLine, GradientStop, LinearGradient } from "@equantic/runtime";

export function EmittedConfigs$downward() {
    return $eq$withPatch(new LinearGradient(GradientLine.fromGradientDirection('toBottom'), [GradientStop.fromColorToken(new ColorToken(Color.black)), GradientStop.fromColorToken(new ColorToken(Color.white))]), { clipTo: 'padding' });
}

