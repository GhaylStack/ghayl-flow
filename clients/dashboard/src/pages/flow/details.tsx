import { useTranslation } from "react-i18next";
import type { RequestRow } from "@/api/workflows";
import { ErrorBand } from "@/components/list";
import { useWorkflow } from "@/pages/workflows/hooks";

export type Purchase = {
  id: string;
  request: RequestRow;
  amount: number; currency: string; due: string;
};

export function FlowSummary({ row }: { row: Purchase }) {
  const { t } = useTranslation("workflows");
  const today = new Intl.DateTimeFormat("sv-SE", { timeZone: "Asia/Muscat" }).format(new Date());
  const overdue = row.due < today && ["Pending", "Draft", "Returned"].includes(row.request.status);
  return <div className="flex flex-wrap gap-x-4 gap-y-1 text-sm text-muted-foreground">
    <bdi dir="ltr">{row.amount} {row.currency}</bdi>
    <span>{t("productDue")} <time dir="ltr" dateTime={row.due}>{row.due}</time></span>
    {overdue && <strong className="text-destructive">{t("productOverdue")}</strong>}
  </div>;
}

export function FlowDetails({ id }: { id: string }) {
  const { t } = useTranslation("workflows");
  const record = useWorkflow<Purchase[]>("flow?requestId=" + encodeURIComponent(id));
  if (record.error) return <ErrorBand message={t("forbidden")} />;
  const row = record.data?.[0];
  if (!row) return <p role="status">{t("loading")}</p>;
  return <div className="space-y-2 rounded-lg border p-3">
    <FlowSummary row={row} />
    {row.request.status === "Pending" && <p>{t("productReason")}</p>}
  </div>;
}
