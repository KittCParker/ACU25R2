using PX.Data;
using PX.Objects.CS;
using PX.Objects.SO;

namespace PX.Objects.FS
{
    public sealed class FSxSOOrderType : PXCacheExtension<SOOrderType>
    {
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<FeaturesSet.serviceManagementModule>();
        }

        #region EnableFSIntegration
        public abstract class enableFSIntegration : PX.Data.BQL.BqlBool.Field<enableFSIntegration> { }
        [PXDBBool]
        [PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
        [PXUIField(DisplayName = "Enable Field Services Integration")]
		[PXFormula(typeof(Switch<Case<Where<SOOrderType.behavior, Equal<SOBehavior.bL>>, False>, IsNull<Current2<enableFSIntegration>, False>>))]
		public bool? EnableFSIntegration { get; set; }
        #endregion
    }
}
