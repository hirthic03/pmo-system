using FluentValidation;
using PMO.Application.Commands.Documents;

namespace PMO.Application.Validators;

public class UploadDocumentCommandValidator : AbstractValidator<UploadDocumentCommand>
{
    private readonly string[] _allowedExtensions = { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt", ".csv" };
    private readonly long _maxFileSize = 50 * 1024 * 1024; // 50 MB

    public UploadDocumentCommandValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty()
            .WithMessage("Project ID is required");

        RuleFor(x => x.File)
            .NotNull()
            .WithMessage("File is required")
            .Must(file => file?.Length > 0)
            .WithMessage("File cannot be empty")
            .Must(file => file?.Length <= _maxFileSize)
            .WithMessage($"File size cannot exceed {_maxFileSize / 1024 / 1024} MB")
            .Must(file => IsValidFileExtension(file?.FileName))
            .WithMessage($"Invalid file type. Allowed types: {string.Join(", ", _allowedExtensions)}");

        RuleFor(x => x.Description)
            .MaximumLength(500)
            .WithMessage("Description cannot exceed 500 characters");
    }

    private bool IsValidFileExtension(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return false;

        var extension = Path.GetExtension(fileName)?.ToLowerInvariant();
        return _allowedExtensions.Contains(extension);
    }
}