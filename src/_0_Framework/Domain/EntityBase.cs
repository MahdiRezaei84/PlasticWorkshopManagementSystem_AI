namespace _0_Framework.Domain
{
    public class EntityBase
    {
        public long Id { get; private set; }
        public DateTime CreatedAt { get; private set; }
        public string CreatedBy { get; private set; }
        public DateTime? UpdatedAt { get; private set; }
        public string UpdatedBy { get; private set; }

        public void SetCreated(string userName)
        {
            CreatedAt = DateTime.Now;
            CreatedBy = userName;
        }

        public void SetUpdated(string userName)
        {
            UpdatedAt = DateTime.Now;
            UpdatedBy = userName;
        }
    }
}
