import type { Purchase } from "./details";

export function overdue(row: Purchase, timeZone?: string | null) {
  if (!["Pending", "Draft", "Returned"].includes(row.request.status)) return false;
  return row.due < new Intl.DateTimeFormat("sv-SE", { timeZone: timeZone || "Asia/Muscat" }).format(new Date());
}

export function totals(rows: Purchase[]) {
  // Each validated amount fits in safe integer thousandths, but the sum of 100 may not.
  const sums = new Map<string, bigint>();
  for (const row of rows) {
    const units = BigInt(Math.round(row.amount * 1000));
    sums.set(row.currency, (sums.get(row.currency) ?? 0n) + units);
  }
  return [...sums].sort(([a], [b]) => a.localeCompare(b)).map(([currency, units]) => ({
    currency, amount: String(units / 1000n) + "." + String(units % 1000n).padStart(3, "0"),
  }));
}
