export type PlateScript = "ar" | "en";

/** أحرف اللوحات السعودية الشائعة */
export const ARABIC_PLATE_LETTERS = [
  "ا",
  "ب",
  "ح",
  "د",
  "ر",
  "س",
  "ص",
  "ط",
  "ع",
  "ق",
  "ك",
  "ل",
  "م",
  "ن",
  "ه",
  "و",
  "ى",
  "ي",
] as const;

/** أحرف إنجليزية (بدون I/O/Q لتقليل اللبس) */
export const ENGLISH_PLATE_LETTERS = "ABCDEFGHJKLMNPRSTUVWXYZ".split("");

export const PLATE_LETTER_SLOTS = 3;
export const PLATE_DIGIT_SLOTS = 4;

export type PlateParts = {
  letters: string[];
  digits: string[];
  script: PlateScript;
};

export function detectPlateScript(letter: string): PlateScript {
  if (/[\u0600-\u06FF]/.test(letter)) return "ar";
  if (/[A-Za-z]/.test(letter)) return "en";
  return "ar";
}

export function parsePlateNumber(value: string): PlateParts {
  const letters: string[] = [];
  const digits: string[] = [];

  for (const ch of value.replace(/\s+/g, "")) {
    if (/[0-9٠-٩]/.test(ch)) {
      const d = ch.replace(/[٠-٩]/g, (c) => String("٠١٢٣٤٥٦٧٨٩".indexOf(c)));
      digits.push(d);
    } else if (/[\u0600-\u06FFA-Za-z]/.test(ch)) {
      letters.push(ch);
    }
  }

  const script =
    letters.length > 0 ? detectPlateScript(letters[0]) : ("ar" as PlateScript);

  return {
    letters: [...letters.slice(0, PLATE_LETTER_SLOTS), ...Array(PLATE_LETTER_SLOTS).fill("")].slice(
      0,
      PLATE_LETTER_SLOTS,
    ),
    digits: [...digits.slice(0, PLATE_DIGIT_SLOTS), ...Array(PLATE_DIGIT_SLOTS).fill("")].slice(
      0,
      PLATE_DIGIT_SLOTS,
    ),
    script,
  };
}

export function formatPlateNumber(parts: Pick<PlateParts, "letters" | "digits">): string {
  const letters = parts.letters.filter(Boolean).join(" ");
  const digits = parts.digits.filter(Boolean).join("");
  if (!letters && !digits) return "";
  if (!letters) return digits;
  if (!digits) return letters;
  return `${letters} ${digits}`;
}

export function isPlateValid(parts: Pick<PlateParts, "letters" | "digits">): boolean {
  const letterCount = parts.letters.filter(Boolean).length;
  const digitCount = parts.digits.filter(Boolean).length;
  return letterCount >= 1 && digitCount >= 1;
}

export function plateLettersForScript(script: PlateScript): readonly string[] {
  return script === "ar" ? ARABIC_PLATE_LETTERS : ENGLISH_PLATE_LETTERS;
}

const ARABIC_DIGITS = "٠١٢٣٤٥٦٧٨٩";

/** يقبل أول حرف صالح حسب لغة اللوحة (للكيبورد) */
export function normalizeLetterInput(raw: string, script: PlateScript): string {
  const allowed = plateLettersForScript(script);
  for (const ch of raw) {
    if (script === "en") {
      const upper = ch.toUpperCase();
      if (allowed.includes(upper)) return upper;
    } else if (/[\u0600-\u06FF]/.test(ch) && allowed.includes(ch)) {
      return ch;
    }
  }
  return "";
}

/** يقبل أول رقم (عربي أو إنجليزي) */
export function normalizeDigitInput(raw: string): string {
  for (const ch of raw) {
    if (/[0-9]/.test(ch)) return ch;
    const idx = ARABIC_DIGITS.indexOf(ch);
    if (idx >= 0) return String(idx);
  }
  return "";
}
