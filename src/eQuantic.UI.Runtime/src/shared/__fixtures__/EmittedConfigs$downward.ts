import { Color, ColorToken, GradientLine, GradientStop, LinearGradient } from "@equantic/runtime";

export function EmittedConfigs$downward() {
    return new LinearGradient(GradientLine.fromGradientDirection('toBottom'), [GradientStop.fromColorToken(new ColorToken(Color.black)), GradientStop.fromColorToken(new ColorToken(Color.white))], { clipTo: 'padding' });
}

