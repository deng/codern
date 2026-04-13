namespace CoderN;

internal interface IApprovalHandler
{
    Task<bool> RequestApprovalAsync(string toolName, IReadOnlyDictionary<string, object?> args, CancellationToken cancellationToken = default);
}
