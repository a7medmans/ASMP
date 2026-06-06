/** Parses a positive integer id from a route param, with optional pathname fallback. */
export function parseRouteNumericId(
  raw: string | undefined,
  pathname: string | null | undefined,
  segment: string,
): number {
  if (raw) {
    const n = Number(raw);
    if (Number.isInteger(n) && n > 0) return n;
  }
  if (pathname) {
    const match = pathname.match(new RegExp(`/${segment}/(\\d+)(?:/|$)`));
    if (match?.[1]) {
      const n = Number(match[1]);
      if (Number.isInteger(n) && n > 0) return n;
    }
  }
  return NaN;
}
