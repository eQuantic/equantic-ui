import { Color, ColorToken, LinearGradient } from "@equantic/runtime";

export function EmittedConfigs$downward() {
    return new LinearGradient(new ColorToken(Color.black), new ColorToken(Color.white), 'toRight', { direction: 'toBottom' });
}

