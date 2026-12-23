import { MotionSpec, VisualNode } from "../runtime-exports";
import { FlightPath } from "./FlightPath";
import { HeroPlaceholder } from "./HeroPlaceholder";
import { HeroShuttle } from "./HeroShuttle";
import { Hero } from "../hero-node";

export function UI$hero(tag: string, child: VisualNode, motion: MotionSpec | null = null, path: FlightPath | null = null, shuttle: ((value: HeroShuttle) => VisualNode) | null = null, placeholder: ((value: HeroPlaceholder) => VisualNode) | null = null, key: string | null = null) {
    return Object.assign(new Hero(tag, child, motion, path, shuttle, placeholder), { key: key });
}

