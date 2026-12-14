import { useEffect, useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { useMutation, useQuery } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { workflowIcons } from "@/components/workflow-icons";
import { useAuth } from "@/auth/use-auth";
import { getFileDownloadUrl, getFileMetadata, Visibility } from "@/api/files";
import type { Action, Definition, Details, Grant, RequestRow } from "@/api/workflows";
import { EntityListCard, EntityPageHeader, ErrorBand, Field } from "@/components/list";
import { FileDropzone } from "@/components/file/file-dropzone";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { describe, formatDateTimeMono } from "@/lib/list-helpers";
import { Choice, PathEditor, GrantForm } from "./forms";
import { FlowDetails } from "@/pages/flow/details";
import { useWorkflow, useWorkflowWrite } from "./hooks";

function StepLabel({ step }: { step: Definition["steps"][number] }) {
  const { t, i18n } = useTranslation("workflows");
  return <><bdi>{i18n.language.startsWith("ar") && step.arabicName || step.name}</bdi> · {t(step.coReviewerId ? "both" : "first")}
    {step.when && <> · <bdi dir="ltr">{step.when.currency}
      {step.when.minimum != null && " ≥ " + step.when.minimum}
      {step.when.below != null && " < " + step.when.below}</bdi></>}</>;
}

function Paths() {
  const { t } = useTranslation("workflows");
  const defs = useWorkflow<Definition[]>("definitions");
  const [editor, setEditor] = useState<Definition | null | undefined>(undefined);
  const write = useWorkflowWrite();
  return <><Button onClick={() => setEditor(null)}>{t("newPath")}</Button>
    {editor !== undefined && <PathEditor key={editor?.id ?? "new"} initial={editor ?? undefined} close={() => setEditor(undefined)} />}
    {defs.error && <ErrorBand message={describe(defs.error)} />}{write.error && <ErrorBand message={describe(write.error)} />}
    <EntityListCard className="divide-y px-4">{defs.data?.map(d => <div key={d.id} className="space-y-2 py-4">
      <h2 className="font-medium">{d.name} · {t("version")} {d.version} {d.active && <span className="text-muted-foreground">· {t("active")}</span>}</h2>
      <ol className="list-decimal ps-5">{d.steps.map((s,i) => <li key={i}><StepLabel step={s} /> · {t(s.assigneeKind)}</li>)}</ol>
      <div className="flex gap-2"><Button variant="outline" onClick={() => setEditor(d)}>{t("newVersion")}</Button>
        {!d.active && <Button disabled={write.isPending} onClick={() => write.mutate({ path: "definitions/activate", body: { id: d.id } })}>{t("activate")}</Button>}</div>
    </div>)}{!defs.data?.length && <p className="py-4">{t(defs.isPending ? "loading" : "empty")}</p>}</EntityListCard></>;
}

function NewRequest({ close }: { close: () => void }) {
  const { t } = useTranslation("workflows");
  const defs = useWorkflow<Definition[]>("definitions");
  const [version, setVersion] = useState("");
  const write = useWorkflowWrite();
  const navigate = useNavigate();
  return <EntityListCard className="p-4"><form className="space-y-3" onSubmit={e => {
    e.preventDefault();
    write.mutate({ path: "requests", body: { versionId: version, subject: new FormData(e.currentTarget).get("subject") } },
      { onSuccess: id => navigate("/workflows/requests/"+id) });
  }}><Choice label={t("definitions")} value={version} change={setVersion} options={(defs.data ?? []).filter(d => d.active && !d.steps.some(s => s.when))} />
    <Field id="workflow-subject" label={t("subject")}><Input id="workflow-subject" name="subject" maxLength={240} required /></Field>
    {(write.error || defs.error) && <ErrorBand message={describe(write.error || defs.error)} />}
    <Button disabled={!version || write.isPending}>{t("create")}</Button> <Button type="button" variant="ghost" onClick={close}>{t("close")}</Button>
  </form></EntityListCard>;
}

function Requests({ tasks }: { tasks: boolean }) {
  const { t } = useTranslation("workflows");
  const [page, setPage] = useState(1);
  const [sort, setSort] = useState("due");
  const query = new URLSearchParams();
  if (page > 1) query.set("page", String(page));
  if (sort !== "due") query.set("sort", sort);
  const rows = useWorkflow<RequestRow[]>(tasks ? (query.size ? "tasks?" + query : "tasks") : "requests");
  const visible = rows.isError || (tasks && rows.isFetching) ? undefined : rows.data;
  const [creating, setCreating] = useState(false);
  return <>{!tasks && <Button onClick={() => setCreating(true)}>{t("newRequest")}</Button>}
    {!tasks && creating && <NewRequest close={() => setCreating(false)} />}
    {tasks && <label className="block text-sm font-medium">{t("queueOrder")}
      <select className="mt-1 block w-full max-w-sm rounded-md border border-input bg-background px-3 py-2 text-foreground"
        value={sort} onChange={event => { setSort(event.target.value); setPage(1); }}>
        <option value="due">{t("queueDue")}</option>
        <option value="oldest">{t("queueOldest")}</option>
        <option value="newest">{t("queueNewest")}</option>
      </select>
    </label>}
    {rows.error && <ErrorBand message={describe(rows.error)} />}
    <EntityListCard className="divide-y px-4">{visible?.map(r => <Link className="flex justify-between gap-2 py-4" key={r.id}
      to={"/workflows/requests/"+r.id}><strong className="min-w-0 break-words"><bdi>{r.subject}</bdi></strong>
      <span>{t(r.status)} {r.due && <time dir="ltr">{r.due}</time>}</span></Link>)}
      {!rows.error && !visible?.length && <p role="status" className="py-4">{t(rows.isPending || rows.isFetching ? "loading" : "empty")}</p>}</EntityListCard>
    {tasks && <div className="flex gap-2">
      <Button variant="outline" disabled={page === 1 || rows.isPending} onClick={() => setPage(page - 1)}>{t("prevPage")}</Button>
      <Button variant="outline" disabled={visible?.length !== 25 || page >= 10000} onClick={() => setPage(page + 1)}>{t("nextPage")}</Button>
    </div>}</>;
}

function Attachment({ id }: { id: string }) {
  const file = useQuery({ queryKey: ["workflow-file", id], queryFn: () => getFileMetadata(id) });
  const download = useMutation({ mutationFn: (fileId: string) => getFileDownloadUrl(fileId),
    onSuccess: result => window.location.assign(result.url) });
  return <><Button variant="link" disabled={download.isPending} onClick={() => download.mutate(id)}>{file.data?.originalFileName ?? id}</Button>
    {download.error && <ErrorBand message={describe(download.error)} />}</>;
}

function ClaimControl({ request }: { request: RequestRow }) {
  const { t } = useTranslation("workflows");
  const write = useWorkflowWrite();
  const [now, setNow] = useState(() => Date.now());
  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), 1000);
    return () => window.clearInterval(timer);
  }, []);
  const action = request.claimUntil && Date.parse(request.claimUntil) > now ? "Release" : "Claim";
  return <div className="flex flex-wrap items-center gap-2">
    <Button disabled={write.isPending} variant="outline" onClick={() => write.mutate({ path: "requests/act",
      body: { id: request.id, expectedRevision: request.revision, action } })}>{t(action)}</Button>
    {action === "Release" && <time dir="ltr">{formatDateTimeMono(request.claimUntil!)}</time>}
    {write.error && <ErrorBand message={describe(write.error)} />}
  </div>;
}

