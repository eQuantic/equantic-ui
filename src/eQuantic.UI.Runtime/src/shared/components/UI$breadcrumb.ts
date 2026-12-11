import { Breadcrumb, Crumb, NavigationTheme, VisualNode } from "../runtime-exports";

export function UI$breadcrumb(crumbs: Crumb[], style: NavigationTheme | null = null, crumbBuilder: ((value: number) => VisualNode) | null = null) {
    return new Breadcrumb(crumbs, style, crumbBuilder);
}

