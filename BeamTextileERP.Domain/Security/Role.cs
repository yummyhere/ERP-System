using BeamTextileERP.Domain.Common;

namespace BeamTextileERP.Domain.Security;

public sealed class Role : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ICollection<User> Users { get; set; } = new List<User>();
}
