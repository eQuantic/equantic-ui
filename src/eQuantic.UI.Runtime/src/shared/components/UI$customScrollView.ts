import { SizeValue } from "../runtime-exports";
import { CustomScrollView } from "./CustomScrollView";
import { Sliver } from "./Sliver";

export function UI$customScrollView(slivers: Sliver[], width: SizeValue = SizeValue.$zero(), height: SizeValue = SizeValue.$zero(), cacheExtent: number = 250, key: string | null = null) {
    return new CustomScrollView(slivers, { width: width, height: height, cacheExtent: cacheExtent, key: key });
}

