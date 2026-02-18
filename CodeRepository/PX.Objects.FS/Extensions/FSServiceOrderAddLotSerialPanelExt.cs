using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN.DAC.Projections;
using PX.Objects.IN.DAC.Unbound;
using PX.Objects.IN.GraphExtensions;
using System.Linq;

namespace PX.Objects.FS
{
	public class FSServiceOrderAddLotSerialPanelExt : AddLotSerialPanelExtBase<ServiceOrderEntry,
		FSServiceOrder,
		FSSODet,
		FSSODetSplit>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.lotSerialAttributes>();

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDefault(typeof(FSServiceOrder.branchID))]
		protected virtual void _(Events.CacheAttached<AddLotSerialHeader.branchID> e) { }

		protected override FSSODet InsertLine(FSSODet newLine, INItemLotSerialAttributesHeaderSelected lotSerial)
		{
			newLine.InventoryID = lotSerial.InventoryID;
			newLine.SiteID = lotSerial.SiteID;
			newLine.LocationID = lotSerial.LocationID;
			newLine.UOM = lotSerial.BaseUnit;
			newLine.TranDesc = lotSerial.Descr;

			return Base.ServiceOrderDetails.Insert(newLine);
		}

		protected override FSSODetSplit InsertSplit(FSSODetSplit newSplit, FSSODet line, INItemLotSerialAttributesHeaderSelected lotSerial)
		{
			FSSODetSplit emptyInsertedSplit = Base.Splits.Cache.Inserted.RowCast<FSSODetSplit>()
				.Where(s => s.LineNbr == line.LineNbr && s.LotSerialNbr == null)
				.FirstOrDefault();

			var split = emptyInsertedSplit ?? Base.Splits.Insert(newSplit);

			split.InventoryID = lotSerial.InventoryID;
			split.SiteID = lotSerial.SiteID;
			split.LocationID = lotSerial.LocationID;
			split.UOM = lotSerial.BaseUnit;
			split.LotSerialNbr = lotSerial.LotSerialNbr;
			split.Qty = lotSerial.QtySelected;
			split.IsAllocated = true;

			split = Base.Splits.Update(split);

			return split;
		}

		protected override bool IsDocumentReadonly(FSServiceOrder document)
		{
			return !Base.ServiceOrderDetails.AllowInsert;
		}
	}
}
