export abstract class Simulation {
    constructor() {}

    abstract x(time: number): number;
    abstract dx(time: number): number;
    abstract isDone(time: number): boolean;

    toString(): string {
        return 'eQuantic.UI.Primitives.Simulation';
    }
}

