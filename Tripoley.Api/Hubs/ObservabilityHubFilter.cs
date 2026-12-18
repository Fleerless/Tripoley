namespace Tripoley.Api.Hubs;

using System.Diagnostics;
using Microsoft.AspNetCore.SignalR;
using Tripoley.Api.Observability;
using Tripoley.Api.Rooms;

public sealed class ObservabilityHubFilter(IRoomRegistry roomRegistry) : IHubFilter
{
    private static readonly ActivitySource Source = new(TripoleyTelemetry.HubActivitySourceName);

    public async ValueTask<object?> InvokeMethodAsync(
        HubInvocationContext invocationContext,
        Func<HubInvocationContext, ValueTask<object?>> next)
    {
        using var activity = Source.StartActivity(invocationContext.HubMethodName);
        if (activity is not null)
        {
            activity.SetTag("hub.method", invocationContext.HubMethodName);
            if (invocationContext.Context.UserIdentifier is { Length: > 0 } userId)
            {
                activity.SetTag("user.id", userId);
                if (roomRegistry.FindByUserId(userId) is { } room)
                    activity.SetTag("room.code", room.Code);
            }
        }

        try
        {
            return await next(invocationContext);
        }
        catch (Exception exception)
        {
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            throw;
        }
    }

    public Task OnConnectedAsync(HubLifetimeContext context, Func<HubLifetimeContext, Task> next) =>
        next(context);

    public Task OnDisconnectedAsync(
        HubLifetimeContext context, Exception? exception, Func<HubLifetimeContext, Exception?, Task> next) =>
        next(context, exception);
}
