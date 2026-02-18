using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.IN;

namespace PX.Objects.AM.GraphExtensions
{
	// WORK AROUND FOR AC-244146 / AC-243737. Once resolved this extension will be removed.
	public class INSiteMaintNoMFGExt : PXGraphExtension<INSiteMaint>
	{
		public static bool IsActive()
		{
			return !Features.ManufacturingOrDRPOrReplenishmentEnabled();
		}

		public override void Initialize()
		{
			base.Initialize();
			AMLeadTimes.AllowSelect = false;
		}

		[PXCopyPasteHiddenView]
		[PXHidden]
		[PXImport(typeof(INSite))]
		public SelectFrom<AMSiteTransfer>.View AMLeadTimes;
	}
}
