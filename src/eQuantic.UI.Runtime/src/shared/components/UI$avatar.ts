import { $SizeVariantValue, BadgeTheme, ImageSource, VisualNode } from "../runtime-exports";
import { Avatar } from "./Avatar";

export function UI$avatar(child: VisualNode | null = null, size: $SizeVariantValue = 'medium', name: string | null = null, style: BadgeTheme | null = null, imageSource: ImageSource | null = null, status: string = 'none', key: string | null = null) {
    return new Avatar(child, size, name, style, imageSource, status, { key: key });
}

