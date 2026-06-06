"use client";

import { create } from "zustand";

export type CartLine = {
  key: string;
  productId?: number;
  description: string;
  quantity: number;
  unitPrice: number;
  discountAmount: number;
  taxRate: number;
};

export type CartTotals = {
  subtotal: number;
  taxAmount: number;
  grandTotal: number;
};

function calcLine(quantity: number, unitPrice: number, discount: number, taxRate: number) {
  const subtotal = Math.max(0, quantity * unitPrice - discount);
  const tax = Math.round(subtotal * taxRate * 0.01 * 100) / 100;
  return { subtotal, tax, total: subtotal + tax };
}

export function calcCartTotals(lines: CartLine[], headerDiscount: number): CartTotals {
  let subtotal = 0;
  let taxAmount = 0;
  for (const line of lines) {
    const c = calcLine(line.quantity, line.unitPrice, line.discountAmount, line.taxRate);
    subtotal += c.subtotal;
    taxAmount += c.tax;
  }
  const grandTotal = Math.max(0, subtotal + taxAmount - headerDiscount);
  return { subtotal, taxAmount, grandTotal };
}

type PosCartState = {
  lines: CartLine[];
  customerId?: number;
  customerName?: string;
  customerPhone?: string;
  vehicleId?: number;
  vehiclePlate?: string;
  vehicleLabel?: string;
  headerDiscount: number;
  notes: string;
  holdId?: number;
  addLine: (line: Omit<CartLine, "key">) => void;
  updateLine: (key: string, patch: Partial<CartLine>) => void;
  removeLine: (key: string) => void;
  setCustomer: (id?: number, name?: string, phone?: string) => void;
  setVehicle: (id?: number, plate?: string, label?: string) => void;
  clearCustomerVehicle: () => void;
  setHeaderDiscount: (v: number) => void;
  setNotes: (v: string) => void;
  setHoldId: (id?: number) => void;
  loadCart: (payload: {
    lines: CartLine[];
    customerId?: number;
    customerName?: string;
    customerPhone?: string;
    vehicleId?: number;
    vehiclePlate?: string;
    vehicleLabel?: string;
    headerDiscount: number;
    notes?: string;
    holdId?: number;
  }) => void;
  clear: () => void;
};

let lineSeq = 0;
const nextKey = () => `line-${++lineSeq}-${Date.now()}`;

export const usePosCartStore = create<PosCartState>((set, get) => ({
  lines: [],
  headerDiscount: 0,
  notes: "",
  addLine: (line) =>
    set((s) => {
      const existing = line.productId
        ? s.lines.find((l) => l.productId === line.productId)
        : undefined;
      if (existing) {
        return {
          lines: s.lines.map((l) =>
            l.key === existing.key
              ? { ...l, quantity: l.quantity + (line.quantity || 1) }
              : l,
          ),
        };
      }
      return { lines: [...s.lines, { ...line, key: nextKey() }] };
    }),
  updateLine: (key, patch) =>
    set((s) => ({
      lines: s.lines.map((l) => (l.key === key ? { ...l, ...patch } : l)),
    })),
  removeLine: (key) => set((s) => ({ lines: s.lines.filter((l) => l.key !== key) })),
  setCustomer: (customerId, customerName, customerPhone) =>
    set((s) => {
      const changed = s.customerId !== customerId;
      return {
        customerId,
        customerName,
        customerPhone,
        ...(changed
          ? {
              vehicleId: undefined,
              vehiclePlate: undefined,
              vehicleLabel: undefined,
            }
          : {}),
      };
    }),
  setVehicle: (vehicleId, vehiclePlate, vehicleLabel) =>
    set({ vehicleId, vehiclePlate, vehicleLabel }),
  clearCustomerVehicle: () =>
    set({
      customerId: undefined,
      customerName: undefined,
      customerPhone: undefined,
      vehicleId: undefined,
      vehiclePlate: undefined,
      vehicleLabel: undefined,
    }),
  setHeaderDiscount: (headerDiscount) => set({ headerDiscount }),
  setNotes: (notes) => set({ notes }),
  setHoldId: (holdId) => set({ holdId }),
  loadCart: (payload) => set({ ...payload }),
  clear: () =>
    set({
      lines: [],
      customerId: undefined,
      customerName: undefined,
      customerPhone: undefined,
      vehicleId: undefined,
      vehiclePlate: undefined,
      vehicleLabel: undefined,
      headerDiscount: 0,
      notes: "",
      holdId: undefined,
    }),
}));

export function useCartTotals() {
  const lines = usePosCartStore((s) => s.lines);
  const headerDiscount = usePosCartStore((s) => s.headerDiscount);
  return calcCartTotals(lines, headerDiscount);
}
