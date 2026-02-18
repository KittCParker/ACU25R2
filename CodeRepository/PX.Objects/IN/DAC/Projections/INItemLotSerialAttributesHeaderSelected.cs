using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.Common;
using PX.Objects.Common.Attributes;
using PX.Objects.Common.Bql;
using PX.Objects.Common.Interfaces;
using PX.Objects.CS;
using PX.Objects.IN.DAC.Unbound;
using System;

namespace PX.Objects.IN.DAC.Projections
{
	/// <exclude/>
	[PXCacheName(nameof(Messages.INItemLotSerialAttributesHeaderSelected))]
	[PXProjection(typeof(SelectFrom<INItemLotSerialAttributesHeader>
		.InnerJoin<INItemLotSerial>.On<INItemLotSerialAttributesHeader.FK.INItemLotSerial>
		.InnerJoin<INSiteLotSerial>.On<
			INSiteLotSerial.inventoryID.IsEqual<INItemLotSerialAttributesHeader.inventoryID>
			.And<INSiteLotSerial.lotSerialNbr.IsEqual<INItemLotSerialAttributesHeader.lotSerialNbr>>
			.And<INSiteLotSerial.siteID.IsNotEqual<SiteAnyAttribute.transitSiteID>>>
		.InnerJoin<INSite>.On<
			INSiteLotSerial.siteID.IsEqual<INSite.siteID>
			.And<Where<INSite.baseCuryID, EqualBaseCuryID<Current2<AddLotSerialHeader.branchID>>>>>
		.LeftJoin<INLotSerialStatusByCostCenter>.On<
			INLotSerialStatusByCostCenter.inventoryID.IsEqual<INSiteLotSerial.inventoryID>
			.And<INLotSerialStatusByCostCenter.siteID.IsEqual<INSiteLotSerial.siteID>>
			.And<INLotSerialStatusByCostCenter.lotSerialNbr.IsEqual<INSiteLotSerial.lotSerialNbr>>
			.And<INLotSerialStatusByCostCenter.costCenterID.IsEqual<CostCenter.freeStock>>
			.And<AddLotSerialHeader.showLocation.FromCurrent.Value.IsEqual<True>>>
		.LeftJoin<INLocation>.On<
			INLotSerialStatusByCostCenter.locationID.IsEqual<INLocation.locationID>>
		.InnerJoin<InventoryItem>.On<
			InventoryItem.inventoryID.IsEqual<INSiteLotSerial.inventoryID>
			.And<InventoryItem.stkItem.IsEqual<True>>>
		.Where<
			CurrentMatch<INSite, AccessInfo.userName>
			.And<FeatureInstalled<FeaturesSet.interBranch>
				.Or<SameOrganizationBranch<INSite.branchID, Current<AddLotSerialHeader.branchID>>>>>),
		Persistent = false)]
	public class INItemLotSerialAttributesHeaderSelected : PXBqlTable, IQtySelectable, IPXSelectable, IBqlTable
	{
		#region Selected
		[PXBool]
		[PXUnboundDefault(false)]
		[PXUIField(DisplayName = "Selected")]
		public virtual bool? Selected { get; set; }
		public abstract class selected : BqlBool.Field<selected> { }
		#endregion
		#region LotSerClassID
		[PXDBString(10, IsUnicode = true, BqlField = typeof(InventoryItem.lotSerClassID))]
		public virtual string LotSerClassID { get; set; }
		public abstract class lotSerClassID : BqlString.Field<lotSerClassID> { }
		#endregion
		#region InventoryID
		[StockItem(BqlField = typeof(INItemLotSerialAttributesHeader.inventoryID), IsKey = true)]
		[PXDefault]
		public virtual int? InventoryID { get; set; }
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }
		#endregion
		#region LotSerialNbr
		[PXDefault]
		[LotSerialNbr(BqlField = typeof(INItemLotSerialAttributesHeader.lotSerialNbr), IsKey = true)]
		public virtual string LotSerialNbr { get; set; }
		public abstract class lotSerialNbr : BqlString.Field<lotSerialNbr> { }
		#endregion
		#region MfgLotSerialNbr
		[PXDBString(100, IsUnicode = true, BqlField = typeof(INItemLotSerialAttributesHeader.mfgLotSerialNbr))]
		[PXUIField(DisplayName = "Manufacturer Lot/Serial Nbr.")]
		public virtual string MfgLotSerialNbr { get; set; }
		public abstract class mfgLotSerialNbr : BqlString.Field<mfgLotSerialNbr> { }
		#endregion
		#region Descr
		[PXDBLocalizableString(Common.Constants.TranDescLength, IsUnicode = true, BqlField = typeof(INItemLotSerialAttributesHeader.descr), IsProjection = true)]
		[PXUIField(DisplayName = "Description", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual String Descr { get; set; }
		public abstract class descr : BqlString.Field<descr> { }
		#endregion
		#region SiteID
		[Site(BqlField = typeof(INSiteLotSerial.siteID), IsKey = true)]
		public virtual Int32? SiteID { get; set; }
		public abstract class siteID : BqlInt.Field<siteID> { }
		#endregion
		#region LocationID
		[PXDBCalced(typeof(IsNull<INLotSerialStatusByCostCenter.locationID, int0>), typeof(int))]
		[PXInt(IsKey = true)]
		public virtual Int32? LocationID { get; set; }
		public abstract class locationID : BqlInt.Field<locationID> { }
		#endregion
		#region LocationCD
		[PXUIVisible(typeof(Where<AddLotSerialHeader.showLocation.FromCurrent.IsEqual<True>>))]
		[LocationRaw(BqlField = typeof(INLocation.locationCD), DisplayName = "Location")]
		public virtual string LocationCD { get; set; }
		public abstract class locationCD : BqlString.Field<locationCD> { }
		#endregion
		#region BaseUnit
		public abstract class baseUnit : BqlString.Field<baseUnit> { }
		[INUnit(DisplayName = "Base Unit", Visibility = PXUIVisibility.Visible, BqlField = typeof(InventoryItem.baseUnit))]
		public virtual String BaseUnit { get; set; }
		#endregion
		#region QtyOnHand
		[PXDBCalced(typeof(IIf<Where<INLotSerialStatusByCostCenter.qtyOnHand, IsNull>, INSiteLotSerial.qtyOnHand,
			Minimum<INLotSerialStatusByCostCenter.qtyOnHand, INSiteLotSerial.qtyOnHand>>),
			typeof(decimal))]
		[PXQuantity]
		[PXUIField(DisplayName = "Qty. On Hand")]
		public virtual Decimal? QtyOnHand { get; set; }
		public abstract class qtyOnHand : BqlDecimal.Field<qtyOnHand> { }
		#endregion
		#region QtyAvail
		[PXDBCalced(typeof(IIf<Where<INLotSerialStatusByCostCenter.qtyAvail, IsNull>, INSiteLotSerial.qtyAvail,
			Minimum<INLotSerialStatusByCostCenter.qtyAvail, INSiteLotSerial.qtyAvail>>),
			typeof(decimal))]
		[PXQuantity]
		[PXUIField(DisplayName = "Qty. Available")]
		public virtual Decimal? QtyAvail { get; set; }
		public abstract class qtyAvail : BqlDecimal.Field<qtyAvail> { }
		#endregion
		#region QtyHardAvail
		[PXDBCalced(typeof(IIf<Where<INLotSerialStatusByCostCenter.qtyHardAvail, IsNull>, INSiteLotSerial.qtyHardAvail,
			Minimum<INLotSerialStatusByCostCenter.qtyHardAvail, INSiteLotSerial.qtyHardAvail>>),
			typeof(decimal))]
		[PXQuantity]
		[PXUIField(DisplayName = "Qty. Available For Shipping")]
		public virtual Decimal? QtyHardAvail { get; set; }
		public abstract class qtyHardAvail : BqlDecimal.Field<qtyHardAvail> { }
		#endregion
		#region QtySelected
		[PXQuantity]
		[PXUnboundDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Qty. Selected")]
		public virtual Decimal? QtySelected { get; set; }
		public abstract class qtySelected : BqlDecimal.Field<qtySelected> { }
		#endregion
		#region ExpireDate
		[PXDBDate(BqlField = typeof(INItemLotSerial.expireDate))]
		public virtual DateTime? ExpireDate { get; set;	}
		public abstract class expireDate : BqlDateTime.Field<expireDate> { }
		#endregion
		#region NoteID
		[BorrowedNote(typeof(INItemLotSerialAttributesHeader), typeof(INItemLotSerialAttributesMaint), BqlField = typeof(INItemLotSerialAttributesHeader.noteID))]
		[PXReplaceUDFConfiguration(typeof(INItemLotSerialAttributesHeader))]
		public virtual Guid? NoteID { get; set; }
		public abstract class noteID : BqlGuid.Field<noteID> { }
		#endregion
	}
}
