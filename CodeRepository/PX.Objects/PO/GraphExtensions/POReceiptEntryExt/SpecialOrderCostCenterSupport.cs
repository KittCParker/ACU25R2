using System;
using System.Collections.Generic;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.SO;

namespace PX.Objects.PO.GraphExtensions.POReceiptEntryExt
{
	public class SpecialOrderCostCenterSupport : SO.SpecialOrderCostCenterSupport<POReceiptEntry, POReceiptLine>
	{
		public static bool IsActive()
			=> PXAccess.FeatureInstalled<CS.FeaturesSet.specialOrders>();

		public override IEnumerable<Type> GetFieldsDependOn()
		{
			yield return typeof(POReceiptLine.isSpecialOrder);
			yield return typeof(POReceiptLine.siteID);
		}

		public override bool IsSpecificCostCenter(POReceiptLine line)
			=> line.IsSpecialOrder == true
			&& line.SiteID != null;

		protected override CostCenterKeys GetCostCenterKeys(POReceiptLine line)
		{
			if (line.ReceiptType != POReceiptType.TransferReceipt)
			{
				SOLineSplit solineSplit = SelectFrom<SOLineSplit>
					.Where<SOLineSplit.pOType.IsEqual<POReceiptLine.pOType.FromCurrent.NoDefault>
						.And<SOLineSplit.pONbr.IsEqual<POReceiptLine.pONbr.FromCurrent.NoDefault>>
						.And<SOLineSplit.pOLineNbr.IsEqual<POReceiptLine.pOLineNbr.FromCurrent.NoDefault>>>
					.View.ReadOnly.SelectSingleBound(Base, new object[] { line });

				if (solineSplit == null)
					throw new Common.Exceptions.RowNotFoundException(Base.Caches[typeof(SOLineSplit)], line.POType, line.PONbr, line.POLineNbr);

				return new CostCenterKeys()
				{
					SiteID = line.SiteID,
					OrderType = solineSplit.OrderType,
					OrderNbr = solineSplit.OrderNbr,
					LineNbr = solineSplit.LineNbr,
				};
			}
			else return GetTransferCostCenterKeys(line);
		}

		protected virtual CostCenterKeys GetTransferCostCenterKeys(POReceiptLine line)
		{
			var soTransferLine = SOLine.PK.Find(Base, line.SOOrderType, line.SOOrderNbr, line.SOOrderLineNbr);
			if (string.IsNullOrEmpty(soTransferLine?.OrigOrderType)
				|| string.IsNullOrEmpty(soTransferLine.OrigOrderNbr)
				|| soTransferLine.OrigLineNbr == null)
			{
				throw new PXInvalidOperationException();
			}
			return new CostCenterKeys
			{
				SiteID = line.SiteID,
				OrderType = soTransferLine.OrigOrderType,
				OrderNbr = soTransferLine.OrigOrderNbr,
				LineNbr = soTransferLine.OrigLineNbr,
			};
		}

		public class AlterAddTransferDialog : PXGraphExtension<AddTransferDialog, POReceiptEntry>
		{
			public static bool IsActive() => SpecialOrderCostCenterSupport.IsActive();

			/// Overrides <seealso cref="AddTransferDialog.GetCostStatusCommandCostSiteID(POReceiptLine)"/>
			[PXOverride]
			public int? GetCostStatusCommandCostSiteID(POReceiptLine line,
				Func<POReceiptLine, int?> base_GetCostStatusCommandCostSiteID)
			{
				if (line?.IsSpecialOrder == true)
				{
					var it = Base.GetExtension<SpecialOrderCostCenterSupport>();
					var keys = it.GetTransferCostCenterKeys(line);
					return it.FindOrCreateCostCenter(keys).CostCenterID;
				}

				return base_GetCostStatusCommandCostSiteID(line);
			}
		}
	}
}
