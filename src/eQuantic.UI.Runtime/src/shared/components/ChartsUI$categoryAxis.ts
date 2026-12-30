import { CategoryAxis } from "./CategoryAxis";

export function ChartsUI$categoryAxis(Categories$: string[], Title$: string | null = null) {
    return new CategoryAxis(Categories$, Title$);
}

