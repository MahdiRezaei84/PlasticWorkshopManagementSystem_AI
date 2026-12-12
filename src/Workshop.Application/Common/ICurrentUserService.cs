namespace Workshop.Application.Common;

/// <summary>
/// The logged-in user, used to fill the audit fields (CreatedBy, UpdatedBy, DeletedBy).
/// </summary>
public interface ICurrentUserService
{
    string UserName { get; }
}
