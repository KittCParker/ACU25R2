using PX.Common;
using PX.Data;
using PX.Objects.AM.Attributes;
using PX.Objects.CS;
using PX.Objects.IN.DAC.Projections;
using PX.Objects.IN.DAC.Unbound;
using PX.Objects.IN.GraphExtensions;
using PX.Objects.SO;

namespace PX.Objects.AM.GraphExtensions
{
	public class AddLotSerialPanelExt : AddLotSerialPanelExtBase<MaterialEntry, AMBatch, AMMTran, AMMTranSplit>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.lotSerialAttributes>();

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDefault(typeof(AMBatch.branchID))]
		protected virtual void _(Events.CacheAttached<AddLotSerialHeader.branchID> e) { }
		protected override bool IsDocumentReadonly(AMBatch document)
		{
			return !Base.batch.Current.Status.IsIn(DocStatus.Balanced, DocStatus.Hold);
		}

		protected override AMMTran InsertLine(AMMTran newLine, INItemLotSerialAttributesHeaderSelected lotSerial)
		{
			newLine.InventoryID = lotSerial.InventoryID;
			newLine.SiteID = lotSerial.SiteID;
			newLine.UOM = lotSerial.BaseUnit;
			newLine.LocationID = lotSerial.LocationID;
			newLine.TranDesc = lotSerial.Descr;

			return Base.transactions.Insert(newLine);
		}

		protected override AMMTranSplit InsertSplit(AMMTranSplit newSplit, AMMTran line, INItemLotSerialAttributesHeaderSelected lotSerial)
		{
			var split = Base.splits.Insert(newSplit);

			split.LotSerialNbr = lotSerial.LotSerialNbr;
			split = Base.splits.Update(split);

			split.Qty = lotSerial.QtySelected;
			split = Base.splits.Update(split);

			return split;
		}
	}
}
