using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.PM
{
	public class ChangeOrderEntryDatasourceExt : ProjectAPHistoryBase<ChangeOrderEntry>
	{

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.projectDataCollection>();
		}

		[PXOverride]
		public virtual void OnChangeOrderLineReleased(PMChangeOrder doc, PMChangeOrderLine line)
		{
			ProcessChangeOrderLine(doc, line);
		}

	}
}
