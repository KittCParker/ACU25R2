using PX.Data.BQL;
using PX.Data;
using PX.Objects.IN.DAC;

namespace PX.Objects.IN.InventoryRelease.Accumulators.QtyAllocated
{
	[PXHidden]
	[PXAccumulator]
	[PXBreakInheritance]
	public class ItemLotSerialAttributesHeader : INItemLotSerialAttributesHeader
	{
		#region InventoryID
		public new abstract class inventoryID : BqlInt.Field<inventoryID> { }
		#endregion
		#region LotSerialNbr
		public new abstract class lotSerialNbr : BqlString.Field<lotSerialNbr> { }
		#endregion
		#region NoteID
		public new abstract class noteID : BqlGuid.Field<noteID> { }
		#endregion
	}
}
