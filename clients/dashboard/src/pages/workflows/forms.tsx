import { useId, useState } from "react";
import { useMutation, useQuery } from "@tanstack/react-query";
import { useTranslation } from "react-i18next";
import { listRoles } from "@/api/identity";
import { apiFetch } from "@/lib/api-client";
import type { Definition, Step } from "@/api/workflows";
import { useWorkflow } from "./hooks";
import { UserPicker } from "@/components/identity/user-picker";
import { EntityListCard, ErrorBand, Field } from "@/components/list";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { describe } from "@/lib/list-helpers";
import { useWorkflowWrite } from "./hooks";

const selectStyle = "w-full rounded-md border border-input bg-background px-3 py-2 text-sm";
export function Choice({ label, value, options, change }: { label: string; value: string; options: { id: string; name: string }[]; change: (id: string) => void }) {
  const { t } = useTranslation("workflows");
  const id = useId();
  return <Field id={id} label={label}><select id={id} className={selectStyle} required value={value} onChange={e => change(e.target.value)}>
    <option value="">{t("select")}</option>{options.map(o => <option key={o.id} value={o.id}>{o.name}</option>)}</select></Field>;
}
function UnitChoice({ value, change, permission = "ManageDefinitions" }: { value: string; change: (id: string) => void; permission?: "Delegate" | "ManageDefinitions" }) {
  const { t, i18n } = useTranslation("workflows");
  const units = useWorkflow<{ id: string; name: string; arabicName?: string }[]>("units?permission=Permissions.Workflows."+permission);
  return <><Choice label={t("unit")} value={value} change={change} options={(units.data ?? [])
    .map(u => ({ id: u.id, name: i18n.language.startsWith("ar") && u.arabicName || u.name }))} />
    {units.error && <ErrorBand message={describe(units.error)} />}</>;
}
function Target({ step, update }: { step: Step; update: (s: Step) => void }) {
  const { t } = useTranslation("workflows");
  const roles = useQuery({ queryKey: ["workflow-role-options"], queryFn: listRoles, enabled: step.assigneeKind === "Role" });
  const change = (id: string) => update({ ...step, targetId: id });
  if (step.assigneeKind === "User") return <UserPicker value={step.targetId || null} onChange={v => change(v ?? "")} />;
  if (step.assigneeKind === "Unit") return <UnitChoice value={step.targetId} change={change} />;
  return <><Choice label={t("Role")} options={roles.data ?? []} value={step.targetId} change={change} />{roles.error && <ErrorBand message={describe(roles.error)} />}</>;
}
function Preview({ unit, steps }: { unit: string; steps: Step[] }) {
  const { t, i18n } = useTranslation("workflows");
  const [amount, setAmount] = useState("12.750");
  const [currency, setCurrency] = useState("OMR");
  const body = JSON.stringify({ unitId: unit, amount: Number(amount), currency, rules: steps.map(step => step.when ?? null) });
  const preview = useMutation({ mutationFn: (payload: string) =>
    apiFetch<number[]>("/api/v1/workflows/flow/preview", { method: "POST", body: payload }) });
  const validSample = !!unit && /^[A-Z]{3}$/.test(currency) &&
    /^[0-9]{1,12}([.][0-9]{1,3})?$/.test(amount) && Number(amount) > 0;
  const current = validSample && preview.variables === body;
  // Only explain omissions in the server's response for this exact simulation.
  function reason(rule: Step["when"]) {
    if (!rule) return null;
    if (rule.currency !== currency) return <>{t("ruleCurrency")} <bdi>{rule.currency}</bdi></>;
    if (rule.minimum != null && Number(amount) < rule.minimum)
      return <>{t("ruleMinimum")} <bdi dir="ltr">{rule.minimum} {currency}</bdi></>;
    if (rule.below != null && Number(amount) >= rule.below)
      return <>{t("ruleBelow")} <bdi dir="ltr">{rule.below} {currency}</bdi></>;
    return null;
  }
  const preventSubmit = (e: React.KeyboardEvent<HTMLInputElement>) => {
    if (e.key === "Enter") e.preventDefault();
  };
  return <fieldset className="space-y-2 rounded-md border p-3">
    <legend>{t("simulation")}</legend>
    <p className="text-sm text-muted-foreground">{t("sampleHint")}</p>
    <div className="grid gap-2 sm:grid-cols-2">
      <label>{t("sampleAmount")}<Input onKeyDown={preventSubmit} dir="ltr" inputMode="decimal" value={amount} onChange={e => setAmount(e.target.value)} /></label>
      <label>{t("sampleCurrency")}<Input onKeyDown={preventSubmit} dir="ltr" maxLength={3} value={currency} onChange={e => setCurrency(e.target.value.toUpperCase())} /></label>
    </div>
    <Button type="button" variant="outline" disabled={!validSample || preview.isPending}
      onClick={() => preview.mutate(body)}>{t("previewRoute")}</Button>
    {current && preview.error && <ErrorBand message={t("invalidRule")} />}
    <div role="status" aria-atomic="true">
      {current && preview.data && <ol className="list-decimal ps-5">
        {steps.map((step, index) => {
          const included = preview.data!.includes(index);
          const explanation = !included && reason(step.when);
          return <li key={index}><bdi>{(i18n.language.startsWith("ar") && step.arabicName) || step.name || t("step")}</bdi>
            {" · "}{t(included ? "included" : "skipped")}
            {explanation && <p className="text-sm">{explanation}</p>}</li>;
        })}
      </ol>}
    </div>
  </fieldset>;
}

