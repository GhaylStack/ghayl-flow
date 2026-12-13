using GhaylFlow.Modules.Billing.Contracts.Dtos;
using Mediator;

namespace GhaylFlow.Modules.Billing.Contracts.v1.Invoices;

public sealed record GetInvoiceByIdQuery(Guid InvoiceId) : IQuery<InvoiceDto>;
