using ASMP.Application.Abstractions.Cqrs;
using ASMP.Application.Common.Behaviors;
using Microsoft.Extensions.DependencyInjection;

namespace ASMP.Infrastructure.Cqrs;

internal sealed class Dispatcher(IServiceProvider sp) : IDispatcher
{
    public async Task SendAsync(ICommand command, CancellationToken ct = default)
    {
        var handlerType = typeof(ICommandHandler<>).MakeGenericType(command.GetType());
        var handler = sp.GetRequiredService(handlerType);
        var method = handlerType.GetMethod(nameof(ICommandHandler<ICommand>.HandleAsync))!;
        await (Task)method.Invoke(handler, [command, ct])!;
    }

    public async Task<TResponse> SendAsync<TResponse>(ICommand<TResponse> command, CancellationToken ct = default)
    {
        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(command.GetType(), typeof(TResponse));
        var handler = sp.GetRequiredService(handlerType);
        var method = handlerType.GetMethod(nameof(ICommandHandler<ICommand<TResponse>, TResponse>.HandleAsync))!;

        Func<CancellationToken, Task<TResponse>> handlerFunc = async token =>
            await (Task<TResponse>)method.Invoke(handler, [command, token])!;

        var behaviors = sp.GetServices<IPipelineBehavior<ICommand<TResponse>, TResponse>>().Reverse();
        var pipeline = behaviors.Aggregate(handlerFunc,
            (next, behavior) => token => behavior.HandleAsync(command, next, token));

        return await pipeline(ct);
    }

    public async Task<TResponse> QueryAsync<TResponse>(IQuery<TResponse> query, CancellationToken ct = default)
    {
        var handlerType = typeof(IQueryHandler<,>).MakeGenericType(query.GetType(), typeof(TResponse));
        var handler = sp.GetRequiredService(handlerType);
        var method = handlerType.GetMethod(nameof(IQueryHandler<IQuery<TResponse>, TResponse>.HandleAsync))!;

        Func<CancellationToken, Task<TResponse>> handlerFunc = async token =>
            await (Task<TResponse>)method.Invoke(handler, [query, token])!;

        var behaviors = sp.GetServices<IPipelineBehavior<IQuery<TResponse>, TResponse>>().Reverse();
        var pipeline = behaviors.Aggregate(handlerFunc,
            (next, behavior) => token => behavior.HandleAsync(query, next, token));

        return await pipeline(ct);
    }
}
