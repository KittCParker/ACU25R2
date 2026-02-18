using PX.Data;
using PX.Objects.AR;
using PX.Objects.CS;
using System.Linq;
using PX.Common;

namespace PX.Objects.SO
{
	public class SOOrderPriceCalculationScope : Common.PriceCalculationScope<ARSalesPrice, ARSalesPrice.recordID>
	{
		public override bool IsPriceListExist()
		{
			if (IsUpdatedOnly<SOLine.orderQty>())
				return PXAccess.FeatureInstalled<FeaturesSet.supportBreakQty>();

			return base.IsPriceListExist();
		}

		public virtual bool Any()
		{
			var data = PXContext.GetSlot<Changes>();
			return data?.SourceOfChange != null && data.SourceOfChange.Any();
		}

	}
}
