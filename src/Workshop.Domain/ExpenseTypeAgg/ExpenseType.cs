using _0_Framework.Domain;

namespace Workshop.Domain.ExpenseTypeAgg
{
    // What a workshop expense was for (workshop rent, electricity bill, water bill, repairs, ...), chosen on expenses.
    // Types are never deleted; they are deactivated, so old records keep their type.
    public class ExpenseType : EntityBase
    {
        public const int NameMaxLength = 100;

        #region properties
        public string Name { get; private set; }
        public bool IsActive { get; private set; }
        #endregion

        #region constructor
        public ExpenseType(string name)
        {
            Name = name;
            IsActive = true;
        }
        #endregion

        #region edit
        public void Edit(string name)
        {
            Name = name;
        }
        #endregion

        #region deactivate
        public void Deactivate()
        {
            IsActive = false;
        }
        #endregion

        #region activate
        public void Activate()
        {
            IsActive = true;
        }
        #endregion
    }
}
