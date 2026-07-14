using PantauLead.Domain.Common;

namespace PantauLead.Domain.Entities;

public class Source : BaseEntity
{
    public string Name { get; set; } = string.Empty;
}