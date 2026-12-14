import { $ImageFitValue, Image } from "../runtime-exports";

export function UI$image(source: string, width: number, height: number, fit: $ImageFitValue = 'cover', label: string = '') {
    return new Image(source, width, height, fit, label);
}

