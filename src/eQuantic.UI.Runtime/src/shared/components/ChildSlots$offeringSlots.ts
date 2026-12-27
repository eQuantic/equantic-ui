import { VisualNode } from "../runtime-exports";
import { count as $eq$collections$count } from "../../utils/collections";
import { NodeSlots } from "./NodeSlots";

export function ChildSlots$offeringSlots(child: VisualNode, options: VisualNode | null, notes: VisualNode[]) {
    let offered: any; 
    return $eq$collections$count(notes) === 0 ? NodeSlots.two(child, options) : (offered = options) != null ? NodeSlots.listed([child, offered, ...notes]) : NodeSlots.listed([child, ...notes]);
}

