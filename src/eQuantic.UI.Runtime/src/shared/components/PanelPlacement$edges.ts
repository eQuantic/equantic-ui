export function PanelPlacement$edges(height: number, at: number): [number, number] {
    return at >= height ? [0, at] : [at, at];
}

