using PX.Objects.IN.DAC.Projections;

namespace PX.Objects.IN.GraphExtensions
{
	public abstract class INRegisterAddLotSerialPanelExtBase<TGraph> : AddLotSerialPanelExtBase<TGraph, INRegister, INTran, INTranSplit>
		where TGraph : INRegisterEntryBase
	{
		protected override bool IsDocumentReadonly(INRegister document)
		{
			return !Base.INTranDataMember.AllowInsert;
		}

		protected override INTran InsertLine(INTran newLine, INItemLotSerialAttributesHeaderSelected lotSerial)
		{
			newLine.InventoryID = lotSerial.InventoryID;
			newLine.SiteID = lotSerial.SiteID;
			newLine.UOM = lotSerial.BaseUnit;
			newLine.LocationID = lotSerial.LocationID;
			newLine.TranDesc = lotSerial.Descr;

			return Base.INTranDataMember.Insert(newLine);
		}

		protected override INTranSplit InsertSplit(INTranSplit newSplit, INTran line, INItemLotSerialAttributesHeaderSelected lotSerial)
		{
			var split = Base.INTranSplitDataMember.Insert(newSplit);

			split.LotSerialNbr = lotSerial.LotSerialNbr;
			split = Base.INTranSplitDataMember.Update(split);

			split.Qty = lotSerial.QtySelected;
			split = Base.INTranSplitDataMember.Update(split);

			return split;
		}
	}
}
