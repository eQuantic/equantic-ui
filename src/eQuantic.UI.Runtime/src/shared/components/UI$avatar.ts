import { $SizeVariantValue, Avatar, BadgeTheme, VisualNode } from "../runtime-exports";

export function UI$avatar(child: VisualNode | null = null, size: $SizeVariantValue = 'medium', name: string | null = null, style: BadgeTheme | null = null) {
    return new Avatar(child, size, name, style);
}

