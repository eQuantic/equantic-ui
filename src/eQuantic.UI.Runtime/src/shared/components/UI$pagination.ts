import { NavigationTheme, Pagination } from "../runtime-exports";

export function UI$pagination(pageCount: number, currentPage: number, onChanged: ((int: number) => void) | null = null, style: NavigationTheme | null = null) {
    return new Pagination(pageCount, currentPage, onChanged, style);
}

