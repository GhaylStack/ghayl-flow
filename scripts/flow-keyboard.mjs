import assert from "node:assert/strict";
import ar from "../clients/dashboard/src/locales/ar-OM/workflows.json" with { type: "json" };
import en from "../clients/dashboard/src/locales/en-US/workflows.json" with { type: "json" };

async function tabTo(page, target) {
  await target.waitFor();
  for (let i = 0; i < 100; i++) {
    await page.keyboard.press("Tab");
    if (await target.evaluate(el => el === document.activeElement)) {
      assert(await target.evaluate(el => el.matches(":focus-visible") &&
        (getComputedStyle(el).outlineStyle !== "none" || getComputedStyle(el).boxShadow !== "none")));
      return;
    }
  }
  throw new Error("Keyboard cannot reach " + target);
}

// Chromium can use the Windows short-date order even when navigator.language is en-US.
// Probe a separate native control so the purchase itself is still entered only by keyboard.
async function dueDateKeys(context) {
  const probe = await context.browser().newPage();
  try {
    await probe.setContent('<input type="date">');
    const input = probe.locator("input");
    for (const keys of ["04032031", "03042031", "20310403"]) {
      await input.fill("");
      await input.focus();
      await probe.keyboard.type(keys);
      if (await input.inputValue() === "2031-04-03") return keys;
      await input.blur();
    }
    throw new Error("Unsupported native date input order");
  } finally {
    await probe.close();
  }
}

export async function keyboardMatrix({ admin, requester, origin, version, api, reviewer }) {
  const due = await dueDateKeys(requester.context());
  for (const [locale, t] of [["ar-OM", ar], ["en-US", en]]) {
    for (const theme of ["light", "dark"]) for (const width of [360, 768, 1440]) {
      const open = async (page, path) => {
        await page.setViewportSize({ width, height: 860 });
        await page.evaluate(value => localStorage.setItem("GhaylFlow.theme", value), theme);
        await page.goto(origin + path + "?culture=" + locale);
        await page.waitForFunction(([dir, dark]) => document.documentElement.dir === dir &&
          document.documentElement.classList.contains("dark") === dark, [t === ar ? "rtl" : "ltr", theme === "dark"]);
      };
      await open(requester, "/flow");
      const fields = Object.entries({ amount: "12.750", currency: "OMR", due, subject: t === ar ? "ورق" : "Paper" });
      for (const [name, value] of fields) {
        const input = requester.locator('[name="' + name + '"]');
        await tabTo(requester, input);
        await requester.keyboard.type(value);
        if (name === "due") assert.equal(await input.inputValue(), "2031-04-03");
      }
      const select = requester.locator("select[name=versionId]");
      await select.locator('option[value="' + version + '"]').waitFor({ state: "attached" });
      await tabTo(requester, select);
      await requester.keyboard.press("Home");
      for (let i = 0, n = await select.locator("option").count(); i < n && await select.inputValue() !== version; i++)
        await requester.keyboard.press("ArrowDown");
      assert.equal(await select.inputValue(), version);
      async function activate(page, name) {
        await tabTo(page, page.getByRole("button", { name, exact: true }));
        assert(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
        await page.keyboard.press("Enter");
      }
      await activate(requester, t.productSave);
      await requester.waitForURL(/workflows\/requests\//);
      const path = new URL(requester.url()).pathname;
      await activate(requester, t.Submit);
      await requester.getByText(t.Pending).first().waitFor();
      await open(admin, path);
      await activate(admin, t.Approve);
      await admin.getByText(t.Approved).first().waitFor();
      await requester.reload();
      await requester.getByText(t.Approved).first().waitFor();
      const result = await api(requester, path.slice(1));
      assert.equal(result.request.status, "Approved");
      assert.equal(result.definition.id, version);
      assert.deepEqual(result.history.map(h => h.action), ["Create", "Submit", "Queue", "Approve"]);
      assert.equal(result.history.at(-1).actorId, reviewer.id);
      console.log("Keyboard journey passed", locale, theme, width);
    }
  }
}
