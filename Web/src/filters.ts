import type { Job } from "./models";
export interface Filters {
  query: string;
  location: string;
  mode: string;
  level: string;
}
export function filterJobs(jobs: Job[], filter: Filters, bookmarks?: number[]) {
  const term = filter.query.toLowerCase().trim();
  return jobs.filter(
    (j) =>
      (!bookmarks || bookmarks.includes(j.id)) &&
      [j.title, j.skills, j.company, j.description]
        .join(" ")
        .toLowerCase()
        .includes(term) &&
      (!filter.mode || filter.mode === j.mode) &&
      (!filter.level || filter.level === j.level) &&
      (!filter.location || filter.location === j.location),
  );
}
export function readBookmarks(value: string | null): number[] {
  try {
    const ids: unknown = JSON.parse(value || "[]");
    return Array.isArray(ids)
      ? ids.filter((id) => Number.isSafeInteger(id) && id > 0)
      : [];
  } catch {
    return [];
  }
}
