import test from "node:test";
import assert from "node:assert/strict";
import { filterJobs, readBookmarks } from "./src/filters.ts";
test("Filters combine the shortlist with normalized skill and location search", () => {
  const roles = [
    { id: 1, title: "Engineer", skills: "Dart", location: "Cairo" },
    { id: 2, skills: "Dart", location: "Giza" },
  ];
  const filter = { query: " dArT ", location: "Cairo" };
  assert.deepEqual(filterJobs(roles, filter), [roles[0]]);
  assert.deepEqual(filterJobs(roles, filter, [2]), []);
});
test("Malformed and stale bookmarks cannot break navigation", () => {
  assert.deepEqual(readBookmarks("{"), []);
  assert.deepEqual(readBookmarks('{"id":2}'), []);
  assert.deepEqual(readBookmarks('[1,null,0,"3"]'), [1]);
});
