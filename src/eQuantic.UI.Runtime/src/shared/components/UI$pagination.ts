import { NavigationTheme } from "../runtime-exports";
import { Pagination } from "./Pagination";

export function UI$pagination(pageCount: number, currentPage: number, onChanged: ((int: number) => void) | null = null, style: NavigationTheme | null = null, key: string | null = null) {
    return new Pagination(pageCount, currentPage, onChanged, style, { key: key });
}

