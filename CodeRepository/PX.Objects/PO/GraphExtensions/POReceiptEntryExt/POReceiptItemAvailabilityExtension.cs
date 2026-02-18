using System;
using System.Collections.Generic;
using System.Linq;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.Common.Exceptions;
using PX.Objects.IN;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.PO.GraphExtensions.POReceiptEntryExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class POReceiptItemAvailabilityExtension : ItemAvailabilityExtension<POReceiptEntry, POReceiptLine, POReceiptLineSplit>
	{
		protected override POReceiptLineSplit EnsureSplit(ILSMaster row)
			=> Base.FindImplementation<POReceiptLineSplittingExtension>().EnsureSplit(row);

		protected override decimal GetUnitRate(POReceiptLine line) => GetUnitRate<POReceiptLine.inventoryID, POReceiptLine.uOM>(line);

		protected override string GetStatus(POReceiptLine line)
		{
			string status = string.Empty;

			bool excludeCurrent = PXParentAttribute.SelectParent<POReceipt>(LineCache, line)?.Released != true;
			
			if (FetchWithLineUOM(line, excludeCurrent, line.CostCenterID) is IStatus availability)
			{
				status = FormatStatus(availability, line.UOM);
				Check(line, availability);
			}

			return status;
		}

		protected override void ExcludeCurrent(ILSDetail currentSplit, IStatus allocated, AvailabilitySigns signs)
		{
			base.ExcludeCurrent(currentSplit, allocated, signs);
			POReceiptLineSplit receiptLineSplt = (POReceiptLineSplit)currentSplit;
			//UnassignedQty is excluded in POReceiptLineSplittingExtension.LineToSplit
			foreach (var unassignedSplit in SelectUnassignedSplits(receiptLineSplt))
			{
				if ((currentSplit.LocationID == null || currentSplit.LocationID == unassignedSplit.LocationID) &&
					(currentSplit.LotSerialNbr == null || string.IsNullOrEmpty(unassignedSplit.LotSerialNbr) || string.Equals(currentSplit.LotSerialNbr, unassignedSplit.LotSerialNbr, StringComparison.InvariantCultureIgnoreCase)))
				{
					base.ExcludeCurrent(unassignedSplit, allocated, signs);
				}
			}

			POReceiptLine pOReceiptLine =
				Base.transactions.Locate(new POReceiptLine { ReceiptNbr = receiptLineSplt.ReceiptNbr, ReceiptType = receiptLineSplt.ReceiptType, LineNbr = receiptLineSplt.LineNbr })
				?? POReceiptLine.PK.Find(Base, receiptLineSplt.ReceiptType, receiptLineSplt.ReceiptNbr, receiptLineSplt.LineNbr, PKFindOptions.IncludeDirty);
			if (pOReceiptLine.IsCorrection == true)
			{
				var origSplits = SelectFrom<POReceiptLineSplit>.
						Where<POReceiptLineSplit.receiptNbr.IsEqual<POReceiptLine.origReceiptNbr.FromCurrent>.
							And<POReceiptLineSplit.receiptType.IsEqual<POReceiptLine.origReceiptType.FromCurrent>>.
							And<POReceiptLineSplit.lineNbr.IsEqual<POReceiptLine.origReceiptLineNbr.FromCurrent>>>.
						View.SelectMultiBound(Base, new[] { pOReceiptLine });
				AvailabilitySigns reverseSigns = new AvailabilitySigns(-signs.SignQtyAvail.Value, -signs.SignQtyHardAvail.Value, -signs.SignQtyActual.Value);
				foreach (POReceiptLineSplit origSplit in origSplits)
				{
					if ((currentSplit.SiteID == null || currentSplit.SiteID == origSplit.SiteID) &&
						(currentSplit.LocationID == null || currentSplit.LocationID == origSplit.LocationID) &&
						(currentSplit.LotSerialNbr == null || string.IsNullOrEmpty(origSplit.LotSerialNbr)
							|| string.Equals(currentSplit.LotSerialNbr, origSplit.LotSerialNbr, StringComparison.InvariantCultureIgnoreCase)))
					{
						base.ExcludeCurrent(origSplit, allocated, reverseSigns);
					}
				}
			}
		}

		private string FormatStatus(IStatus availability, string uom)
		{
			return PXMessages.LocalizeFormatNoPrefixNLA(
				Messages.Availability_Info,
				uom,
				FormatQty(availability.QtyOnHand),
				FormatQty(availability.QtyAvail),
				FormatQty(availability.QtyHardAvail),
				FormatQty(availability.QtyActual));
		}

		protected override void Optimize()
		{
			base.Optimize();

			//package loading and caching
			var select = new
				SelectFrom<POReceiptLine>.
				InnerJoin<INSiteStatusByCostCenter>.On<POReceiptLine.FK.SiteStatusByCostCenter>.
				LeftJoin<INLocationStatusByCostCenter>.On<POReceiptLine.FK.LocationStatusByCostCenter>.
				LeftJoin<INLotSerialStatusByCostCenter>.On<POReceiptLine.FK.LotSerialStatusByCostCenter>.
				Where<
					POReceiptLine.receiptType.IsEqual<POReceipt.receiptType.FromCurrent>.
					And<POReceiptLine.receiptNbr.IsEqual<POReceipt.receiptNbr.FromCurrent>>>.
				View.ReadOnly(Base);
			using (new PXFieldScope(select.View, typeof(INSiteStatusByCostCenter), typeof(INLocationStatusByCostCenter), typeof(INLotSerialStatusByCostCenter)))
			{
				foreach (PXResult<POReceiptLine, INSiteStatusByCostCenter, INLocationStatusByCostCenter, INLotSerialStatusByCostCenter> res in select.Select())
				{
					(var _, var siteStatusByCostCenter, var locationStatusByCostCenter, var lotSerialStatusByCostCenter) = res;

					INSiteStatusByCostCenter.PK.StoreResult(Base, siteStatusByCostCenter);

					if (locationStatusByCostCenter.LocationID != null)
						INLocationStatusByCostCenter.PK.StoreResult(Base, locationStatusByCostCenter);

					if (lotSerialStatusByCostCenter?.LotSerialNbr != null)
						INLotSerialStatusByCostCenter.PK.StoreResult(Base, lotSerialStatusByCostCenter);
				}
			}
		}

		protected override void RaiseQtyExceptionHandling(POReceiptLine line, PXExceptionInfo ei, decimal? newValue)
		{
			LineCache.RaiseExceptionHandling<POReceiptLine.receiptQty>(line, newValue,
				new PXSetPropertyException(ei.MessageFormat, PXErrorLevel.Warning,
					LineCache.GetValueExt<POReceiptLine.inventoryID>(line),
					LineCache.GetValueExt<POReceiptLine.subItemID>(line),
					LineCache.GetValueExt<POReceiptLine.siteID>(line),
					LineCache.GetValueExt<POReceiptLine.locationID>(line),
					LineCache.GetValue<POReceiptLine.lotSerialNbr>(line)));
		}

		protected override void RaiseQtyExceptionHandling(POReceiptLineSplit split, PXExceptionInfo ei, decimal? newValue)
		{
			SplitCache.RaiseExceptionHandling<POReceiptLineSplit.qty>(split, newValue,
				new PXSetPropertyException(ei.MessageFormat, PXErrorLevel.Warning,
					SplitCache.GetValueExt<POReceiptLineSplit.inventoryID>(split),
					SplitCache.GetValueExt<POReceiptLineSplit.subItemID>(split),
					SplitCache.GetValueExt<POReceiptLineSplit.siteID>(split),
					SplitCache.GetValueExt<POReceiptLineSplit.locationID>(split),
					SplitCache.GetValue<POReceiptLineSplit.lotSerialNbr>(split)));
		}

		protected virtual List<Unassigned.POReceiptLineSplit> SelectUnassignedSplits(POReceiptLineSplit assignedSplit)
		{
			var unassignedRow = new Unassigned.POReceiptLineSplit
			{
				ReceiptType = assignedSplit.ReceiptType,
				ReceiptNbr = assignedSplit.ReceiptNbr,
				LineNbr = assignedSplit.LineNbr,
				SplitLineNbr = assignedSplit.SplitLineNbr
			};

			return PXParentAttribute
				.SelectSiblings(
					Base.Caches<Unassigned.POReceiptLineSplit>(),
					unassignedRow,
					IsOptimizationEnabled ? typeof(POReceipt) : typeof(POReceiptLine))
				.Cast<Unassigned.POReceiptLineSplit>()
				.Where(us =>
					us.InventoryID == assignedSplit.InventoryID &&
					us.LineNbr == assignedSplit.LineNbr)
				.ToList();
		}
	}
}
