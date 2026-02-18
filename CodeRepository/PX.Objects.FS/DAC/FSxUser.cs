using PX.Data;
using PX.SM;

namespace PX.Objects.FS
{
    public class FSxUser : PXCacheExtension<Users>
    {
		#region ChkServiceManagement
		public abstract class ChkServiceManagement : PX.Data.IBqlField { }
        [PXBool]
        [PXUIField(Visible = false)]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual bool? chkServiceManagement
        {
            get
            {
                return true;
            }
        }
        #endregion
    }
}
