import { apiFetch } from "@/lib/api-client";

export type PurchaseRule = { currency: string; minimum?: number | null; below?: number | null };
export type Step = { when?: PurchaseRule | null; name: string; assigneeKind: "User" | "Role" | "Unit"; targetId: string; timeZone?: string | null; arabicName?: string | null; coReviewerId?: string | null; escalationId?: string | null };
export type Definition = { id: string; familyId: string; unitId: string; version: number; name: string; preventSelfApproval: boolean; active: boolean; steps: Step[] };
export type Status = "Draft" | "Submitted" | "Pending" | "Approved" | "Rejected" | "Returned" | "Cancelled";
export type Action = "Claim" | "Release" | "Remind" | "Escalate" | "Submit" | "Approve" | "Reject" | "Return" | "Cancel";
export type RequestRow = { id: string; versionId: string; unitId: string; requesterId: string; subject: string; sourceType: string | null; sourceId: string | null; status: Status; step: number; revision: number; due?: string | null; claimedBy?: string | null; claimUntil?: string | null; firstApproval?: string | null };
export type Decision = { revision: number; priorPurchase?: string | null; action: "Revise" | Action | "Create" | "Queue"; status: Status; step: number; actorId: string; grantorId: string | null; delegationId: string | null; comment: string | null; at: string };
export type Details = {
  route?: number[] | null;
  callback?: { state: "Queued" | "Retry" | "Delivered" | "Failed"; failures: number; nextRetryAt?: string | null } | null; request: RequestRow; definition: Definition; history: Decision[]; attachments: string[]; canDecide: boolean; canEdit: boolean };
export type Grant = { id: string; unitId: string; grantorId: string; delegateId: string; permission: string; startsAt: string; endsAt: string; revokedAt: string | null };
export const readWorkflow = <T,>(path: string) => apiFetch<T>(`/api/v1/workflows/${path}`);
export const writeWorkflow = ({ path, body }: { path: string; body: object }) =>
  apiFetch<string>(`/api/v1/workflows/${path}`, { method: "POST", body: JSON.stringify(body) });
