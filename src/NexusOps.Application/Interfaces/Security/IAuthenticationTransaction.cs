namespace NexusOps.Application.Interfaces.Security;

public interface IAuthenticationTransaction
{
    Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken = default);
}
