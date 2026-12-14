import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import type { Definition } from "@/api/workflows";
import { useAuth } from "@/auth/use-auth";
import { EntityListCard, EntityPageHeader, ErrorBand } from "@/components/list";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { workflowIcons } from "@/components/workflow-icons";
import { describe } from "@/lib/list-helpers";
import { useWorkflow, useWorkflowWrite } from "@/pages/workflows/hooks";
import { FlowSummary, PurchaseAmount, type Purchase } from "./details";
import { overdue, totals } from "./review";

const selectStyle = "block w-full rounded-md border bg-background p-2 text-foreground";

export function FlowPage() {
  const { user, permissionsHydrated } = useAuth();
  const { t } = useTranslation("workflows");
  if (!permissionsHydrated) return <p role="status">{t("loading")}</p>;
  if (!user?.permissions.includes("Permissions.Workflows.Request")) return <ErrorBand message={t("forbidden")} />;
  return <Workspace requesterId={user.id} key={JSON.stringify([user.tenant, user.id])} />;
}

function Workspace({ requesterId }: { requesterId: string }) {
  const { t } = useTranslation("workflows");
  const navigate = useNavigate();
  const paths = useWorkflow<Definition[]>("definitions");
  const rows = useWorkflow<Purchase[]>("flow");
  const write = useWorkflowWrite();
  const [search, setSearch] = useState("");
  const [status, setStatus] = useState("");
  const [lateOnly, setLateOnly] = useState(false);
  const [key] = useState(() => crypto.randomUUID());

  const error = rows.error || paths.error;
  if (error) return <div><ErrorBand message={describe(error)} />
    <Button onClick={() => { void rows.refetch(); void paths.refetch(); }}>{t("productRetry")}</Button></div>;
  if (!rows.data || !paths.data) return <p role="status">{t("loading")}</p>;
  const choices = paths.data.filter(path => path.active && path.preventSelfApproval &&
    !path.steps.some(s => !s.when && (s.escalationId === requesterId || (s.assigneeKind === "User" &&
      (s.targetId === requesterId || s.coReviewerId === requesterId)))));
  const definitions = new Map(paths.data.map(path => [path.id, path]));
  const term = search.trim().toLowerCase();
  const filtered = rows.data.filter(row => (!status || row.request.status === status) &&
    [row.request.subject, row.id, row.currency, row.amount, row.due].join(" ").toLowerCase().includes(term))
    .map(row => ({ row, late: overdue(row, definitions.get(row.request.versionId)?.steps[row.request.step]?.timeZone) }))
    .filter(({ late }) => !lateOnly || late);
  return <div className="space-y-5">
    <EntityPageHeader title={t("productName")} icon={workflowIcons.requests} />
    <EntityListCard className="space-y-4 p-4">
      <p className="text-sm text-muted-foreground">{t("productHelp")}</p>
      <form className="grid gap-4 sm:grid-cols-2" onSubmit={event => {
        event.preventDefault();
        const data = new FormData(event.currentTarget);
        const body = { submissionKey: key, subject: data.get("subject"), versionId: data.get("versionId"),
          amount: Number(data.get("amount")), currency: data.get("currency"), due: data.get("due") };
        write.mutate({ path: "flow", body }, { onSuccess: id => navigate("/workflows/requests/" + id) });
      }}>
        <PurchaseAmount />
        <label>{t("productCurrency")}<Input name="currency" dir="ltr" placeholder="OMR" pattern="[A-Z]{3}" required maxLength={3} /></label>
        <label>{t("productDue")}<Input name="due" type="date" required /></label>
        <label>{t("subject")}<Input name="subject" required dir="auto" maxLength={240} /></label>
        <label>{t("definitions")}<select className={selectStyle} name="versionId" required defaultValue="">
          <option value="">{t("productPick")}</option>
          {choices.map(path => <option key={path.id} value={path.id}>{path.name} · {path.version}</option>)}
        </select></label>
        <div className="space-y-2 sm:col-span-2">
          {!choices.length && <p role="status">{t("productNoPath")}</p>}
          {write.error && <ErrorBand message={describe(write.error)} />}
          <Button disabled={write.isPending || !choices.length}>{t("productSave")}</Button>
        </div>
      </form>
    </EntityListCard>
    <EntityListCard className="space-y-3 p-4">
      <h2 className="font-medium">{t("productScope")}</h2>
      <div className="grid gap-3 sm:grid-cols-2">
        <label>{t("productFilter")}<Input type="search" dir="auto" value={search} onChange={event => setSearch(event.target.value)} /></label>
        <label>{t("purchaseStatus")}<select value={status} className={selectStyle} onChange={event => setStatus(event.target.value)}>
          <option value="">{t("purchaseAll")}</option>
          {(["Draft", "Submitted", "Pending", "Returned", "Approved", "Rejected", "Cancelled"] as const)
            .map(key => <option key={key} value={key}>{t(key)}</option>)}
        </select></label>
      </div>
      <div className="flex flex-wrap items-center gap-3">
        <label className="flex items-center gap-2"><input type="checkbox" checked={lateOnly}
          onChange={event => setLateOnly(event.target.checked)} />{t("purchaseLate")}</label>
        <Button type="button" variant="outline" disabled={!search && !status && !lateOnly}
          onClick={() => { setSearch(""); setStatus(""); setLateOnly(false); }}>{t("purchaseClear")}</Button>
      </div>
      <div className="flex flex-wrap gap-2 text-sm" role="status" aria-atomic="true">
        {t("purchaseTotals", { number: filtered.length })}
        {totals(filtered.map(({ row }) => row)).map(({ currency, amount }) =>
          <bdi dir="ltr" className="font-medium tabular-nums" key={currency}>{amount} {currency}</bdi>)}
      </div>
      {!filtered.length && <p role="status">{t("empty")}</p>}
      {filtered.map(({ row, late }) => <Link className="block space-y-1 border-t py-3 [overflow-wrap:anywhere]" key={row.id} to={"/workflows/requests/" + row.request.id}>
        <div className="flex flex-wrap justify-between gap-2"><strong><bdi>{row.request.subject}</bdi></strong><span>{t(row.request.status)}</span></div>
        <FlowSummary row={row} late={late} />
      </Link>)}
    </EntityListCard>
  </div>;
}
