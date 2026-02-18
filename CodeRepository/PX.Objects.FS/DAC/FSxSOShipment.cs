using PX.Data;
using PX.Objects.CS;
using PX.Objects.SO;
using System;

namespace PX.Objects.FS
{
	[Obsolete(Common.Messages.ItemIsObsoleteAndWillBeRemoved2025R2)]
	public class FSxSOShipment : PXCacheExtension<SOShipment>
    {
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<FeaturesSet.serviceManagementModule>();
        }

		#region IsFSRelated
		[Obsolete(Common.Messages.ItemIsObsoleteAndWillBeRemoved2025R2)]
		public abstract class isFSRelated : PX.Data.BQL.BqlBool.Field<isFSRelated> { }
		[PXBool]
		[PXUnboundDefault(true, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual bool? IsFSRelated { get; set; }
		#endregion

		#region Installed
		[Obsolete(Common.Messages.ItemIsObsoleteAndWillBeRemoved2025R2)]
		public abstract class installed : PX.Data.BQL.BqlBool.Field<installed> { }
        [PXDBBool]
        [PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
        [PXUIField(DisplayName = "Installed", Enabled = false)]
		[PXUIVisible(typeof(Where<isFSRelated, Equal<True>>))]
		public virtual bool? Installed { get; set; }
		#endregion
	}
}
