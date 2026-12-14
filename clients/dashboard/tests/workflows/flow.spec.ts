import { expect, test } from "@playwright/test";
import { mockJsonResponse } from "../helpers/api-mocks";
import { seedAuthedSession, TEST_USER } from "../helpers/auth-seed";
import { installShellMocks } from "../helpers/shell-mocks";

const id = "00000000-0000-0000-0000-000000000081";
const path = { id, familyId: id, name: "Service review", active: true, version: 1, unitId: id,
  preventSelfApproval: true, steps: [{ name: "Supervisor", assigneeKind: "User", targetId: id }] };

for (const [language, title] of [["ar-OM", "موافقات الشراء"], ["en-US", "Purchase approvals"]] as const) {
  test("Requester totals respect currency, status and local overdue dates " + language, async ({ page }) => {
    const ar = language === "ar-OM";
    await page.setViewportSize({ width: 360, height: 812 });
    await page.clock.setFixedTime(new Date("2031-04-03T20:00:00Z"));
    await seedAuthedSession(page, TEST_USER);
    await installShellMocks(page);
    await mockJsonResponse(page, "**/api/v1/identity/permissions", ["Permissions.Workflows.Request"]);
    await mockJsonResponse(page, "**/api/v1/workflows/definitions", [path,
      { ...path, id: "utc", steps: [{ ...path.steps[0], timeZone: "UTC" }] }]);
    const purchase = (key: string, amount: number, status = "Pending", currency = "OMR", versionId = id) => ({
      id: key, currency, amount, due: "2031-04-03",
      request: { id: key, subject: key, versionId, status, step: 0 },
    });
    await mockJsonResponse(page, "**/api/v1/workflows/flow", [
      ...Array.from({ length: 10 }, (_, index) => purchase("Bulk-" + index, 999999999999.999)),
      purchase("Paper", 0.001, "Returned"), purchase("Denied", 0.002, "Rejected"),
      purchase("Pens", 0.1, "Pending", "USD"), purchase("Ink", 0.2, "Pending", "USD", "utc"),
    ]);
    await page.goto("/flow?culture=" + language);
    const summary = page.getByRole("status").filter({ hasText: ar ? "المبالغ المطلوبة" : "Requested amounts" });
    await expect(summary).toContainText("9999999999999.993 OMR");
    await expect(summary).toContainText("0.300 USD");
    await page.getByRole("checkbox", { name: ar ? "المتأخرة فقط" : "Overdue only" }).press("Space");
    await expect(summary).toContainText("9999999999999.991 OMR");
    await expect(summary).toContainText("0.100 USD");
    await page.getByRole("combobox", { name: ar ? "حالة الطلب" : "Request status" }).selectOption("Returned");
    await expect(summary).toContainText("0.001 OMR");
    await expect(summary).not.toContainText("USD");
    await page.getByRole("searchbox").fill("Pens");
    await expect(summary).toContainText("(0)");
    await page.getByRole("button", { name: ar ? "مسح عوامل التصفية" : "Clear filters" }).press("Enter");
    await expect(summary).toContainText("(14)");
    await expect(page.getByRole("searchbox")).toHaveValue("");
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true);
  });

  for (const width of [360, 768, 1440]) for (const theme of ["light", "dark"]) test("Flow requester workspace " + language + " " + theme + " " + width, async ({ page }) => {
    await page.setViewportSize({ width, height: 812 });
    await page.addInitScript(mode => localStorage.setItem("GhaylFlow.theme", mode), theme);
    await seedAuthedSession(page, TEST_USER);
    await installShellMocks(page);
    await mockJsonResponse(page, "**/api/v1/identity/permissions", ["Permissions.Workflows.Request", "Permissions.Workflows.ManageDefinitions"]);
    const blocked = { ...path, id: "blocked", name: "Self approval", steps: [{ ...path.steps[0], coReviewerId: TEST_USER.sub }] };
    await mockJsonResponse(page, "**/api/v1/workflows/definitions", [path, blocked]);
    await mockJsonResponse(page, "**/api/v1/workflows/flow*", []);
    await page.goto("/flow?culture=" + language);
    await expect(page.getByRole("heading", { name: title })).toBeVisible();
    await expect(page.locator("html")).toHaveAttribute("dir", language === "ar-OM" ? "rtl" : "ltr");
    expect(await page.locator("html").evaluate(el => el.classList.contains("dark"))).toBe(theme === "dark");
    await page.locator("input[name=subject]").fill("PO-142 ورق");
    const amount = page.locator("input[name=amount]");
    await amount.fill("12.7500");
    expect(await amount.evaluate(el => (el as HTMLInputElement).validity.customError)).toBeTruthy();
    await amount.fill("12.750");
    expect(await amount.evaluate(el => (el as HTMLInputElement).validity.valid)).toBeTruthy();
    await page.locator("input[name=currency]").fill("OMR");
    await page.locator("input[name=due]").fill("2031-04-03");
    await expect(page.locator('option[value="blocked"]')).toHaveCount(0);
    await page.locator("select[name=versionId]").selectOption(id);
    await page.locator("select[name=versionId]").press("Tab");
    await expect(page.locator("form button").last()).toBeFocused();
    await page.screenshot({ path: test.info().outputPath("flow.png") });
    const sent = page.waitForRequest(r => r.method() === "POST" && r.url().endsWith("/workflows/flow"));
    await page.route("**/api/v1/workflows/flow", route => route.fulfill({ status: 409, json: { title: "Conflict" } }));
    await page.keyboard.press("Enter");
    expect((await sent).postDataJSON()).toMatchObject({ versionId: id, amount: 12.75, currency: "OMR", subject: "PO-142 ورق" });
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBeTruthy();
  });
}

