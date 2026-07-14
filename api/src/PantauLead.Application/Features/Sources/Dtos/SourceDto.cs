namespace PantauLead.Application.Features.Sources.Dtos;

public class SourceDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class CreateSourceDto
{
    public string Name { get; set; } = string.Empty;
}