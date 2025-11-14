using MediatR;
using Microsoft.AspNetCore.Http;

namespace PMO.Application.Commands.Documents;

public class UploadDocumentCommand : IRequest<UploadDocumentResponse>
{
    public Guid ProjectId { get; set; }
    public IFormFile File { get; set; } = null!;
    public string? Description { get; set; }
    public string UploadedBy { get; set; } = "System";
}

public class UploadDocumentResponse
{
    public Guid DocumentId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string BlobUri { get; set; } = string.Empty;
}