function PriorPurchase({ snapshot }: { snapshot: string }) {
  const { t } = useTranslation("workflows");
  const prior = JSON.parse(snapshot) as { Subject: string; Amount: number; Currency: string; Due: string };
  return <p>{t("prior")} · <bdi>{prior.Subject}</bdi> · <bdi dir="ltr">{prior.Amount} {prior.Currency} · {prior.Due}</bdi></p>;
}

function RequestDetails({ id }: { id: string }) {
  const { t } = useTranslation("workflows");
  const details = useWorkflow<Details>("requests/"+id);
  const { user } = useAuth();
  const write = useWorkflowWrite();
  const [comment, setComment] = useState("");
  if (details.error) return <ErrorBand message={describe(details.error)} />;
  if (!details.data) return <p>{t("loading")}</p>;
  const { request: r, definition: d, history, attachments, canEdit, canDecide, route, callback } = details.data;
  const editable = canEdit && (r.status === "Draft" || r.status === "Returned");
  const step = d.steps[r.step];
  const actions: Action[] = [...(editable && !(r.sourceType === "GhaylFlow" && r.status === "Returned") ? ["Submit" as const] : []), ...(canDecide ? ["Approve","Return","Reject"] as const : []),
    ...(editable || (canEdit && r.status === "Pending") ? ["Cancel" as const] : [])];
  return <><EntityListCard className="space-y-2 break-words p-4"><h2 className="text-lg font-semibold">{r.subject}</h2>
    <p>{t(r.status)} · {d.name} · {t("version")} {d.version}</p>
    <ol className="list-decimal ps-5">{d.steps.map((s,i) => <li key={i} aria-current={i === r.step && r.status === "Pending" ? "step" : undefined}><StepLabel step={s} />
      {route && !route.includes(i) && <span> · {t("skipped")}</span>}</li>)}</ol>
    {callback && <div role="status" className="space-y-1 rounded-md border p-3">
      <p>{t("delivery")} · {t(callback.state)} · {t("failures")} {callback.failures}</p>
      {callback.nextRetryAt && <p>{t("nextRetry")} <bdi>{formatDateTimeMono(callback.nextRetryAt)}</bdi></p>}
      <Button type="button" variant="outline" disabled={details.isFetching} onClick={() => void details.refetch()}>{t("refreshDelivery")}</Button>
    </div>}
    {r.sourceType === "GhaylFlow" ? <FlowDetails id={id} canRevise={canEdit && r.status === "Returned"} timeZone={step?.timeZone}
      notices={history.filter(h => h.step === r.step && h.revision > (history.findLast(e => e.action === "Queue")?.revision ?? 0)).map(h => h.action)}
      canNotify={canEdit && r.status === "Pending"} revision={r.revision} escalation={!!step?.escalationId} /> : r.sourceType && <p>{t("source")} · <bdi>{r.sourceType} / {r.sourceId}</bdi></p>}
    {r.status === "Pending" && step && <p>{t("owner")} · {t(step.assigneeKind)} · <bdi>{r.claimedBy || step.targetId}</bdi>
      {step.coReviewerId && <> · <bdi>{step.coReviewerId}</bdi></>}</p>}
    {r.firstApproval && <p role="status">{t("oneVote")}</p>}
    {canDecide && step?.assigneeKind !== "User" && <ClaimControl request={r} />}
    {actions.length > 0 && <><Field id="workflow-comment" label={t("comment")}><Input id="workflow-comment" value={comment} maxLength={2000} onChange={e => setComment(e.target.value)} /></Field>
      <div className="flex flex-wrap gap-2">{actions.map(action => <Button variant={action === "Approve" || action === "Submit" ? "default" : "outline"}
        key={action} disabled={write.isPending || ((action === "Reject" || action === "Return") && r.sourceType === "GhaylFlow" && !comment.trim())} onClick={() => write.mutate({ path: "requests/act",
          body: { id, expectedRevision: r.revision, action, comment } }, { onSuccess: () => setComment("") })}>{t(action)}</Button>)}</div></>}
    {write.error && <ErrorBand message={describe(write.error)} />}</EntityListCard>
    <EntityListCard className="divide-y px-4"><h2 className="py-3 font-medium">{t("history")}</h2>{history.map(h => <div key={h.revision} className="space-y-1 py-3">
      <p>{t(h.action)} · {t(h.status)} · {t("step")} {h.step+1}</p><p className="text-sm text-muted-foreground">{t("actor")} · <bdi>{h.actorId === "00000000-0000-0000-0000-000000000000" ? t("scheduler") : h.actorId}</bdi>
      {h.grantorId && <> · {t("grantor")} · <bdi>{h.grantorId}</bdi></>} · <time dateTime={h.at}>{formatDateTimeMono(h.at)}</time></p>{h.comment && <p dir="auto">{h.comment}</p>}
      {h.priorPurchase && <PriorPurchase snapshot={h.priorPurchase} />}
    </div>)}</EntityListCard>
    <EntityListCard className="space-y-2 p-4"><h2 className="font-medium">{t("attachments")}</h2>
      {attachments.map(file => <Attachment key={file} id={file} />)}
      {editable && user?.permissions.includes("Permissions.Files.Upload") && <FileDropzone
        options={{ ownerType: "WorkflowRequest", ownerId: id, visibility: Visibility.Private, category: "Document" }}
        onUploaded={file => write.mutate({ path: "requests/attachments", body: { id, fileId: file.id } })} />}
    </EntityListCard></>;
}

