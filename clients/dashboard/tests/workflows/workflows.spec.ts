import { expect, test } from "@playwright/test";
import { mockJsonResponse } from "../helpers/api-mocks";
import { seedAuthedSession, TEST_USER } from "../helpers/auth-seed";
import { installShellMocks } from "../helpers/shell-mocks";

const id = "00000000-0000-0000-0000-000000000081";
const path = { id, familyId: id, name: "Service review", active: true, version: 1, unitId: id,
  preventSelfApproval: true, steps: [{ name: "Supervisor", assigneeKind: "User", targetId: id }] };
const row = { id, subject: "Service hours", status: "Pending", step: 0, revision: 3, versionId: id };
test.beforeEach(async ({ page }) => {
  await seedAuthedSession(page, TEST_USER);
  await installShellMocks(page);
  await mockJsonResponse(page, "**/api/v1/identity/permissions", ["Request","Approve","Delegate","ManageDefinitions"].map(k => "Permissions.Workflows."+k));
});

test("a new version starts with the existing steps", async ({ page }) => {
  await mockJsonResponse(page, "**/api/v1/workflows/definitions", [path]);
  await page.goto("/workflows/definitions?culture=en-US");
  await page.getByRole("button", { name: "New version" }).click();
  await expect(page.getByLabel("Step name", { exact: true })).toHaveValue("Supervisor");
  await page.getByRole("button", { name: "Add step" }).click();
  await expect(page.getByLabel("Step name", { exact: true })).toHaveCount(2);
});

test("a delegated task submits the viewed revision and comment without a direct approval permission", async ({ page }) => {
  await mockJsonResponse(page, "**/api/v1/identity/permissions", []);
  await mockJsonResponse(page, "**/api/v1/workflows/tasks", [row]);
  await mockJsonResponse(page, "**/api/v1/workflows/requests/"+id, { request: row, definition: path,
    history: [], attachments: [], canDecide: true, canEdit: false });
  await mockJsonResponse(page, "**/api/v1/workflows/requests/act", id);
  await page.goto("/workflows/tasks?culture=en-US");
  await page.getByRole("link", { name: /Service hours/ }).click();
  await page.getByLabel("Comment").fill("Verified schedule");
  const posted = page.waitForRequest(r => r.url().endsWith("/requests/act"));
  await page.getByRole("button", { name: "Approve", exact: true }).click();
  expect((await posted).postDataJSON()).toEqual({ id, action: "Approve", expectedRevision: 3, comment: "Verified schedule" });
});

for (const culture of ["en-US", "ar-OM"]) {
  test("task order resets the page and follows the server across pages in " + culture, async ({ page }) => {
    await page.setViewportSize({ width: 360, height: 820 });
    const ar = culture === "ar-OM";
    const requests: string[] = [];
    await page.route("**/api/v1/workflows/tasks*", async route => {
      const url = new URL(route.request().url());
      requests.push(url.search);
      const sort = url.searchParams.get("sort") ?? "due";
      const current = url.searchParams.get("page") ?? "1";
      await route.fulfill({ json: Array.from({ length: current === "1" ? 25 : 1 }, (_, i) => ({
        ...row, id: id + i, subject: sort + "-" + current + "-" + i,
      })) });
    });
    await page.goto("/workflows/tasks?culture=" + culture);
    const order = page.getByRole("combobox", { name: ar ? "ترتيب المهام" : "Task order" });
    const next = page.getByRole("button", { name: ar ? "التالي" : "Next", exact: true });
    const first = page.locator("main a[href*='/workflows/requests/']").first();
    await expect(order).toHaveValue("due");
    await expect(first).toContainText("due-1-0");
    await next.press("Enter");
    await expect(first).toContainText("due-2-0");
    await order.press("ArrowDown");
    await expect(first).toContainText("oldest-1-0");
    await next.press("Enter");
    await expect(first).toContainText("oldest-2-0");
    await order.press("ArrowDown");
    await expect(first).toContainText("newest-1-0");
    expect(requests).toEqual(["", "?page=2", "?sort=oldest", "?page=2&sort=oldest", "?sort=newest"]);
    await order.press("Home");
    await expect(first).toContainText("due-1-0");
  });
}

