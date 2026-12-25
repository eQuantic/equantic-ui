import { $ImageFitValue, CornerRadii, Image, Point } from "../runtime-exports";

export function UI$image(source: string, width: number, height: number, fit: $ImageFitValue = 'cover', label: string = '', darkSource: string | null = null, cornerRadius: CornerRadii = CornerRadii.$zero(), focalPoint: Point | null = null, zoom: number = 1, key: string | null = null) {
    return new Image(source, width, height, fit, label, darkSource, cornerRadius, focalPoint, zoom, { key: key });
}

