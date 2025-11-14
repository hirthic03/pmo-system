using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authorization;

namespace PMO.API.Hubs;

[Authorize]
public class DocumentHub : Hub
{
    private readonly ILogger<DocumentHub> _logger;

    public DocumentHub(ILogger<DocumentHub> logger)
    {
        _logger = logger;
    }

    public async Task SubscribeToDocument(Guid documentId)
    {
        var groupName = $"document-{documentId}";
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
        _logger.LogInformation("Client {ConnectionId} subscribed to document {DocumentId}", 
            Context.ConnectionId, documentId);
    }

    public async Task UnsubscribeFromDocument(Guid documentId)
    {
        var groupName = $"document-{documentId}";
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
        _logger.LogInformation("Client {ConnectionId} unsubscribed from document {DocumentId}", 
            Context.ConnectionId, documentId);
    }

    public async Task SubscribeToProjectDocuments(Guid projectId)
    {
        var groupName = $"project-documents-{projectId}";
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
        _logger.LogInformation("Client {ConnectionId} subscribed to project documents {ProjectId}", 
            Context.ConnectionId, projectId);
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Client {ConnectionId} connected to DocumentHub", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("Client {ConnectionId} disconnected from DocumentHub", Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}