using _0_Framework.Domain;

namespace Workshop.Domain.ProductTypeAgg
{
    // A kind of plastic product (crystal, ampak, polycarbonate, ...) chosen on sales and manual grinding.
    // Types are never deleted; they are deactivated, so old records keep their type.
    public class ProductType : EntityBase
    {
        public const int NameMaxLength = 100;

        #region properties
        public string Name { get; private set; }
        public bool IsActive { get; private set; }
        #endregion

        #region constructor
        public ProductType(string name)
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
