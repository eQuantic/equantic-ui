import { ListView, SizeValue, VisualNode } from "../runtime-exports";

export function UI$listView(count: number, itemExtent: number, itemBuilder: (value: number) => VisualNode, width?: SizeValue, height?: SizeValue) {
    return new ListView(count, itemExtent, itemBuilder, { width: width, height: height });
}

