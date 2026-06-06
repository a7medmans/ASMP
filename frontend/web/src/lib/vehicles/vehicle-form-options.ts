const CURRENT_YEAR = new Date().getFullYear();

export const MODEL_YEARS = Array.from(
  { length: CURRENT_YEAR - 1980 + 1 },
  (_, i) => CURRENT_YEAR - i,
);

export const OIL_INTERVAL_KM_OPTIONS = Array.from({ length: 10 }, (_, i) => (i + 1) * 1000);

export const OIL_INTERVAL_DAY_OPTIONS = [30, 60, 90, 120, 150, 180] as const;

export const DEFAULT_OIL_INTERVAL_KM = 5000;
export const DEFAULT_OIL_INTERVAL_DAYS = 60;
