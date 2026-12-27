import { NavigationTheme, VisualNode } from "../runtime-exports";
import { Breadcrumb } from "./Breadcrumb";
import { Crumb } from "./Crumb";

export function UI$breadcrumb(crumbs: Crumb[], style: NavigationTheme | null = null, crumbBuilder: ((value: number) => VisualNode) | null = null, key: string | null = null) {
    return new Breadcrumb(crumbs, style, crumbBuilder, { key: key });
}

