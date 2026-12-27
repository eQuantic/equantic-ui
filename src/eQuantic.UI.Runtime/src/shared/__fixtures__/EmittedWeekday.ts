import { hash as $eq$hash$of } from "../../utils/hash";

export class EmittedWeekday {
    constructor(first: string | null) {
        this.first = null;
        this.first = first;
    }

    first!: string | null;

    get start(): number {
        let day: any; 
        return (day = this.first) != null ? (({ 'sunday': 0, 'monday': 1, 'tuesday': 2, 'wednesday': 3, 'thursday': 4, 'friday': 5, 'saturday': 6 } as Record<string, number>)[day] ?? day) : 1;
    }

    get hash(): number {
        let day: any; 
        return (day = this.first) != null ? $eq$hash$of((({ 'sunday': 0, 'monday': 1, 'tuesday': 2, 'wednesday': 3, 'thursday': 4, 'friday': 5, 'saturday': 6 } as Record<string, number>)[day] ?? day)) : 0;
    }

    of(number: number) {
        return (({ 0: 'sunday', 1: 'monday', 2: 'tuesday', 3: 'wednesday', 4: 'thursday', 5: 'friday', 6: 'saturday' } as Record<string, string>)[number] ?? number);
    }

    toString(): string {
        return 'eQuantic.UI.Web.Tests.Fixtures.EmittedWeekday';
    }
}

