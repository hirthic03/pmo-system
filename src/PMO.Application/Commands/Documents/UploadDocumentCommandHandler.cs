using MediatR;
using Microsoft.Extensions.Logging;
using PMO.Application.Interfaces;
using PMO.Domain.Entities;
using PMO.Domain.Enums;
using PMO.Domain.Events;
using PMO.Domain.ValueObjects;
using System.Security.Cryptography;

namespace PMO.Application.Commands.Documents;

public class UploadDocumentCommandHandler : IRequestHandler<UploadDocumentCommand, UploadDocumentResponse>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IDocumentRepository _documentRepository;
    private readonly IStorageService _storageService;
    private readonly IAntivirusService _antivirusService;
    private readonly IHashService _hashService;
    private readonly IMessageBus _messageBus;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<UploadDocumentCommandHandler> _logger;

    public UploadDocumentCommandHandler(
        IProjectRepository projectRepository,
        IDocumentRepository documentRepository,
        IStorageService storageService,
        IAntivirusService antivirusService,
        IHashService hashService,
        IMessageBus messageBus,
        IUnitOfWork unitOfWork,
        ILogger<UploadDocumentCommandHandler> logger)
    {
        _projectRepository = projectRepository;
        _documentRepository = documentRepository;
        _storageService = storageService;
        _antivirusService = antivirusService;
        _hashService = hashService;
        _messageBus = messageBus;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<UploadDocumentResponse> Handle(UploadDocumentCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Processing document upload for project {ProjectId}", request.ProjectId);

        // Validate project exists
        var project = await _projectRepository.GetByIdAsync(request.ProjectId, cancellationToken);
        if (project == null)
            throw new NotFoundException($"Project {request.ProjectId} not found");

        // Calculate file hash
        using var stream = request.File.OpenReadStream();
        var hashValue = await _hashService.ComputeHashAsync(stream, cancellationToken);
        var documentHash = new DocumentHash(hashValue);
        
        // Check for duplicate
        stream.Position = 0;
        var existingDocument = await _documentRepository.GetByHashAsync(documentHash, cancellationToken);
        if (existingDocument != null)
        {
            _logger.LogWarning("Document with hash {Hash} already exists", hashValue);
            throw new ConflictException($"Document already exists with ID {existingDocument.Id}");
        }

        // Virus scan
        stream.Position = 0;
        var scanResult = await _antivirusService.ScanAsync(stream, cancellationToken);
        if (!scanResult.IsClean)
        {
            _logger.LogWarning("Virus detected in uploaded file: {ThreatName}", scanResult.ThreatName);
            throw new ValidationException(new Dictionary<string, string[]>
            {
                { "File", new[] { $"Virus detected: {scanResult.ThreatName}" } }
            });
        }

        // Determine document type
        var documentType = GetDocumentType(request.File.FileName, request.File.ContentType);
        
        // Generate unique file name
        var fileName = $"{Guid.NewGuid()}_{Path.GetFileName(request.File.FileName)}";
        
        // Upload to storage
        stream.Position = 0;
        var blobUri = await _storageService.UploadAsync(
            containerName: "documents",
            fileName: fileName,
            stream: stream,
            contentType: request.File.ContentType,
            cancellationToken: cancellationToken);

        // Create document entity
        var document = new Document(
            projectId: request.ProjectId,
            fileName: fileName,
            originalName: request.File.FileName,
            type: documentType,
            sizeInBytes: request.File.Length,
            contentType: request.File.ContentType,
            hash: documentHash,
            blobUri: blobUri);

        // Save to database
        await _documentRepository.AddAsync(document, cancellationToken);
        project.AddDocument(document);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Publish event for processing
        await _messageBus.PublishAsync(new DocumentUploadedEvent(
            documentId: document.Id,
            projectId: request.ProjectId,
            fileName: document.FileName,
            documentType: documentType), 
            cancellationToken);

        _logger.LogInformation("Document {DocumentId} uploaded successfully", document.Id);

        return new UploadDocumentResponse
        {
            DocumentId = document.Id,
            FileName = document.FileName,
            Status = document.Status.ToString(),
            BlobUri = blobUri
        };
    }

    private DocumentType GetDocumentType(string fileName, string contentType)
    {
        var extension = Path.GetExtension(fileName)?.ToLowerInvariant();
        
        return extension switch
        {
            ".pdf" => DocumentType.PDF,
            ".doc" or ".docx" => DocumentType.Word,
            ".xls" or ".xlsx" => DocumentType.Excel,
            ".ppt" or ".pptx" => DocumentType.PowerPoint,
            ".jpg" or ".jpeg" or ".png" or ".gif" or ".bmp" => DocumentType.Image,
            ".txt" or ".csv" => DocumentType.Text,
            _ => DocumentType.Unknown
        };
    }
}