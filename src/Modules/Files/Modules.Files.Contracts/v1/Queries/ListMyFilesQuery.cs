using System.Collections.ObjectModel;
using GhaylFlow.Modules.Files.Contracts.v1.DTOs;
using Mediator;

namespace GhaylFlow.Modules.Files.Contracts.v1.Queries;

public sealed record ListMyFilesQuery(int Page = 1, int PageSize = 20) : IQuery<ReadOnlyCollection<FileAssetDto>>;
