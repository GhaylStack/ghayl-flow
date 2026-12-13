import { expect, test } from "@playwright/test";
import { mockJsonResponse } from "../helpers/api-mocks";
import { seedAuthedSession, TEST_USER } from "../helpers/auth-seed";
import { installShellMocks } from "../helpers/shell-mocks";

const id = "00000000-0000-0000-0000-000000000081";
const path = { id, familyId: id, name: "Service review", active: true, version: 1, unitId: id,
  preventSelfApproval: true, steps: [{ name: "Supervisor", assigneeKind: "User", targetId: id }] };

for (const [language, title] of [["ar-OM", "موافقات الشراء"], ["en-US", "Purchase approvals"]] as const) {
  test("Flow requester workspace " + language, async ({ page }) => {
    await page.setViewportSize({ width: 375, height: 812 });
    await seedAuthedSession(page, TEST_USER);
    await installShellMocks(page);
    await mockJsonResponse(page, "**/api/v1/identity/permissions", ["Permissions.Workflows.Request", "Permissions.Workflows.ManageDefinitions"]);
    await mockJsonResponse(page, "**/api/v1/workflows/definitions", [path]);
    await mockJsonResponse(page, "**/api/v1/workflows/flow*", []);
    await page.goto("/flow?culture=" + language);
    await expect(page.getByRole("heading", { name: title })).toBeVisible();
    await expect(page.locator("input[name=subject]")).toBeVisible();
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBeTruthy();
  });
}
