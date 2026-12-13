using GhaylFlow.Modules.Auditing.Contracts.Dtos;
using Mediator;

namespace GhaylFlow.Modules.Auditing.Contracts.v1.GetAuditById;

public sealed record GetAuditByIdQuery(Guid Id) : IQuery<AuditDetailDto>;