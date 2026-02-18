using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Objects.CS;
using System;

namespace PX.Objects.AM.CacheExtensions
{
	/// <summary>
	/// A DAC extension that is used to specify warehouse properties when multiple base currencies are activated.
	/// </summary>
	[Serializable]
	public sealed class AMBomItemExt : PXCacheExtension<AMBomItem>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();
		}

		#region SiteID
		/// <summary>
		/// The warehouse ID.
		/// </summary>
		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[AMSite(PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(Visible = false)]
		public Int32? SiteID { get; set; }
		#endregion
	}
}
