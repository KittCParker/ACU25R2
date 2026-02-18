using PX.Data;
using PX.Objects.CS;
using PX.Objects.SO;

namespace PX.Objects.FS.CustomBLC
{
	public class SM_SOOrderTypeMaint : PXGraphExtension<SOOrderTypeMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.serviceManagementModule>();
		}

		protected virtual void SOOrderType_RowSelected(PXCache sender, PXRowSelectedEventArgs e)
		{
			if (e.Row == null)
			{
				return;
			}

			SOOrderType ordertype = (SOOrderType)e.Row;
			bool isBlanket = ordertype.Behavior == SOBehavior.BL;

			PXUIFieldAttribute.SetVisible<FSxSOOrderType.enableFSIntegration>(sender, e.Row, !isBlanket);
		}
	}
}
