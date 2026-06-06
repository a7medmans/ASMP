"use client";

import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import type { KeyboardEvent, ClipboardEvent } from "react";
import { Languages, Eraser } from "lucide-react";
import { Button } from "@/components/ui/button";
import { cn } from "@/lib/utils";
import {
  formatPlateNumber,
  isPlateValid,
  normalizeDigitInput,
  normalizeLetterInput,
  parsePlateNumber,
  plateLettersForScript,
  PLATE_DIGIT_SLOTS,
  PLATE_LETTER_SLOTS,
  type PlateScript,
} from "@/lib/vehicles/plate";

type PlateInputProps = {
  value: string;
  onChange: (formatted: string) => void;
  error?: string;
  disabled?: boolean;
};

type ActiveSlot =
  | { kind: "letter"; index: number }
  | { kind: "digit"; index: number }
  | null;

export function PlateInput({ value, onChange, error, disabled }: PlateInputProps) {
  const parsed = useMemo(() => parsePlateNumber(value), [value]);
  const [script, setScript] = useState<PlateScript>(parsed.script);
  const [letters, setLetters] = useState(parsed.letters);
  const [digits, setDigits] = useState(parsed.digits);
  const [active, setActive] = useState<ActiveSlot>({ kind: "letter", index: 0 });
  const letterRefs = useRef<(HTMLInputElement | null)[]>([]);
  const digitRefs = useRef<(HTMLInputElement | null)[]>([]);

  useEffect(() => {
    const next = parsePlateNumber(value);
    setLetters(next.letters);
    setDigits(next.digits);
    if (next.letters.some(Boolean)) setScript(next.script);
  }, [value]);

  const emit = useCallback(
    (nextLetters: string[], nextDigits: string[]) => {
      onChange(formatPlateNumber({ letters: nextLetters, digits: nextDigits }));
    },
    [onChange],
  );

  const focusSlot = (kind: "letter" | "digit", index: number) => {
    setActive({ kind, index });
    requestAnimationFrame(() => {
      const el = kind === "letter" ? letterRefs.current[index] : digitRefs.current[index];
      el?.focus();
      el?.select();
    });
  };

  const setLetter = (index: number, char: string, advance = true) => {
    const next = [...letters];
    next[index] = char;
    setLetters(next);
    emit(next, digits);
    if (char && advance) {
      if (index < PLATE_LETTER_SLOTS - 1) focusSlot("letter", index + 1);
      else focusSlot("digit", 0);
    }
  };

  const setDigit = (index: number, char: string, advance = true) => {
    const next = [...digits];
    next[index] = char;
    setDigits(next);
    emit(letters, next);
    if (char && advance && index < PLATE_DIGIT_SLOTS - 1) focusSlot("digit", index + 1);
  };

  const handleLetterKeyDown = (index: number, e: KeyboardEvent<HTMLInputElement>) => {
    if (e.key === "Backspace") {
      e.preventDefault();
      if (letters[index]) {
        setLetter(index, "", false);
      } else if (index > 0) {
        setLetter(index - 1, "", false);
        focusSlot("letter", index - 1);
      }
      return;
    }
    if (e.key === "Delete") {
      e.preventDefault();
      setLetter(index, "", false);
      return;
    }
    if (e.key === "ArrowLeft") {
      e.preventDefault();
      if (index > 0) focusSlot("letter", index - 1);
      return;
    }
    if (e.key === "ArrowRight") {
      e.preventDefault();
      if (index < PLATE_LETTER_SLOTS - 1) focusSlot("letter", index + 1);
      else focusSlot("digit", 0);
      return;
    }
  };

  const handleDigitKeyDown = (index: number, e: KeyboardEvent<HTMLInputElement>) => {
    if (e.key === "Backspace") {
      e.preventDefault();
      if (digits[index]) {
        setDigit(index, "", false);
      } else if (index > 0) {
        setDigit(index - 1, "", false);
        focusSlot("digit", index - 1);
      } else {
        focusSlot("letter", PLATE_LETTER_SLOTS - 1);
      }
      return;
    }
    if (e.key === "Delete") {
      e.preventDefault();
      setDigit(index, "", false);
      return;
    }
    if (e.key === "ArrowLeft") {
      e.preventDefault();
      if (index > 0) focusSlot("digit", index - 1);
      else focusSlot("letter", PLATE_LETTER_SLOTS - 1);
      return;
    }
    if (e.key === "ArrowRight") {
      e.preventDefault();
      if (index < PLATE_DIGIT_SLOTS - 1) focusSlot("digit", index + 1);
    }
  };

  const applyParsedPlate = (parts: ReturnType<typeof parsePlateNumber>) => {
    setLetters(parts.letters);
    setDigits(parts.digits);
    if (parts.letters.some(Boolean)) setScript(parts.script);
    emit(parts.letters, parts.digits);
    let lastLetter = -1;
    for (let i = PLATE_LETTER_SLOTS - 1; i >= 0; i--) {
      if (parts.letters[i]) {
        lastLetter = i;
        break;
      }
    }
    if (lastLetter >= 0 && lastLetter < PLATE_LETTER_SLOTS - 1) {
      focusSlot("letter", lastLetter + 1);
    } else if (parts.digits.some(Boolean)) {
      let lastDigit = -1;
      for (let i = PLATE_DIGIT_SLOTS - 1; i >= 0; i--) {
        if (parts.digits[i]) {
          lastDigit = i;
          break;
        }
      }
      focusSlot("digit", Math.min(lastDigit + 1, PLATE_DIGIT_SLOTS - 1));
    }
  };

  const handlePaste = (e: ClipboardEvent) => {
    const text = e.clipboardData.getData("text");
    if (!text?.trim()) return;
    e.preventDefault();
    applyParsedPlate(parsePlateNumber(text));
  };

  const handleScriptChange = (next: PlateScript) => {
    if (next === script) return;
    setScript(next);
    const cleared = letters.map(() => "");
    setLetters(cleared);
    emit(cleared, digits);
    focusSlot("letter", 0);
  };

  const clearAll = () => {
    const emptyLetters = Array(PLATE_LETTER_SLOTS).fill("") as string[];
    const emptyDigits = Array(PLATE_DIGIT_SLOTS).fill("") as string[];
    setLetters(emptyLetters);
    setDigits(emptyDigits);
    emit(emptyLetters, emptyDigits);
    focusSlot("letter", 0);
  };

  const letterKeys = plateLettersForScript(script);
  const preview = formatPlateNumber({ letters, digits }) || "—";
  const valid = isPlateValid({ letters, digits });

  const slotClass = (isActive: boolean, filled: boolean) =>
    cn(
      "h-12 w-11 rounded-lg border-2 bg-background text-center text-xl font-semibold transition-all outline-none",
      "focus:border-primary focus:ring-2 focus:ring-primary/30",
      isActive ? "border-primary ring-2 ring-primary/30" : "border-border",
      filled && "text-primary",
      disabled && "opacity-50 cursor-not-allowed",
    );

  return (
    <div className="space-y-3" onPaste={handlePaste}>
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div className="inline-flex rounded-lg border p-0.5 bg-muted/40">
          <Button
            type="button"
            variant={script === "ar" ? "default" : "ghost"}
            size="sm"
            className="h-8 px-3 text-xs"
            disabled={disabled}
            onClick={() => handleScriptChange("ar")}
          >
            عربي
          </Button>
          <Button
            type="button"
            variant={script === "en" ? "default" : "ghost"}
            size="sm"
            className="h-8 px-3 text-xs font-mono"
            disabled={disabled}
            onClick={() => handleScriptChange("en")}
          >
            English
          </Button>
        </div>
        <Button
          type="button"
          variant="ghost"
          size="sm"
          className="h-8 gap-1 text-muted-foreground"
          disabled={disabled}
          onClick={clearAll}
        >
          <Eraser className="size-3.5" />
          مسح
        </Button>
      </div>

      <p className="text-xs text-muted-foreground text-center">
        يمكنك الكتابة من لوحة المفاتيح أو الاختيار من اللوحة أدناه — Backspace للحذف
      </p>

      <div
        className={cn(
          "rounded-xl border bg-muted/20 p-4 space-y-4",
          error && "border-destructive/60",
        )}
      >
        <div className="flex flex-col items-center gap-3 sm:flex-row sm:justify-center sm:gap-6">
          <div className="space-y-2">
            <p className="text-xs text-center text-muted-foreground">أحرف ({script === "ar" ? "عربي" : "EN"})</p>
            <div className="flex gap-2 justify-center" dir={script === "ar" ? "rtl" : "ltr"}>
              {letters.map((ch, i) => (
                <input
                  key={`l-${i}`}
                  ref={(el) => {
                    letterRefs.current[i] = el;
                  }}
                  type="text"
                  inputMode={script === "en" ? "text" : "text"}
                  autoComplete="off"
                  autoCorrect="off"
                  spellCheck={false}
                  maxLength={2}
                  disabled={disabled}
                  value={ch}
                  aria-label={`حرف اللوحة ${i + 1}`}
                  className={cn(slotClass(active?.kind === "letter" && active.index === i, !!ch), script === "en" && "font-mono uppercase")}
                  onFocus={() => setActive({ kind: "letter", index: i })}
                  onKeyDown={(e) => handleLetterKeyDown(i, e)}
                  onChange={(e) => {
                    const raw = e.target.value;
                    if (!raw) {
                      setLetter(i, "", false);
                      return;
                    }
                    const normalized = normalizeLetterInput(raw, script);
                    if (normalized) setLetter(i, normalized);
                    else e.target.value = ch;
                  }}
                />
              ))}
            </div>
          </div>

          <div className="hidden sm:block text-2xl text-muted-foreground/40 font-light">|</div>

          <div className="space-y-2">
            <p className="text-xs text-center text-muted-foreground">أرقام</p>
            <div className="flex gap-2 justify-center" dir="ltr">
              {digits.map((d, i) => (
                <input
                  key={`d-${i}`}
                  ref={(el) => {
                    digitRefs.current[i] = el;
                  }}
                  type="text"
                  inputMode="numeric"
                  autoComplete="off"
                  maxLength={2}
                  disabled={disabled}
                  value={d}
                  aria-label={`رقم اللوحة ${i + 1}`}
                  className={cn(slotClass(active?.kind === "digit" && active.index === i, !!d), "font-mono")}
                  onFocus={() => setActive({ kind: "digit", index: i })}
                  onKeyDown={(e) => handleDigitKeyDown(i, e)}
                  onChange={(e) => {
                    const raw = e.target.value;
                    if (!raw) {
                      setDigit(i, "", false);
                      return;
                    }
                    const normalized = normalizeDigitInput(raw);
                    if (normalized) setDigit(i, normalized);
                    else e.target.value = d;
                  }}
                />
              ))}
            </div>
          </div>
        </div>

        <p className="text-center text-sm">
          <span className="text-muted-foreground">معاينة: </span>
          <span className="font-mono font-semibold tracking-wide" dir="ltr">
            {preview}
          </span>
        </p>
      </div>

      {active?.kind === "letter" && (
        <div className="rounded-xl border bg-card p-3 shadow-sm">
          <p className="mb-2 flex items-center gap-1.5 text-xs text-muted-foreground">
            <Languages className="size-3.5" />
            اختر حرفاً للخانة {(active.index + 1).toLocaleString("ar-SA")} (أو اكتب من الكيبورد)
          </p>
          <div
            className="grid grid-cols-6 sm:grid-cols-9 gap-1.5"
            dir={script === "ar" ? "rtl" : "ltr"}
          >
            {letterKeys.map((key) => (
              <Button
                key={key}
                type="button"
                variant="outline"
                className={cn(
                  "h-10 min-w-0 px-0 text-lg font-semibold",
                  script === "en" && "font-mono",
                )}
                disabled={disabled}
                onClick={() => setLetter(active.index, key)}
              >
                {key}
              </Button>
            ))}
            <Button
              type="button"
              variant="secondary"
              className="h-10 col-span-2 text-xs"
              disabled={disabled}
              onClick={() => setLetter(active.index, "")}
            >
              مسح خانة
            </Button>
          </div>
        </div>
      )}

      {active?.kind === "digit" && (
        <div className="rounded-xl border bg-card p-3 shadow-sm">
          <p className="mb-2 text-xs text-muted-foreground">
            اختر رقماً للخانة {(active.index + 1).toLocaleString("ar-SA")} (أو اكتب من الكيبورد)
          </p>
          <div className="grid grid-cols-5 gap-2 max-w-xs mx-auto" dir="ltr">
            {["1", "2", "3", "4", "5", "6", "7", "8", "9", "0"].map((key) => (
              <Button
                key={key}
                type="button"
                variant="outline"
                className="h-11 text-lg font-mono font-semibold"
                disabled={disabled}
                onClick={() => setDigit(active.index, key)}
              >
                {key}
              </Button>
            ))}
            <Button
              type="button"
              variant="secondary"
              className="h-11 col-span-2 text-xs"
              disabled={disabled}
              onClick={() => setDigit(active.index, "")}
            >
              مسح
            </Button>
          </div>
        </div>
      )}

      {error ? (
        <p className="text-sm text-destructive">{error}</p>
      ) : !valid && (letters.some(Boolean) || digits.some(Boolean)) ? (
        <p className="text-xs text-muted-foreground">أدخل حرفاً واحداً ورقماً واحداً على الأقل</p>
      ) : null}
    </div>
  );
}
