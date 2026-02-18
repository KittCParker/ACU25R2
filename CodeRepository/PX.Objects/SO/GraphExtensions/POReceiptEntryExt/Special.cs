using System;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PO;
using PX.Objects.PO.GraphExtensions.POReceiptEntryExt;

namespace PX.Objects.SO.GraphExtensions.POReceiptEntryExt
{
	public class Special : PXGraphExtension<SO2POSync, POReceiptEntry>
	{
		public static bool IsActive()
			=> PXAccess.FeatureInstalled<FeaturesSet.specialOrders>();

		/// Overrides <seealso cref="SO2POSync.UpdateSOOrderLink(INTran, POLine, POReceiptLine)"/>
		[PXOverride]
		public void UpdateSOOrderLink(INTran newtran, POLine poLine, POReceiptLine line,
			Action<INTran, POLine, POReceiptLine> base_UpdateSOOrderLink)
		{
			base_UpdateSOOrderLink(newtran, poLine, line);

			if (poLine?.IsSpecialOrder == true)
			{
				newtran.IsSpecialOrder = true;

				// TODO: Special: Refactor, join the table in the main select, see POReceiptEntry.GetLinesToReleaseQuery method.
				SOLineSplit split =
					SelectFrom<SOLineSplit>.
					Where<
						SOLineSplit.pOType.IsEqual<POLine.orderType.FromCurrent>.
						And<SOLineSplit.pONbr.IsEqual<POLine.orderNbr.FromCurrent>>.
						And<SOLineSplit.pOLineNbr.IsEqual<POLine.lineNbr.FromCurrent>>>.
					View.ReadOnly.SelectSingleBound(Base, new object[] { poLine });

				if (split == null)
				{
					throw new Common.Exceptions.RowNotFoundException(
						Base1.SOSplitCache, poLine.OrderType, poLine.OrderNbr, poLine.LineNbr);
				}

				newtran.SOOrderType = split.OrderType;
				newtran.SOOrderNbr = split.OrderNbr;
				newtran.SOOrderLineNbr = split.LineNbr;
			}
			else if (line.IsSpecialOrder == true && line.ReceiptType == POReceiptType.TransferReceipt)
			{
				var costCenter = INCostCenter.PK.Find(Base, line.CostCenterID);
				if (costCenter == null)
					throw new Common.Exceptions.RowNotFoundException(Base.Caches<INCostCenter>(), line.CostCenterID);

				newtran.IsSpecialOrder = true;
				newtran.SOOrderType = costCenter.SOOrderType;
				newtran.SOOrderNbr = costCenter.SOOrderNbr;
				newtran.SOOrderLineNbr = costCenter.SOOrderLineNbr;
			}
		}
	}
}
