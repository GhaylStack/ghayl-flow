import { useTranslation } from "react-i18next";
import type { RequestRow } from "@/api/workflows";
import { ErrorBand } from "@/components/list";
import { Input } from "@/components/ui/input";
import { Button } from "@/components/ui/button";
import { describe } from "@/lib/list-helpers";
import { useWorkflow, useWorkflowWrite } from "@/pages/workflows/hooks";

export type Purchase = {
  id: string;
  request: RequestRow;
  amount: number; currency: string; due: string;
};

export function PurchaseAmount({ initial }: { initial?: number }) {
  const { t } = useTranslation("workflows");
  return <label>{t("productAmount")}<Input name="amount" dir="ltr" type="number" min="0.001"
    max="999999999999.999" step="0.001" required defaultValue={initial}
    onInput={event => {
      const field = event.currentTarget;
      field.setCustomValidity(/[eE]|\.\d{4}/.test(field.value) ? t("amountPrecision") : "");
    }} /></label>;
}

export function FlowSummary({ row, timeZone }: { row: Purchase; timeZone?: string | null }) {
  const { t } = useTranslation("workflows");
  const today = new Intl.DateTimeFormat("sv-SE", { timeZone: timeZone || "Asia/Muscat" }).format(new Date());
  const overdue = row.due < today && ["Pending", "Draft", "Returned"].includes(row.request.status);
  return <div className="flex flex-wrap gap-x-4 gap-y-1 text-sm text-muted-foreground">
    <bdi dir="ltr">{row.amount} {row.currency}</bdi>
    <span>{t("productDue")} <time dir="ltr" dateTime={row.due}>{row.due}</time></span>
    {overdue && <strong className="text-destructive">{t("productOverdue")}</strong>}
  </div>;
}

export function FlowDetails({ id, canNotify, revision, escalation, canRevise, timeZone, notices }: {
  id: string; canNotify: boolean; revision: number; escalation: boolean; canRevise: boolean; timeZone?: string | null; notices: string[];
}) {
  const write = useWorkflowWrite();
  const today = new Intl.DateTimeFormat("sv-SE", { timeZone: timeZone || "Asia/Muscat" }).format(new Date());
  const { t } = useTranslation("workflows");
  const record = useWorkflow<Purchase[]>("flow?requestId=" + encodeURIComponent(id));
  if (record.error) return <ErrorBand message={t("forbidden")} />;
  const row = record.data?.[0];
  if (!row) return <p role="status">{t("loading")}</p>;
  return <div className="space-y-2 rounded-lg border p-3">
    <FlowSummary row={row} timeZone={timeZone} />
    {canRevise && <form className="grid gap-3 sm:grid-cols-2" onSubmit={event => {
      event.preventDefault();
      const data = new FormData(event.currentTarget);
      write.mutate({ path: "requests/act", body: { id, expectedRevision: revision, action: "Revise",
        correction: { subject: data.get("subject"), amount: Number(data.get("amount")), currency: data.get("currency"), due: data.get("due") } } });
    }}>
      <label>{t("subject")}<Input dir="auto" required name="subject" maxLength={240} defaultValue={row.request.subject} /></label>
      <PurchaseAmount initial={row.amount} />
      <label>{t("productCurrency")}<Input dir="ltr" required name="currency" pattern="[A-Z]{3}" maxLength={3} defaultValue={row.currency} /></label>
      <label>{t("productDue")}<Input required name="due" type="date" defaultValue={row.due} /></label>
      <Button disabled={write.isPending}>{t("Revise")}</Button>
      {write.error && <ErrorBand message={describe(write.error)} />}
    </form>}
    {canNotify && row.due <= today && <div className="flex flex-wrap gap-2">
      {(["Remind", "Escalate"] as const).map(action => notices.includes(action) || notices.includes("Escalate") || action === "Escalate" && (!escalation || row.due === today) ? null :
        <Button key={action} variant="outline" disabled={write.isPending} onClick={() => write.mutate({
          path: "requests/act", body: { id, expectedRevision: revision, action }
        })}>{t(action)}</Button>)}
      {write.error && <ErrorBand message={describe(write.error)} />}
    </div>}
    {row.request.status === "Pending" && <p>{t("productReason")}</p>}
  </div>;
}
