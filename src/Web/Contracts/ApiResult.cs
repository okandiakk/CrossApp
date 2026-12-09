namespace Web.Contracts;
public sealed record ApiResult(bool Ok, string? Message = null, Dictionary<string, string[]>? Errors = null);
public sealed record ValidationProblemResponse(string? Title, Dictionary<string, string[]>? Errors);
public sealed record ProblemResponse(string? Title, string? Detail);
public sealed record PagedResponse<T>(List<T> Items, int Total, int Page, int PageSize);