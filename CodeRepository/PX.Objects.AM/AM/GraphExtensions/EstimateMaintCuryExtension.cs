using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Objects.CS;

namespace PX.Objects.AM.GraphExtensions
{
	public class EstimateMaintCuryExtension : PXGraphExtension<EstimateMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();
		}


		#region SiteID
		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[AMSite(PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(Visible = false)]
		protected virtual void _(Events.CacheAttached<CreateBOMFilter.siteID> e) { }
		#endregion
	}
}