const blank = (): Step => ({ name: "", assigneeKind: "User", targetId: "" });
export function PathEditor({ initial, close }: { initial?: Definition; close: () => void }) {
  const { t } = useTranslation("workflows");
  const [steps, setSteps] = useState(() => initial?.steps ?? [blank()]);
  const [unit, setUnit] = useState(initial?.unitId ?? "");
  const conditional = steps.some(step => step.when);
  const invalid = steps.some((step, index) => step.when && (!index ||
    (!step.when.minimum && !step.when.below) ||
    (step.when.minimum != null && step.when.below != null && step.when.minimum >= step.when.below)));
  const write = useWorkflowWrite();
  return <EntityListCard className="p-4"><form className="space-y-4" onSubmit={e => {
    e.preventDefault(); const form = new FormData(e.currentTarget);
    write.mutate({ path: "definitions", body: { name: form.get("name"), familyId: initial?.familyId ?? null,
      unitId: unit, preventSelfApproval: conditional || form.has("self"), steps } }, { onSuccess: close });
  }}>
    <Field id="workflow-path-name" label={t("name")}><Input id="workflow-path-name" name="name" required maxLength={160} defaultValue={initial?.name} /></Field>
    {!initial && <UnitChoice value={unit} change={setUnit} />}
    <label className="flex items-center gap-2"><input type="checkbox" name="self" key={String(conditional)} disabled={conditional} defaultChecked={conditional || (initial?.preventSelfApproval ?? true)} />{t("self")}</label>
    {steps.map((step, index) => {
      const update = (s: Step) => setSteps(ss => ss.map((old, i) => i === index ? s : old));
      return <fieldset key={index} className="space-y-2 rounded-md border p-3"><legend>{t("step")} {index+1}</legend>
        <Field id={`workflow-step-name-${index}`} label={t("stepName")}><Input id={`workflow-step-name-${index}`} required value={step.name} onChange={e => update({ ...step, name: e.target.value })} /></Field>
        <label className="block">{t("stepArabic")}<Input required dir="rtl" maxLength={160} value={step.arabicName ?? ""} onChange={e => update({ ...step, arabicName: e.target.value })} /></label>
        <Choice label={t("assignee")} value={step.assigneeKind} options={(["User","Role","Unit"] as const).map(id => ({ id, name: t(id) }))}
          change={k => update({ ...step, assigneeKind: k as Step["assigneeKind"], coReviewerId: null, targetId: "" })} />
        <label className="block">{t("zone")}<Input dir="ltr" maxLength={100} placeholder="Asia/Muscat" value={step.timeZone ?? ""}
          onChange={e => update({ ...step, timeZone: e.target.value || null })} /></label>
        {index > 0 && <label className="flex items-center gap-2">
          <input type="checkbox" checked={!!step.when} onChange={e => update({ ...step,
            when: e.target.checked ? { currency: "OMR", minimum: 50 } : null })} />{t("conditional")}
        </label>}
        {step.when && <div className="grid gap-2 sm:grid-cols-3">
          <label>{t("productCurrency")}<Input required dir="ltr" maxLength={3} pattern="[A-Z]{3}" value={step.when.currency}
            onChange={e => update({ ...step, when: { ...step.when!, currency: e.target.value.toUpperCase() } })} /></label>
          {(["minimum", "below"] as const).map(field => <label key={field}>{t(field)}
            <Input dir="ltr" type="number" min="0.001" max="999999999999.999" step="0.001" value={step.when![field] ?? ""}
              onChange={e => update({ ...step, when: { ...step.when!, [field]: e.target.value ? Number(e.target.value) : null } })} />
          </label>)}
        </div>}
        <Target step={step} update={update} />
        {step.assigneeKind === "User" && <fieldset><legend>{t("secondReviewer")}</legend>
          <UserPicker placeholder={t("secondReviewer")} value={step.coReviewerId ?? null} onChange={id => update({ ...step, coReviewerId: id })} /></fieldset>}
        <fieldset><legend>{t("supervisor")}</legend>
          <UserPicker placeholder={t("supervisor")} value={step.escalationId ?? null} onChange={id => update({ ...step, escalationId: id })} /></fieldset>
        {steps.length > 1 && <Button disabled={index === 0 && !!steps[1].when} type="button" variant="outline" onClick={() => setSteps(ss => ss.filter((_, i) => i !== index))}>{t("remove")}</Button>}
      </fieldset>;
    })}
    <Button type="button" variant="outline" onClick={() => setSteps(ss => [...ss, blank()])}>{t("addStep")}</Button>
    {write.error && <ErrorBand message={describe(write.error)} />}
    {conditional && <Preview unit={unit} steps={steps} />}
    {invalid && <p role="alert">{t("invalidRule")}</p>}
    <div className="flex gap-2"><Button disabled={write.isPending || invalid || steps.some(s => !s.targetId)}>{t("save")}</Button><Button type="button" variant="ghost" onClick={close}>{t("close")}</Button></div>
  </form></EntityListCard>;
}
export function GrantForm({ close }: { close: () => void }) {
  const { t } = useTranslation("workflows");
  const [unit, setUnit] = useState("");
  const [delegate, setDelegate] = useState<string | null>(null);
  const write = useWorkflowWrite();
  return <EntityListCard className="p-4"><form className="space-y-3" onSubmit={e => {
    e.preventDefault(); const f = new FormData(e.currentTarget);
    const date = (key: string) => new Date(String(f.get(key))).toISOString();
    write.mutate({ path: "delegations", body: { unitId: unit, delegateId: delegate, permission: "Permissions.Workflows.Approve",
      startsAt: date("start"), endsAt: date("end") } }, { onSuccess: close });
  }}><UnitChoice value={unit} change={setUnit} permission="Delegate" /><UserPicker value={delegate} onChange={setDelegate} placeholder={t("delegate")} />
    {(["start","end"] as const).map(key => <Field key={key} id={`workflow-delegation-${key}`} label={t(key)}><Input id={`workflow-delegation-${key}`} type="datetime-local" name={key} required /></Field>)}
    {write.error && <ErrorBand message={describe(write.error)} />}
    <Button disabled={!delegate || write.isPending}>{t("grant")}</Button> <Button type="button" variant="ghost" onClick={close}>{t("close")}</Button>
  </form></EntityListCard>;
}
