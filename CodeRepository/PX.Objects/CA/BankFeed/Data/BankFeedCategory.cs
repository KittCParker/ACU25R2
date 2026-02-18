using PX.Data;

namespace PX.Objects.CA.BankFeed
{
    [PXCacheName("BankFeedCategory")]
    public class BankFeedCategory : PXBqlTable, IBqlTable
    {
        #region Category
        [PXString(100, IsUnicode = true, IsKey = true)]
        [PXUIField(DisplayName = "Category", Enabled = false)]
        public virtual string Category { get; set; }
        public abstract class category : PX.Data.BQL.BqlString.Field<category> { }
        #endregion
    }
}
