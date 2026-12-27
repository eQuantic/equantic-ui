import { Color, ColorToken, LinearGradient } from "@equantic/runtime";
import { withPatch as $eq$withPatch } from "../../utils/with-patch";

export function EmittedConfigs$downward() {
    return $eq$withPatch(new LinearGradient(new ColorToken(Color.black), new ColorToken(Color.white)), { direction: 'toBottom' });
}

