import { compare as $eq$text$compare } from "../../utils/string-statics";

export function CodeCompletionRank$compare(score: number, key: string, label: string, otherScore: number, otherKey: string, otherLabel: string) {
    if (score !== otherScore) return otherScore - score | 0;
    let byKey = $eq$text$compare(key, otherKey, 'ordinal');
    return byKey !== 0 ? byKey : $eq$text$compare(label, otherLabel, 'ordinal');
}

