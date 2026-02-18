using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN.DAC.Projections;
using PX.Objects.IN.DAC.Unbound;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.FS
{
	public class FSAppointmentAddLotSerialPanelExt : AddLotSerialPanelExtBase<AppointmentEntry,
		FSAppointment,
		FSAppointmentDet,
		FSApptLineSplit>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.lotSerialAttributes>();

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDefault(typeof(FSAppointment.branchID))]
		protected virtual void _(Events.CacheAttached<AddLotSerialHeader.branchID> e) { }

		protected override FSAppointmentDet InsertLine(FSAppointmentDet newLine, INItemLotSerialAttributesHeaderSelected lotSerial)
		{
			newLine.InventoryID = lotSerial.InventoryID;
			newLine.SiteID = lotSerial.SiteID;
			newLine.LocationID = lotSerial.LocationID;
			newLine.UOM = lotSerial.BaseUnit;
			newLine.TranDesc = lotSerial.Descr;
			newLine.EstimatedQty = lotSerial.QtySelected;

			return Base.AppointmentDetails.Insert(newLine);
		}

		protected override FSApptLineSplit InsertSplit(FSApptLineSplit newSplit, FSAppointmentDet line, INItemLotSerialAttributesHeaderSelected lotSerial)
		{
			var split = Base.Splits.Insert(newSplit);

			split.InventoryID = lotSerial.InventoryID;
			split.SiteID = lotSerial.SiteID;
			split.LocationID = lotSerial.LocationID;
			split.UOM = lotSerial.BaseUnit;
			split.LotSerialNbr = lotSerial.LotSerialNbr;
			split.Qty = lotSerial.QtySelected;

			split = Base.Splits.Update(split);

			return split;
		}

		protected override bool IsDocumentReadonly(FSAppointment document)
		{
			return !Base.AppointmentDetails.AllowInsert;
		}
	}
}
