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
import { FlowSummary, type Purchase } from "./details";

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
  const [key] = useState(() => crypto.randomUUID());

  const error = rows.error || paths.error;
  if (error) return <div><ErrorBand message={describe(error)} />
    <Button onClick={() => { void rows.refetch(); void paths.refetch(); }}>{t("productRetry")}</Button></div>;
  if (!rows.data || !paths.data) return <p role="status">{t("loading")}</p>;
  const choices = paths.data.filter(path => path.active && path.preventSelfApproval &&
    !path.steps.some(s => s.escalationId === requesterId || (s.assigneeKind === "User" &&
      (s.targetId === requesterId || s.coReviewerId === requesterId))));
  const filtered = rows.data.filter(row => [row.request.subject, row.id, row.currency, row.amount, row.due]
    .join(" ").toLowerCase().includes(search.trim().toLowerCase()));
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
        <label>{t("productAmount")}<Input name="amount" dir="ltr" type="number" min="0.001" max="999999999999.999" step="0.001" required /></label>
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
      <label className="block">{t("productFilter")}<Input type="search" value={search} onChange={event => setSearch(event.target.value)} /></label>
      {!filtered.length && <p role="status">{t("empty")}</p>}
      {filtered.map(row => <Link className="block space-y-1 border-t py-3" key={row.id} to={"/workflows/requests/" + row.request.id}>
        <div className="flex flex-wrap justify-between gap-2"><strong><bdi>{row.request.subject}</bdi></strong><span>{t(row.request.status)}</span></div>
        <FlowSummary row={row} timeZone={paths.data?.find(d => d.id === row.request.versionId)?.steps[row.request.step]?.timeZone} />
      </Link>)}
    </EntityListCard>
  </div>;
}
