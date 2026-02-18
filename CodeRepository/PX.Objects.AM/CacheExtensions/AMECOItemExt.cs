using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Objects.CS;
using System;

namespace PX.Objects.AM.CacheExtensions
{
	[Serializable]
	public sealed class AMECOItemExt : PXCacheExtension<AMECOItem>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();
		}

		#region SiteID
		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[AMSite(PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(Visible = false)]
		public Int32? SiteID { get; set; }
		#endregion
	}
}
