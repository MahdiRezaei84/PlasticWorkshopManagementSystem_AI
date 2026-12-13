namespace _0_Framework.Domain
{
    public interface ISoftDeletable
    {
        bool IsDeleted { get; }
        DateTime? DeletedAt { get; }
        string DeletedBy { get; }

        void SetDeleted(string userName);
    }
}
