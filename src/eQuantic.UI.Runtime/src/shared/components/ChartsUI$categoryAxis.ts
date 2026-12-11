import { CategoryAxis } from "../runtime-exports";

export function ChartsUI$categoryAxis(Categories: string[], Title: string | null = null) {
    return new CategoryAxis(Categories, Title);
}

