using RealtimeOps.Domain.Common;

namespace RealtimeOps.Domain.Entities;

public class RunbookStep : Entity
{
    public Guid RunbookId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Instructions { get; private set; } = string.Empty;
    public bool IsRequired { get; private set; }
    public string? DefaultOwnerRole { get; private set; }
    public int SortOrder { get; private set; }

    private RunbookStep() { }

    public RunbookStep(Guid runbookId, string title, string instructions, bool isRequired, string? defaultOwnerRole, int sortOrder)
    {
        RunbookId = runbookId;
        Title = title;
        Instructions = instructions;
        IsRequired = isRequired;
        DefaultOwnerRole = defaultOwnerRole;
        SortOrder = sortOrder;
    }

    public void Update(string title, string instructions, bool isRequired, string? defaultOwnerRole, int sortOrder)
    {
        Title = title;
        Instructions = instructions;
        IsRequired = isRequired;
        DefaultOwnerRole = defaultOwnerRole;
        SortOrder = sortOrder;
    }
}