for (const notice of ["Remind", "Escalate"] as const) {
  test("Hide delivered notice for the current stage " + notice, async ({ page }) => {
    await seedAuthedSession(page, TEST_USER);
    await installShellMocks(page);
    const request = { id, versionId: id, subject: "Paper", sourceType: "GhaylFlow", status: "Pending", step: 0, revision: 4 };
    const definition = { ...path, steps: [{ ...path.steps[0], escalationId: id }] };
    const event = { status: "Pending", step: 0, at: "2020-01-01T00:00:00Z", actorId: id };
    const history = [{ ...event, revision: 3, action: "Queue" }, { ...event, revision: 4, action: notice }];
    await mockJsonResponse(page, "**/api/v1/identity/permissions", ["Permissions.Workflows.Request"]);
    await mockJsonResponse(page, "**/api/v1/workflows/requests/" + id,
      { request, definition, history, canEdit: true, canDecide: false, attachments: [] });
    await mockJsonResponse(page, "**/api/v1/workflows/flow*", [{ id, request, amount: 12.750, currency: "OMR", due: "2020-01-01" }]);
    await page.goto("/workflows/requests/" + id + "?culture=en-US");
    await expect(page.getByText("12.75 OMR")).toBeVisible();
    await expect(page.getByRole("button", { name: "Send reminder" })).toHaveCount(0);
    await expect(page.getByRole("button", { name: "Escalate overdue request" })).toHaveCount(notice === "Remind" ? 1 : 0);
  });
}

for (const [locale, loading, retry, empty] of [
  ["ar-OM", "جارٍ التحميل…", "إعادة المحاولة", "لا توجد سجلات للعرض"],
  ["en-US", "Loading…", "Retry", "No records to show"],
] as const) {
  test("Flow loading, failure and keyboard recovery " + locale, async ({ page }) => {
    await seedAuthedSession(page, TEST_USER);
    await installShellMocks(page);
    await mockJsonResponse(page, "**/api/v1/identity/permissions", ["Permissions.Workflows.Request"]);
    await mockJsonResponse(page, "**/api/v1/workflows/definitions", []);
    let recover = false;
    let release!: () => void;
    const pending = new Promise<void>(resolve => { release = resolve; });
    await page.route("**/api/v1/workflows/flow*", async route => {
      await pending;
      await route.fulfill(recover ? { status: 200, json: [] } : { status: 503, json: { title: "503" } });
    });
    await page.goto("/flow?culture=" + locale);
    await expect(page.getByRole("status").filter({ hasText: loading }).first()).toBeVisible();
    release();
    const button = page.getByRole("button", { name: retry, exact: true });
    await expect(button).toBeVisible({ timeout: 15000 });
    recover = true;
    await button.press("Enter");
    await expect(page.getByText(empty, { exact: true })).toBeVisible();
    await expect(page.locator("form button").last()).toBeDisabled();
  });
}
