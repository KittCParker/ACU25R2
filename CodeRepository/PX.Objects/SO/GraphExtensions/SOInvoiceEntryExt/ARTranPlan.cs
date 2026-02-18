using System;
using PX.Common;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.IN;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.SO.GraphExtensions.SOInvoiceEntryExt
{
	public class ARTranPlan : ItemPlan<SOInvoiceEntry, ARInvoice, ARTran>
	{
		public override void _(Events.RowUpdated<ARInvoice> e)
		{
			base._(e);

			if (!e.Cache.ObjectsEqual<ARInvoice.docDate, ARInvoice.hold, ARInvoice.creditHold>(e.Row, e.OldRow))
			{
				foreach (ARTran tran in PXSelect<ARTran,
					Where<ARTran.tranType, Equal<Current<ARInvoice.docType>>,
						And<ARTran.refNbr, Equal<Current<ARInvoice.refNbr>>,
						And<ARTran.lineType, Equal<SOLineType.inventory>,
						And<ARTran.sOOrderNbr, IsNull, And<ARTran.sOShipmentNbr, IsNull>>>>>>
					.Select(Base))
				{
					RaiseRowUpdated(tran);
					Base.Transactions.Cache.MarkUpdated(tran);
				}
			}
		}

		public override INItemPlan DefaultValues(INItemPlan planRow, ARTran tran)
		{
			if (!IsDirectLineNotLinkedToSO(tran) || tran.Released == true)
				return null;

			ARInvoice parent = (ARInvoice)Base.Caches<ARInvoice>().Current;
			bool? hold = parent.Hold | parent.CreditHold;

			planRow.BAccountID = tran.CustomerID;
			planRow.PlanType = (hold == true) ? INPlanConstants.Plan69 : INPlanConstants.Plan62;
			planRow.InventoryID = tran.InventoryID;
			planRow.SubItemID = tran.SubItemID;
			planRow.SiteID = tran.SiteID;
			planRow.LocationID = tran.LocationID;
			planRow.CostCenterID = tran.CostCenterID;
			planRow.ProjectID = tran.ProjectID;
			planRow.TaskID = tran.TaskID;
			planRow.Reverse = (tran.InvtMult > 0) ^ (tran.BaseQty < 0m);
			planRow.PlanDate = parent.DocDate;
			planRow.UOM = tran.UOM;
			planRow.PlanQty = Math.Abs(tran.BaseQty ?? 0m);
			planRow.RefNoteID = parent.NoteID;
			planRow.Hold = hold;

			planRow.LotSerialNbr = tran.LotSerialNbr;
			var splitCache = Base.Caches<ARTranAsSplit>();
			var split = splitCache.Locate(ARTranAsSplit.FromARTran(tran));
			planRow.IsTempLotSerial = (split != null) && splitCache.GetStatus(split).IsNotIn(PXEntryStatus.Deleted, PXEntryStatus.InsertedDeleted)
				&& !string.IsNullOrEmpty(split.AssignedNbr) && INLotSerialNbrAttribute.StringsEqual(split.AssignedNbr, tran.LotSerialNbr);
			if (planRow.IsTempLotSerial == true)
			{
				planRow.LotSerialNbr = null;
			}

			return planRow;
		}

		public static bool IsDirectLineNotLinkedToSO(ARTran tran)
		{
			return tran.SOShipmentNbr == null && tran.SOOrderNbr == null
				&& tran.LineType == SOLineType.Inventory && tran.InvtMult != 0;
		}
	}
}
