import { CustomScrollView, SizeValue, Sliver } from "../runtime-exports";

export function UI$customScrollView(slivers: Sliver[], width?: SizeValue, height?: SizeValue, cacheExtent: number = 250) {
    return new CustomScrollView(slivers, { width: width, height: height, cacheExtent: cacheExtent });
}

