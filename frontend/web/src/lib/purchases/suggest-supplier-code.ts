const ARABIC_CHAR: Record<string, string> = {
  ا: "A",
  أ: "A",
  إ: "A",
  آ: "A",
  ء: "A",
  ب: "B",
  ت: "T",
  ث: "TH",
  ج: "J",
  ح: "H",
  خ: "KH",
  د: "D",
  ذ: "DH",
  ر: "R",
  ز: "Z",
  س: "S",
  ش: "SH",
  ص: "S",
  ض: "D",
  ط: "T",
  ظ: "Z",
  ع: "A",
  غ: "GH",
  ف: "F",
  ق: "Q",
  ك: "K",
  ل: "L",
  م: "M",
  ن: "N",
  ه: "H",
  و: "W",
  ي: "Y",
  ئ: "Y",
  ة: "H",
  ى: "Y",
  پ: "P",
};

function latinFromWord(word: string, maxLen = 4): string {
  const cleaned = word.replace(/[^\u0600-\u06FFa-zA-Z0-9]/g, "");
  if (!cleaned) return "";

  const directLatin = cleaned.replace(/[^a-zA-Z0-9]/g, "");
  if (directLatin.length >= 2) return directLatin.slice(0, maxLen).toUpperCase();

  let out = "";
  for (const ch of cleaned) {
    if (/[a-zA-Z0-9]/.test(ch)) {
      out += ch.toUpperCase();
    } else if (ARABIC_CHAR[ch]) {
      out += ARABIC_CHAR[ch];
    }
    if (out.length >= maxLen) break;
  }
  return out.slice(0, maxLen);
}

/** يقترح رمزاً داخلياً فريداً من اسم المورد (عربي أو إنجليزي) */
export function suggestSupplierCode(nameAr: string, nameEn = ""): string {
  const words = `${nameAr} ${nameEn}`.trim().split(/\s+/).filter(Boolean);
  if (words.length === 0) return "SUP-001";

  const slug = words
    .map((w) => latinFromWord(w, words.length === 1 ? 6 : 3))
    .filter(Boolean)
    .join("")
    .replace(/[^A-Z0-9]/g, "")
    .slice(0, 12);

  if (slug.length >= 2) return `SUP-${slug}`;

  const suffix = String(Date.now() % 10000).padStart(4, "0");
  return `SUP-${suffix}`;
}
