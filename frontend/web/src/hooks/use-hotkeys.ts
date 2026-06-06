"use client";

import { useEffect } from "react";

type HotkeyMap = Record<string, (e: KeyboardEvent) => void>;

function isTypingTarget(target: EventTarget | null) {
  if (!(target instanceof HTMLElement)) return false;
  const tag = target.tagName;
  if (tag === "INPUT" || tag === "TEXTAREA" || tag === "SELECT") return true;
  return target.isContentEditable;
}

export function useHotkeys(bindings: HotkeyMap, enabled = true) {
  useEffect(() => {
    if (!enabled) return;
    const handler = (e: KeyboardEvent) => {
      const key = e.key.length === 1 ? e.key.toUpperCase() : e.key;
      const combo = [
        e.ctrlKey || e.metaKey ? "Ctrl" : "",
        e.altKey ? "Alt" : "",
        e.shiftKey ? "Shift" : "",
        key,
      ]
        .filter(Boolean)
        .join("+");
      const fn = bindings[combo] ?? bindings[key];
      if (!fn) return;
      if (isTypingTarget(e.target) && !key.startsWith("F")) return;
      e.preventDefault();
      fn(e);
    };
    window.addEventListener("keydown", handler);
    return () => window.removeEventListener("keydown", handler);
  }, [bindings, enabled]);
}
