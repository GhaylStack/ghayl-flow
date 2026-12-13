'''Apply the GhaylFlow feature to a detached 1.1.0 dashboard and Workflows module.'''
from pathlib import Path
import json

module = Path("src/Modules/Workflows/Modules.Workflows")
dashboard = Path("clients/dashboard/src")
staged = {}


def replace(file, anchor, replacement):
    path = dashboard / file[1:] if file.startswith("@") else module / file
    source = staged.get(path, path.read_text(encoding="utf-8"))
    if source.count(replacement) == 1:
        return
    if source.count(anchor) != 1:
        raise RuntimeError(f"Unexpected upstream contents in {path}, wanted one {anchor!r}")
    staged[path] = source.replace(anchor, replacement)


replace("WorkflowsModule.cs", "using GhaylFlow.Modules.Workflows.Features;", '''using GhaylFlow.Modules.Workflows.Features;
using GhaylFlow.Modules.Workflows.Features.v1.CreatePurchase;''')

replace("WorkflowsModule.cs", "        group.MapListWorkflowDelegationsEndpoint();", '''        group.MapListWorkflowDelegationsEndpoint();
        group.MapCreatePurchaseEndpoint();
        group.MapListPurchasesEndpoint();''')

replace("Data/WorkflowsDbContext.cs", "    protected override void OnModelCreating", '''    public DbSet<Purchase> Purchases => Set<Purchase>();

    protected override void OnModelCreating''')

replace("Data/WorkflowsDbContext.cs", "        base.OnModelCreating(modelBuilder);", '''        PurchaseConfiguration.Configure(modelBuilder);
        base.OnModelCreating(modelBuilder);''')

replace("Features/v1/CreateWorkflowRequest/CreateWorkflowRequestCommandHandler.cs", "            var db = writer.Db;", '''            if (string.Equals(command.SourceType?.Trim(), "GhaylFlow", StringComparison.OrdinalIgnoreCase))
                throw WorkflowWriter.Conflict();
            var db = writer.Db;''')

replace("@routes.tsx", "const WorkflowsPage = lazyNamed", '''const FlowPage = lazyNamed(() => import("@/pages/flow/page"), "FlowPage", ["workflows"]);
const WorkflowsPage = lazyNamed''')

replace("@routes.tsx", "          { path: \"workflows/:section/:id?\"", '''          { path: "flow", element: withSuspense(<FlowPage />) },
          { path: "workflows/:section/:id?"''')

replace("@components/layout/nav-data.ts", "      { to: \"/workflows/definitions\"", '''      { to: "/flow", labelKey: "nav.productFlow", icon: workflowIcons.requests, perm: "Permissions.Workflows.Request" },
      { to: "/workflows/definitions"''')

replace("@pages/workflows/page.tsx", "import { useWorkflow, useWorkflowWrite }", '''import { FlowDetails } from "@/pages/flow/details";
import { useWorkflow, useWorkflowWrite }''')

replace("@pages/workflows/page.tsx", "    {r.sourceType && <p>", "    {r.sourceType === \"GhaylFlow\" ? <FlowDetails id={id} /> : r.sourceType && <p>")

replace("Features/v1/ActOnWorkflow/ActOnWorkflowCommandHandler.cs", "                string status = command.Action switch", '''                if (request.SourceType == "GhaylFlow" && command.Action == "Reject" && string.IsNullOrWhiteSpace(command.Comment))
                    throw WorkflowWriter.Conflict();
                string status = command.Action switch''')

replace("@pages/workflows/page.tsx", "        key={action} disabled={write.isPending}", "        key={action} disabled={write.isPending || (action === \"Reject\" && r.sourceType === \"GhaylFlow\" && !comment.trim())}")

labels = {
  "productName": [
    "Purchase approvals",
    "موافقات الشراء"
  ],
  "productHelp": [
    "Select an active path that blocks self-approval. Save the draft, then submit it for review.",
    "اختر مسارًا نشطًا يمنع الموافقة الذاتية. احفظ المسودة ثم أرسلها للمراجعة."
  ],
  "productRetry": [
    "Retry",
    "إعادة المحاولة"
  ],
  "productSave": [
    "Save draft",
    "حفظ المسودة"
  ],
  "productFilter": [
    "Filter recent records",
    "تصفية السجلات الأخيرة"
  ],
  "productScope": [
    "My latest 100 records",
    "آخر ١٠٠ سجل لي"
  ],
  "productPick": [
    "Select an option",
    "اختر أحد الخيارات"
  ],
  "productNoPath": [
    "No eligible approval path is active. Contact your unit administrator.",
    "لا يوجد مسار موافقة نشط ومناسب. تواصل مع مسؤول الوحدة."
  ],
  "productAmount": [
    "Amount",
    "المبلغ"
  ],
  "productCurrency": [
    "Currency code",
    "رمز العملة"
  ],
  "productReason": [
    "Give a reason to reject a purchase.",
    "اذكر سبب رفض الشراء."
  ],
  "productDue": [
    "Due date",
    "تاريخ الاستحقاق"
  ],
  "productOverdue": [
    "Overdue",
    "متأخر"
  ]
}
for index, language in enumerate(["en-US", "ar-OM"]):
    for catalog in ["common", "workflows"]:
        path = dashboard / "locales" / language / f"{catalog}.json"
        original = path.read_text(encoding="utf-8")
        strings = json.loads(original)
        additions = ({"nav.productFlow": labels["productName"][index]} if catalog == "common"
                     else {key: values[index] for key, values in labels.items()})
        for key, value in additions.items():
            if key in strings and strings[key] != value:
                raise RuntimeError(f"Translation collision {path}: {key}")
        if not additions.keys() <= strings.keys():
            strings.update(additions)
            staged[path] = json.dumps(strings, ensure_ascii=False, indent=2) + "\n"

for path, contents in staged.items():
    path.write_text(contents, encoding="utf-8")
