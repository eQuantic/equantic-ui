import { $ImageFitValue, CornerRadii, Image, ImageSource, Point, SizeValue } from "../runtime-exports";

export function UI$image(source: ImageSource, width: SizeValue = SizeValue.$zero(), height: SizeValue = SizeValue.$zero(), fit: $ImageFitValue = 'cover', label: string = '', darkSource: ImageSource | null = null, cornerRadius: CornerRadii = CornerRadii.$zero(), focalPoint: Point | null = null, zoom: number = 1, aspectRatio: number = 0, key: string | null = null) {
    return new Image(source, width, height, fit, label, darkSource, cornerRadius, focalPoint, zoom, aspectRatio, { key: key });
}

