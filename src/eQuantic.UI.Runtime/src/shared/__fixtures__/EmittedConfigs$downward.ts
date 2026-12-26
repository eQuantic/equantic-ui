import { $eq, Color, ColorToken, LinearGradient } from "@equantic/runtime";

export function EmittedConfigs$downward() {
    return $eq.withPatch(new LinearGradient(new ColorToken(Color.black), new ColorToken(Color.white)), { direction: 'toBottom' });
}

