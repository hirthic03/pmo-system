using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authorization;

namespace PMO.API.Hubs;

[Authorize]
public class ProjectHub : Hub
{
    private readonly ILogger<ProjectHub> _logger;

    public ProjectHub(ILogger<ProjectHub> logger)
    {
        _logger = logger;
    }

    public async Task SubscribeToProject(Guid projectId)
    {
        var groupName = $"project-{projectId}";
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
        _logger.LogInformation("Client {ConnectionId} subscribed to project {ProjectId}", 
            Context.ConnectionId, projectId);
    }

    public async Task UnsubscribeFromProject(Guid projectId)
    {
        var groupName = $"project-{projectId}";
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
        _logger.LogInformation("Client {ConnectionId} unsubscribed from project {ProjectId}", 
            Context.ConnectionId, projectId);
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Client {ConnectionId} connected", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("Client {ConnectionId} disconnected", Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}