// Run only against a disposable local Aspire development stack. Creates synthetic records.
import assert from "node:assert/strict";
import { createRequire } from "node:module";
import { DEMO_ACCOUNT_GROUPS } from "../clients/dashboard/src/pages/login.demo-accounts.ts";
import ar from "../clients/dashboard/src/locales/ar-OM/workflows.json" with { type: "json" };

const { chromium } = createRequire(new URL("../clients/dashboard/package.json", import.meta.url))("@playwright/test");
const origin = "http://localhost:5174";
const key = crypto.randomUUID().slice(0, 8);
const browser = await chromium.launch();

async function login(tier, locale) {
  const account = DEMO_ACCOUNT_GROUPS.find(g => g.tenant === "acme").accounts.find(a => a.tier === tier);
  const page = await browser.newPage({ viewport: { width: locale === "ar-OM" ? 360 : 1280, height: 860 } });
  page.setDefaultTimeout(15000);
  await page.goto(origin + "/login?culture=" + locale);
  const config = await page.request.get(origin + "/config.json").then(res => res.json());
  assert.equal(config.demoMode, true);
  assert.equal(new URL(config.apiBase || origin).hostname, "localhost");
  assert.equal(new URL(page.url()).origin, origin);
  await page.locator("#tenant").fill(account.tenant);
  await page.locator("#email").fill(account.email);
  await page.locator("#password").fill(account.password);
  await page.locator("button[type=submit]").click();
  await page.waitForURL(url => url.origin === origin && !url.pathname.includes("login"));
  return page;
}

// Use the dashboard's authenticated client inside the appropriate browser session.
function api(page, path, data) {
  return page.evaluate(async ({ path, data }) => {
    const { apiFetch } = await import("/src/lib/api-client.ts");
    return apiFetch("/api/v1/" + path, data ? { method: "POST", body: JSON.stringify(data) } : {});
  }, { path, data });
}

try {
  const admin = await login("tenant-admin", "en-US");
  const requester = await login("basic", "ar-OM");
  const reviewer = await api(admin, "identity/profile");
  const buyer = await api(requester, "identity/profile");
  assert.notEqual(buyer.id, reviewer.id);
  const typeId = await api(admin, "organizations/types", { name: "Type-" + key });
  const unitId = await api(admin, "organizations/units", { typeId, name: "Review " + key, code: key });
  await api(admin, "organizations/units/" + unitId + "/grants", {
    id: unitId, userId: buyer.id, permission: "Permissions.Workflows.Request", includeDescendants: false,
    validFromUtc: new Date(Date.now() - 60000).toISOString(),
  });
  const version = await api(admin, "workflows/definitions", {
    unitId, name: "Paper " + key, preventSelfApproval: true,
    steps: [{ name: "Manager", arabicName: "المدير", assigneeKind: "User", targetId: reviewer.id }],
  });
  await api(admin, "workflows/definitions/activate", { id: version });
  if (process.argv.includes("--keyboard-matrix")) {
    const { keyboardMatrix } = await import("./flow-keyboard.mjs");
    await keyboardMatrix({ admin, requester, origin, version, api, reviewer });
  }
  await requester.goto(origin + "/flow?culture=ar-OM");
  await requester.locator("[name=subject]").fill("ورق " + key);
  await requester.locator("[name=amount]").fill("12.750");
  await requester.locator("[name=currency]").fill("OMR");
  await requester.locator("[name=due]").fill("2031-04-03");
  await requester.locator("select[name=versionId]").selectOption(version);
  await requester.getByRole("button", { name: ar.productSave }).click();
  await requester.waitForURL(/workflows\/requests\//);
  const id = new URL(requester.url()).pathname.split("/").pop();
  await requester.getByRole("button", { name: ar.Submit, exact: true }).click();
  await requester.getByText(ar.Pending).first().waitFor();
  await admin.goto(origin + "/workflows/requests/" + id + "?culture=en-US");
  await admin.getByRole("button", { name: "Reject", exact: true }).waitFor();
  assert(await admin.getByRole("button", { name: "Reject", exact: true }).isDisabled());
  await admin.getByRole("button", { name: "Approve", exact: true }).click();
  await admin.getByText(/Approved/).first().waitFor();
  await requester.reload();
  await requester.getByText(ar.Approved).first().waitFor();
  const result = await api(requester, "workflows/requests/" + id);
  assert.equal(result.request.status, "Approved");
  assert.equal(result.definition.id, version);
  assert.deepEqual(result.history.map(h => h.action), ["Create", "Submit", "Queue", "Approve"]);
  assert.equal(result.history.at(-1).actorId, reviewer.id);
  assert.equal(await requester.locator("html").getAttribute("dir"), "rtl");
  assert(await requester.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth));
  console.log("Live Flow passed with two sessions and four persisted history events.");
} finally {
  await browser.close();
}
