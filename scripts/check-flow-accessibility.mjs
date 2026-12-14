// Run against a disposable development stack with seeded demo accounts.
import assert from "node:assert/strict";
import { createRequire } from "node:module";
import { ADMIN_DEMO_ACCOUNTS } from "../clients/admin/src/pages/login.demo-accounts.ts";
import { DEMO_ACCOUNT_GROUPS } from "../clients/dashboard/src/pages/login.demo-accounts.ts";

const require = createRequire(new URL("../clients/dashboard/package.json", import.meta.url));
const { chromium } = require("@playwright/test");
const browser = await chromium.launch();
let failures = 0;
try {
  for (const admin of [false, true]) {
    const origin = admin ? "http://localhost:5173" : "http://localhost:5174";
    const account = admin ? ADMIN_DEMO_ACCOUNTS[0] :
      DEMO_ACCOUNT_GROUPS.find(g => g.tenant === "acme").accounts.find(a => a.tier === "basic");
    const page = await browser.newPage();
    page.setDefaultTimeout(12000);
    await page.goto(origin + "/login");
    const config = await page.request.get(origin + "/config.json").then(r => r.json());
    if (!admin) assert.equal(config.demoMode, true);
    assert.equal(new URL(config.apiBase || origin).hostname, "localhost");
    assert.equal(new URL(page.url()).origin, origin);
    for (const field of ["tenant", "email", "password"]) await page.locator("#" + field).fill(account[field]);
    await page.keyboard.press("Enter");
    await page.waitForURL(url => url.origin === origin && !url.pathname.includes("login"));
    for (const locale of ["ar-OM", "en-US"]) for (const theme of ["light", "dark"]) {
      await page.evaluate(([key, value]) => localStorage.setItem(key, value),
        [admin ? "GhaylFlow.admin.theme" : "GhaylFlow.theme", theme]);
      await page.goto(origin + (admin ? "/" : "/flow") + "?culture=" + locale);
      await page.locator(admin ? "main h1" : "[name=subject]").first().waitFor();
      await page.evaluate(() => document.fonts.ready);
      assert.equal(await page.locator("html").getAttribute("dir"), locale === "ar-OM" ? "rtl" : "ltr");
      assert.equal(await page.evaluate(() => document.documentElement.classList.contains("dark")), theme === "dark");
      await page.addScriptTag({ path: require.resolve("axe-core/axe.min.js") });
      for (const width of [360, 768, 1440]) {
        await page.setViewportSize({ width, height: 860 });
        await page.waitForTimeout(350);
        const target = page.locator(admin ? 'main a[href="/tenants"]' : '[name=subject]').first();
        await page.evaluate(() => document.activeElement?.blur());
        for (let i = 0; i < 100; i++) {
          await page.keyboard.press("Tab");
          if (await target.evaluate(el => el === document.activeElement)) break;
        }
        const focused = await target.evaluate(el => {
          const style = getComputedStyle(el);
          return el.matches(":focus-visible") &&
            (style.outlineStyle !== "none" || style.boxShadow !== "none");
        });
        assert(focused, "No visible keyboard focus on " + target);
        await page.keyboard.press("Shift+Tab");
        assert.equal(await target.evaluate(el => el === document.activeElement), false);
        await page.keyboard.press("Tab");
        assert(await target.evaluate(el => el === document.activeElement));
        const report = await page.evaluate(async () => {
          const result = await window.axe.run(document, { runOnly: ["color-contrast", "label", "button-name", "link-name", "select-name", "tabindex"] });
          return {
            overflow: document.documentElement.scrollWidth > innerWidth,
            incomplete: result.incomplete.map(r => [r.id, r.nodes.map(n => n.target)]),
            issues: result.violations.map(r => [r.id, r.nodes.length, r.nodes.map(n => [n.target, n.failureSummary])]),
          };
        });
        if (report.overflow || report.issues.length || report.incomplete.length) failures++;
        console.log(origin, locale, theme, width, JSON.stringify(report));
      }
    }
    await page.close();
  }
  assert.equal(failures, 0);
} finally {
  await browser.close();
}
