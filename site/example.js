// All illustrations use fixed examples. Never read workspace records or store choices.
(() => {
  const lab = document.querySelector(".lab");
  const ar = document.documentElement.lang === "ar";
  const t = (en, arabic) => ar ? arabic : en;
  const tone = "var(--tone)", bg = "var(--paper)", panel = "var(--panel)";
  const line = "var(--line)", ink = "var(--ink)", sub = "var(--sub)";
  const rect = (x, y, w, h, fill, r = 6, stroke = "none", opacity = 1) =>
    `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${fill}" stroke="${stroke}" opacity="${opacity}"/>`;
  const path = (d, stroke = tone, width = 2, fill = "none", dash = "", opacity = 1) =>
    `<path d="${d}" stroke="${stroke}" stroke-width="${width}" fill="${fill}" stroke-dasharray="${dash}" opacity="${opacity}" stroke-linecap="round" stroke-linejoin="round"/>`;
  const dot = (x, y, r, fill = tone, stroke = "none", opacity = 1) =>
    `<circle cx="${x}" cy="${y}" r="${r}" fill="${fill}" stroke="${stroke}" opacity="${opacity}"/>`;
  const label = (x, y, value, cls = "") =>
    `<text x="${x}" y="${y}" class="${cls}" text-anchor="middle" direction="${/[\u0600-\u06ff]/.test(value) ? "rtl" : "ltr"}">${value}</text>`;
  const scenarios = ["450 OMR", "500 OMR", "750 OMR"];
  function illustrate(i) {
    const finance = i > 0;
    const arrow = (d, on) => path(d, on ? tone : sub, on ? 3 : 1.4, "none", on ? "" : "5 8", on ? 1 : .5);
    function node(x,y,title,active,ref) {
      return rect(x-59,y-36,118,72,panel,12,active?tone:line) +
        label(x,y-7,ref,active?"number bright":"number") + label(x,y+18,title,active?"":"muted");
    }
    const route = arrow("M144 141H190",true) +
      arrow("M229 102V68Q229 52 245 52H319",finance) +
      arrow("M437 52H470Q488 52 488 70V131",finance) +
      arrow("M229 180V217Q229 235 247 235H466Q488 235 488 212V155", !finance);
    const decision = path("M229 101L269 141 229 181 189 141Z",tone,2,panel) +
      label(229,147,"≥500","bright") + dot(488,143,16,tone) + path("M481 143l5 5 9-11",bg,3);
    return [route + decision + node(85,141,t("Manager","المدير"),true,"01") +
      node(378,52,t("Finance","المالية"),finance,"02") +
      label(369,213,t("Skip finance","تخطّي المالية"),finance?"muted":"bright") +
      label(85,208,scenarios[i],"number bright"),
      finance ? t("Finance included.","يشمل المسار المالية.") : t("Finance skipped.","يتخطّى المسار المالية."),
      t("This example adds a second reviewer for purchases of 500 OMR or more.",
        "في هذا المثال يُضاف مراجع ثانٍ إذا بلغت قيمة الطلب ٥٠٠ ريال عُماني أو أكثر.")];
  }
  const choices = lab.querySelector(".switch");
  const view = lab.querySelector(".lab-view");
  const result = lab.querySelector(".readout");
  const buttons = scenarios.map((name, index) => {
    const b = document.createElement("button");
    b.type = "button";
    b.textContent = name;
    b.addEventListener("click", () => select(index));
    choices.append(b);
    return b;
  });
  function select(index) {
    const [drawing, title, detail] = illustrate(index);
    view.innerHTML = `<svg class="play" aria-hidden="true" viewBox="0 0 540 286">${drawing}</svg>`;
    const lead = document.createElement("strong");
    lead.textContent = scenarios[index] + " · " + title + " ";
    result.replaceChildren(lead, detail);
    buttons.forEach((button, i) => button.setAttribute("aria-pressed", String(index === i)));
  }
  select(1);
  lab.hidden = false;
})();
