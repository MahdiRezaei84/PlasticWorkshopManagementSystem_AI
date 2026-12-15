namespace _0_Framework.Domain
{
    public interface ISoftDeletable
    {
        bool IsDeleted { get; }
        DateTime? DeletedAt { get; }
        string DeletedBy { get; }

        // deletedAt is the same for every row deleted in one SaveChanges, so rows deleted together can be found again.
        void SetDeleted(string userName, DateTime deletedAt);
    }
}
