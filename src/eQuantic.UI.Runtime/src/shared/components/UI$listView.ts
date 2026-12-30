import { SizeValue, VisualNode } from "../runtime-exports";
import { ListView } from "./ListView";

export function UI$listView(count: number, itemExtent: number, itemBuilder: (value: number) => VisualNode, width: SizeValue = SizeValue.$zero(), height: SizeValue = SizeValue.$zero(), overscan: number = 3, key: string | null = null) {
    return new ListView(count, itemExtent, itemBuilder, width, height, overscan, { key: key });
}