test("Arabic request list uses the live RTL shell", async ({ page }) => {
  await mockJsonResponse(page, "**/api/v1/workflows/requests", [row]);
  await page.goto("/workflows/requests?culture=ar-OM");
  await expect(page.getByRole("heading", { name: "طلباتي" })).toBeVisible();
  await expect(page.locator("html")).toHaveAttribute("dir", "rtl");
  await expect(page.getByRole("link", { name: /Service hours/ })).toBeVisible();
});

test("revoked delegations retain their dates and identities", async ({ page }) => {
  await mockJsonResponse(page, "**/api/v1/workflows/delegations", [{ id, unitId: id, grantorId: TEST_USER.sub, delegateId: id,
    startsAt: "2026-01-01T10:00:00Z", endsAt: "2026-12-01T10:00:00Z", revokedAt: "2026-02-01T10:00:00Z" }]);
  await page.goto("/workflows/delegations?culture=en-US");
  await expect(page.getByRole("heading", { name: /Revoked/ })).toBeVisible();
  await expect(page.getByRole("button", { name: "Revoke", exact: true })).toHaveCount(0);
});

test("purchase preview uses the unsaved limits and clears old results when the sample changes", async ({ page }) => {
  await mockJsonResponse(page, "**/api/v1/workflows/definitions", [path]);
  await page.route("**/api/v1/workflows/flow/preview", async route => {
    const body = route.request().postDataJSON();
    expect(body.unitId).toBe(id);
    expect(body.rules).toEqual([null, { currency: "OMR", minimum: 50 }]);
    await route.fulfill({ json: body.amount >= 50 ? [0, 1] : [0] });
  });
  await page.goto("/workflows/definitions?culture=en-US");
  await page.getByRole("button", { name: "New version" }).click();
  await page.getByRole("button", { name: "Add step" }).click();
  await page.getByLabel("Step name", { exact: true }).last().fill("Finance");
  await page.getByLabel("Require this step only for matching purchases").check();
  const simulate = page.getByRole("button", { name: "Preview route" });
  await simulate.click();
  await expect(page.getByText("Finance · Skipped")).toBeVisible();
  await expect(page.locator("fieldset [role=status]")).toContainText("below the minimum of 50 OMR");
  await page.getByLabel("Sample amount").fill("12.7500");
  await expect(simulate).toBeDisabled();
  await expect(page.locator("fieldset [role=status]")).toBeEmpty();
  await page.getByLabel("Sample amount").fill("50");
  await expect(page.getByText("Finance · Skipped")).toHaveCount(0);
  await simulate.click();
  await expect(page.getByText("Finance · Required")).toBeVisible();
  await expect(page.locator("fieldset [role=status]")).not.toContainText("minimum");
});

test("Arabic preview explains exclusive thresholds and currency only for a server skip", async ({ page }) => {
  await page.setViewportSize({ width: 360, height: 780 });
  const when = { currency: "OMR", minimum: 5, below: 12.75 };
  await mockJsonResponse(page, "**/api/v1/workflows/definitions", [{ ...path,
    steps: [...path.steps, { ...path.steps[0], name: "Finance", when }] }]);
  await page.route("**/api/v1/workflows/flow/preview", async route => {
    const data = route.request().postDataJSON();
    expect(data.rules).toEqual([null, when]);
    await route.fulfill({ json: data.currency === "EUR" ? [0, 1] : [0] });
  });
  await page.goto("/workflows/definitions?culture=ar-OM");
  await page.getByRole("button", { name: "إصدار جديد" }).click();
  const button = page.getByRole("button", { name: "معاينة المسار" });
  const status = page.locator("fieldset [role=status]");
  await button.press("Enter");
  await expect(status).toContainText("مبلغًا أقل من 12.75 OMR");
  await page.getByLabel("عملة للتجربة").fill("USD");
  await expect(status).toBeEmpty();
  await button.press("Enter");
  await expect(status).toContainText("عملة OMR");
  await page.getByLabel("عملة للتجربة").fill("EUR");
  await button.press("Enter");
  await expect(status).toContainText("Finance");
  await expect(status).not.toContainText("عملة OMR");
});
