using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using System;

namespace PX.Objects.IN.DAC.Unbound
{
	/// <exclude/>
	[PXCacheName(nameof(Messages.AddLotSerialHeader))]
	public class AddLotSerialHeader : PXBqlTable, IBqlTable
	{
		#region LotSerClassID
		/// <summary>
		/// The identifier of the <see cref="INLotSerClass">Lot/Serial Class</see>, to which the Inventory Item belongs.
		/// </summary>
		/// <value>
		/// Corresponds to the <see cref="INLotSerClass.LotSerClassID"/> field.
		/// </value>
		[PXDBString(10, IsUnicode = true)]
		[PXSelector(typeof(
			SearchFor<INLotSerClass.lotSerClassID>
			.Where<
				INLotSerClass.lotSerTrack.IsIn<INLotSerTrack.lotNumbered, INLotSerTrack.serialNumbered>
				.And<INLotSerClass.lotSerAssign.IsEqual<INLotSerAssign.whenReceived>>>),
			DescriptionField = typeof(INLotSerClass.descr))]
		[PXUIField(DisplayName = "Lot/Serial Class")]
		public virtual String LotSerClassID { get; set; }
		public abstract class lotSerClassID : BqlString.Field<lotSerClassID> { }
		#endregion

		#region InventoryID
		/// <summary>
		/// The identifier of the <see cref="InventoryItem">Inventory Item</see>.
		/// </summary>
		/// <value>
		/// Corresponds to the <see cref="InventoryItem.InventoryID"/> field.
		/// </value>
		[AnyInventory(typeof(
			SelectFrom<InventoryItem>
			.InnerJoin<INLotSerClass>.On<InventoryItem.FK.LotSerialClass>
			.Where<
				Match<AccessInfo.userName.FromCurrent>
				.And<InventoryItem.stkItem.IsEqual<True>>
				.And<
					lotSerClassID.FromCurrent.IsNull
					.Or<InventoryItem.lotSerClassID.IsEqual<lotSerClassID.FromCurrent>>>
				.And<INLotSerClass.lotSerTrack.IsIn<INLotSerTrack.lotNumbered, INLotSerTrack.serialNumbered>>
				.And<INLotSerClass.lotSerAssign.IsEqual<INLotSerAssign.whenReceived>>>
			.SearchFor<InventoryItem.inventoryID>),
			typeof(InventoryItem.inventoryCD), typeof(InventoryItem.descr), DisplayName = "Inventory Item")]
		public virtual int? InventoryID { get; set; }
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }
		#endregion
		#region Search
		/// <summary>
		/// A search string.
		/// </summary>
		[PXDBString(IsUnicode = true)]
		[PXUIField(DisplayName = "Search")]
		public virtual String Search { get; set; }
		public abstract class search : BqlString.Field<search> { }
		#endregion
		#region AttributeIdentifiers
		/// <summary>
		/// Array to store attribute identifiers (CSAttribute.attributeID) of lot/serial attributes.
		/// </summary>
		public virtual string[] AttributeIdentifiers { get; set; }
		public abstract class attributeIdentifiers : BqlByteArray.Field<attributeIdentifiers> { }
		#endregion
		#region OnlyAvailable
		[PXBool]
		[PXDefault(true, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Show Available Items Only")]
		public virtual bool? OnlyAvailable { get; set; }
		public abstract class onlyAvailable : PX.Data.BQL.BqlBool.Field<onlyAvailable> { }
		#endregion
		#region ShowLocation
		[PXBool]
		[PXDefault(true, PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual bool? ShowLocation { get; set; }
		public abstract class showLocation : PX.Data.BQL.BqlBool.Field<showLocation> { }
		#endregion
		#region BranchID
		[PXInt]
		[PXDefault(typeof(INRegister.branchID), PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual int? BranchID { get; set; }
		public abstract class branchID : PX.Data.BQL.BqlInt.Field<branchID> { }
		#endregion
	}
}
