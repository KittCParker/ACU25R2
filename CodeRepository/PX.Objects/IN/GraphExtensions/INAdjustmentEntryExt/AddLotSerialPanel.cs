using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN.DAC.Projections;

namespace PX.Objects.IN.GraphExtensions.INAdjustmentEntryExt
{
	public class AddLotSerialPanelExt : INRegisterAddLotSerialPanelExtBase<INAdjustmentEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.lotSerialAttributes>();

		protected override INTran InsertLine(INTran newLine, INItemLotSerialAttributesHeaderSelected lotSerial)
		{
			newLine.InventoryID = lotSerial.InventoryID;
			newLine.SiteID = lotSerial.SiteID;
			newLine.UOM = lotSerial.BaseUnit;
			newLine.LocationID = lotSerial.LocationID;
			newLine.TranDesc = lotSerial.Descr;
			newLine.LotSerialNbr = lotSerial.LotSerialNbr;
			newLine.Qty = lotSerial.QtySelected;

			return Base.INTranDataMember.Insert(newLine);
		}

		protected override INTranSplit InsertSplit(INTranSplit newSplit, INTran line, INItemLotSerialAttributesHeaderSelected lotSerial)
		{
			return Base.INTranSplitDataMember.Current;
		}

	}
}