function Delegations() {
  const { t } = useTranslation("workflows");
  const { user } = useAuth();
  const [now, setNow] = useState(() => Date.now());
  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), 1000);
    return () => window.clearInterval(timer);
  }, []);
  const grants = useWorkflow<Grant[]>("delegations");
  const [creating, setCreating] = useState(false);
  const write = useWorkflowWrite();
  return <>{user?.permissions.includes("Permissions.Workflows.Delegate") && <Button onClick={() => setCreating(true)}>{t("grant")}</Button>}
    {creating && <GrantForm close={() => setCreating(false)} />}
    {(write.error || grants.error) && <ErrorBand message={describe(write.error || grants.error)} />}
    <EntityListCard className="divide-y px-4">{grants.data?.map(g => <div className="space-y-2 py-4" key={g.id}>
      <h2 className="font-medium">{t("scopeApprove")} · {t(g.revokedAt ? "revoked" : Date.parse(g.endsAt) <= now ? "expired" : Date.parse(g.startsAt) > now ? "scheduled" : "active")}</h2>
      <p>{t("grantor")} · <bdi>{g.grantorId}</bdi></p><p>{t("delegate")} · <bdi>{g.delegateId}</bdi></p>
      <p>{t("unit")} · <bdi>{g.unitId}</bdi></p><p>{formatDateTimeMono(g.startsAt)} – {formatDateTimeMono(g.endsAt)}</p>
      {g.revokedAt && <p>{t("revoked")} · {formatDateTimeMono(g.revokedAt)}</p>}
      {!g.revokedAt && g.grantorId === user?.id && <Button variant="outline" disabled={write.isPending}
        onClick={() => write.mutate({ path: "delegations/revoke", body: { id: g.id } })}>{t("revoke")}</Button>}
    </div>)}{!grants.data?.length && <p className="py-4">{t(grants.isPending ? "loading" : "empty")}</p>}</EntityListCard></>;
}

export function WorkflowsPage() {
  const { section, id } = useParams();
  const { t } = useTranslation("workflows");
  const { user, permissionsHydrated } = useAuth();
  const has = (permission: string) => !!user?.permissions.includes("Permissions.Workflows."+permission);
  const title = id ? "details" : section === "definitions" || section === "tasks" || section === "delegations" ? section : "requests";
  if (!permissionsHydrated) return <p>{t("loading")}</p>;
  // An active delegation may authorize a task even when Identity grants no direct approval permission.
  const allowed = id || title === "tasks" || title === "delegations" ||
    (title === "definitions" ? has("ManageDefinitions") : has("Request"));
  if (!allowed) return <ErrorBand message={t("forbidden")} />;
  return <div className="space-y-4"><EntityPageHeader icon={workflowIcons[title]} title={t(title)} />
    {id ? <RequestDetails key={id} id={id} /> : title === "definitions" ? <Paths /> : title === "delegations" ? <Delegations /> : <Requests key={title} tasks={title === "tasks"} />}
  </div>;
}
