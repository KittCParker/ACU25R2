using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AM.Attributes;
using PX.Objects.AM.CacheExtensions;
using PX.Objects.AP;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PO;
using System;

namespace PX.Objects.AM
{
	public enum PeriodKind
	{
		Day = 1,
		Week = 2,
		Month = 3,
	}

	public enum EventType
	{
		Order = 1,
		Operation = 2,
		Material = 3
	}

	public enum ResourceType
	{
		Order = 1,
		Operation = 2,
		Material = 3
	}

	public class SchedulerCacheProcessReturn
	{
		public DateTime? StartDate { get; set; }
		public DateTime? EndDate { get; set; }

		public int SortOrderHead { get; set; }
	}

	/// <summary>
	/// Prod opers matls
	/// </summary>
	[Serializable]
    [PXCacheName("Production Operations & Materials")]
    public class ProdOperMatl : AMProdOper
    {
		#region BQL Mappings
		public new abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }
		public new abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }
		public new abstract class operationID : PX.Data.BQL.BqlInt.Field<operationID> { }
		public new abstract class operationCD : PX.Data.BQL.BqlInt.Field<operationCD> { }
		public new abstract class descr : PX.Data.BQL.BqlString.Field<descr> { }
		public new abstract class wcID : PX.Data.BQL.BqlString.Field<wcID> { }
		public new abstract class qtyRemaining : PX.Data.BQL.BqlDecimal.Field<qtyRemaining> { }
		public new abstract class qtyComplete : PX.Data.BQL.BqlDecimal.Field<qtyComplete> { }
		public new abstract class qtyScrapped : PX.Data.BQL.BqlDecimal.Field<qtyScrapped> { }
		public new abstract class planLaborTime : PX.Data.BQL.BqlInt.Field<planLaborTime> { }
		public new abstract class actualLaborTime : PX.Data.BQL.BqlInt.Field<actualLaborTime> { }
		public new abstract class statusID : PX.Data.BQL.BqlString.Field<statusID> { }
		public new abstract class pOOrderNbr : PX.Data.BQL.BqlString.Field<pOOrderNbr> { }
		public new abstract class pOLineNbr : PX.Data.BQL.BqlInt.Field<pOLineNbr> { }
		public new abstract class vendorID : PX.Data.BQL.BqlInt.Field<vendorID> { }
		public new abstract class outsideProcess : PX.Data.BQL.BqlBool.Field<outsideProcess> { }
		public new abstract class shippedQuantity : PX.Data.BQL.BqlDecimal.Field<shippedQuantity> { }
		public new abstract class shipRemainingQty : PX.Data.BQL.BqlDecimal.Field<shipRemainingQty> { }
		public new abstract class atVendorQuantity : PX.Data.BQL.BqlDecimal.Field<atVendorQuantity> { }
		public new abstract class qtytoProd : PX.Data.BQL.BqlDecimal.Field<qtytoProd> { }
		#endregion

		#region OperUOM
		/// <summary>
		/// Operation UOM
		/// </summary>
        [PXString]
        [PXUIField(DisplayName = "UOM", Visible = false, Visibility = PXUIVisibility.Invisible)]
        public virtual string OperUOM { get; set; }
        public abstract class operUOM : PX.Data.BQL.BqlString.Field<operUOM> { }
        #endregion 
		#region OperationEventCD
		/// <summary>
		/// Operation Description on the event cell
		/// </summary>
        [PXString]
		[PXUIField(Visible = false, Visibility = PXUIVisibility.Invisible)]
        public virtual string OperationEventCD { get; set; }
        public abstract class operationEventCD : PX.Data.BQL.BqlString.Field<operationEventCD> { }
        #endregion
		#region OperMatlLineID
		public abstract class operMatlLineID : BqlInt.Field<operMatlLineID> { }

		/// <summary>
		/// Line ID to keep track of the grid row
		/// </summary>
		[PXInt]
		[PXUIField(Visible = false, Visibility = PXUIVisibility.Invisible)]
		public virtual int? OperMatlLineID { get; set; }
		#endregion
		#region LackOfMaterials
		/// <summary>
		/// Indicates whether any materials of any operations hasn't completely received materials 
		/// </summary>
		[PXUIField(DisplayName = "Lack Of Materials", Visible = false, Visibility = PXUIVisibility.Invisible)]
		[PXBool]
        public virtual bool? LackOfMaterials { get; set; }

        public abstract class lackOfMaterials : Data.BQL.BqlBool.Field<lackOfMaterials> { }
        #endregion
		#region POPromiseDate - Outside Process
		/// <summary>
		/// PO Promise Date 
		/// </summary>
        [PXDate]
        [PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
        [PXUIField(DisplayName = "Promised On", Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
        public virtual DateTime? POPromiseDate { get; set; }
        public abstract class pOPromiseDate : PX.Data.BQL.BqlDateTime.Field<pOPromiseDate> { }
        #endregion
		#region ShipRemainingQty
		/// <summary>
		/// Remaining Qty. to Ship
		/// </summary>
        [PXQuantity]
        [PXUnboundDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Remaining Qty. to Ship", Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
        [PXFormula(typeof(SubNotLessThanZero<ProdOperMatl.qtytoProd, ProdOperMatl.shippedQuantity>))]
        public override Decimal? ShipRemainingQty { get; set; }
        #endregion
		#region AtVendorQuantity
		/// <summary>
		/// At Vendor Qty.
		/// </summary>
        [PXQuantity]
        [PXUnboundDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "At Vendor Qty.", Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
		[PXFormula(typeof(Switch<Case<Where<Current<AMPSetup.inclScrap>, Equal<True>>,
			SubNotLessThanZero<ProdOperMatl.shippedQuantity, Add<ProdOperMatl.qtyComplete, ProdOperMatl.qtyScrapped>>>,
			SubNotLessThanZero<ProdOperMatl.shippedQuantity, ProdOperMatl.qtyComplete>>))]
        public override Decimal? AtVendorQuantity { get; set; }
        #endregion

		#region MaterialID
		/// <summary>
		/// Material Inventory ID
		/// </summary>
		[PXInt]
		[PXSelector(typeof(Search<InventoryItem.inventoryID, Where<Match<Current<AccessInfo.userName>>>>),
			SubstituteKey = typeof(InventoryItem.inventoryCD),
			DescriptionField = typeof(InventoryItem.descr), ValidateValue = false)]
        [PXUIField(DisplayName = "Material ID", Visibility = PXUIVisibility.SelectorVisible)]
        public virtual Int32? MaterialID { get; set; }
        public abstract class materialID : PX.Data.BQL.BqlInt.Field<materialID> { }
        #endregion
		#region MaterialCD
		/// <summary>
		/// Material InventoryCD
		/// </summary>
        [PXString]
		[PXUIField(Visible = false, Visibility = PXUIVisibility.Invisible)]
        public virtual String MaterialCD { get; set; }
        public abstract class materialCD : PX.Data.BQL.BqlString.Field<materialCD> { }
        #endregion
		#region MatlDescr
		/// <summary>
		/// Material Description
		/// </summary>
        [PXString]
		[PXUIField(DisplayName = "Description", Visible = false, Visibility = PXUIVisibility.Invisible)]
        public virtual String MatlDescr { get; set; }
        public abstract class matlDescr : PX.Data.BQL.BqlString.Field<matlDescr> { }
        #endregion
		#region MaterialSiteID
		/// <summary>
		/// Material Warehouse ID
		/// </summary>
		[PXInt]
		[PXSelector(typeof(Search<INSite.siteID,
			Where<Match<INSite, Current<AccessInfo.userName>>>>), SubstituteKey = typeof(INSite.siteCD), ValidateValue = false)]
		[PXUIField(DisplayName = "Warehouse", Visibility = PXUIVisibility.Visible, FieldClass = SiteAnyAttribute.DimensionName)]
        public virtual Int32? MaterialSiteID { get; set; }

        public abstract class materialSiteID : PX.Data.BQL.BqlInt.Field<materialSiteID> { }
        #endregion
        #region MaterialLocationID
		/// <summary>
		/// Material location
		/// </summary>
		[PXInt]
		[PXSelector(typeof(Search<INLocation.locationID, Where<INLocation.siteID, Equal<Optional<materialSiteID>>>>),
			SubstituteKey = typeof(INLocation.locationCD), ValidateValue = false)]
    	[PXUIField(DisplayName = "Location", Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible, FieldClass = LocationAttribute.DimensionName)]
		public virtual Int32? MaterialLocationID { get; set; }

		/// <summary>
		/// <inheritdoc cref="Location"/>
		/// </summary>
        public abstract class materialLocationID : PX.Data.BQL.BqlInt.Field<materialLocationID> { }
        #endregion
		#region ReceivedDescr
		/// <summary>
		/// Received % to display on Material cell
		/// </summary>
        [PXString]
		[PXUIField(Visible = false, Visibility = PXUIVisibility.Invisible)]
        public virtual String ReceivedDescr { get; set; }

        public abstract class receivedDescr : PX.Data.BQL.BqlString.Field<receivedDescr> { }
        #endregion
		#region IssuedDescr
		/// <summary>
		/// Issued % to display on material cell
		/// </summary>
        [PXString]
		[PXUIField(Visible = false, Visibility = PXUIVisibility.Invisible)]
        public virtual String IssuedDescr { get; set; }

        public abstract class issuedDescr : PX.Data.BQL.BqlString.Field<issuedDescr> { }
        #endregion
        #region MaterialScheduledStart
		/// <summary>
		/// Material Start Date
		/// </summary>
        [PXDateAndTime(DisplayMask = "g", UseTimeZone = true)]
        [PXUIField(DisplayName = "Material Scheduled Start")]
        public virtual DateTime? MaterialScheduledStart { get; set; }

        public abstract class materialScheduledStart : PX.Data.BQL.BqlDateTime.Field<materialScheduledStart> { }
        #endregion 
        #region MaterialScheduledEnd
		/// <summary>
		/// Material End Date
		/// </summary>
        [PXDateAndTime(DisplayMask = "g", UseTimeZone = true)]
        [PXUIField(DisplayName = "Material Scheduled End")]
        public virtual DateTime? MaterialScheduledEnd { get; set; }
        public abstract class materialScheduledEnd : PX.Data.BQL.BqlDateTime.Field<materialScheduledEnd> { }
        #endregion
        #region RequiredMaterialQty
		/// <inheritdoc cref="AMProdMatl.QtyReq"/>
        [PXDecimal]
        [PXUIField(DisplayName = "Required Material Qty.")]
        public virtual decimal? RequiredMaterialQty { get; set; }
        public abstract class requiredMaterialQty : PX.Data.BQL.BqlDecimal.Field<requiredMaterialQty> { }
        #endregion
        #region IssuedMaterialQty
		/// <inheritdoc cref="AMProdMatl.QtyActual"/>
        [PXDecimal]
        [PXUIField(DisplayName = "Issued Material Qty.")]
        public virtual decimal? IssuedMaterialQty { get; set; }
        public abstract class issuedMaterialQty : PX.Data.BQL.BqlDecimal.Field<issuedMaterialQty> { }
        #endregion
        #region RemainingMaterialQty
		/// <inheritdoc cref="AMProdMatl.QtyRemaining"/>
        [PXDecimal]
        [PXUIField(DisplayName = "Remaining Material Qty.")]
        public virtual decimal? RemainingMaterialQty { get; set; }
        public abstract class remainingMaterialQty : PX.Data.BQL.BqlDecimal.Field<remainingMaterialQty> { }
        #endregion
        #region MaterialUOM
		/// <inheritdoc cref="AMProdMatl.UOM"/>
        [PXString(10, IsUnicode = true)]
        [PXUIField(DisplayName = "Material UOM", Visible = false, Visibility = PXUIVisibility.Invisible)]
        public virtual string MaterialUOM { get; set; }
        public abstract class materialUOM : PX.Data.BQL.BqlString.Field<materialUOM> { }
        #endregion
		#region IsMatlPOLinked
		/// <summary>
		/// Material Linked to PO?
		/// </summary>
		[PXBool]
		[PXUIField(Visible = false,Visibility = PXUIVisibility.Invisible)]
		public virtual bool? IsMatlPOLinked { get; set; }

		public abstract class isMatlPOLinked : BqlBool.Field<isMatlPOLinked> { }
		#endregion
        #region MatlPOOrderType
		/// <summary>
		/// Materil Purchase Order Type - Default - RO
		/// </summary>
        [PXString(IsKey = true)]
		[PXUnboundDefault(POOrderType.RegularOrder)]
        [PXUIField(Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
        public virtual string MatlPOOrderType { get; set; }
        public abstract class matlPOOrderType : PX.Data.BQL.BqlString.Field<matlPOOrderType> { }
        #endregion
		#region MatlPOOrderNbr
		/// <summary>
		/// Linked PO Order Nbr for Material
		/// </summary>
        [PXString(20, IsUnicode = true, IsKey = true)]
        [PXUIField(DisplayName = "Purchase Order", Enabled = false, Visible = false)]
		[PXSelector(typeof(Search<POOrder.orderNbr, Where<POOrder.orderType, Equal<Optional<ProdOperMatl.matlPOOrderType>>>>))]
        public virtual string MatlPOOrderNbr { get; set; }
        public abstract class matlPOOrderNbr : PX.Data.BQL.BqlString.Field<matlPOOrderNbr> { }
        #endregion
		#region POPromiseDate - ProdMatl POPromiseDate
		/// <summary>
		/// Material PO Promise Date
		/// </summary>
        [PXDate]
        [PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
        [PXUIField(DisplayName = "Promised On", Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
        public virtual DateTime? MatlPOPromiseDate { get; set; }

        public abstract class matlPOPromiseDate : PX.Data.BQL.BqlDateTime.Field<matlPOPromiseDate> { }
        #endregion
		#region MatlPOOrderQty
		/// <summary>
		/// Material PO Qty
		/// </summary>
        [PXQuantity]
        [PXUIField(DisplayName = "Order Qty.", Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
        public virtual Decimal? MatlPOOrderQty { get; set; }

        public abstract class matlPOOrderQty : PX.Data.BQL.BqlDecimal.Field<matlPOOrderQty> { }
        #endregion
		#region MatlPOOpenQty
		/// <summary>
		/// Material PO Open Qty
		/// </summary>
        [PXQuantity]
        [PXUIField(DisplayName = "Open Qty.", Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
        public virtual Decimal? MatlPOOpenQty { get; set; }

        public abstract class matlPOOpenQty : PX.Data.BQL.BqlDecimal.Field<matlPOOpenQty> { }
        #endregion
		#region MatlPOLineDescr
		/// <summary>
		/// Material PO Line Descr
		/// </summary>
        [PXString]
        [PXUIField(DisplayName = "Line Desc.", Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
        public virtual String MatlPOLineDescr { get; set; }

        public abstract class matlPOLineDescr : PX.Data.BQL.BqlString.Field<matlPOLineDescr> { }
        #endregion
		#region MatlPOUOM
		/// <summary>
		/// Material PO UOM
		/// </summary>
        [PXString]
        [PXUIField(DisplayName = "UOM", Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
        public virtual String MatlPOUOM { get; set; }

        public abstract class matlPOUOM : PX.Data.BQL.BqlString.Field<matlPOUOM> { }
        #endregion
		#region MatlPOVendorID
		/// <summary>
		/// Material PO Vendor ID
		/// </summary>
		[PXInt]
		[PXSelector(typeof(Search2<BAccountR.bAccountID,
			LeftJoin<Vendor, On<BAccountR.bAccountID, Equal<Vendor.bAccountID>,
				And<Match<Vendor, Current<AccessInfo.userName>>>>>>), SubstituteKey = typeof(BAccountR.acctCD))]
		[PXUIField(DisplayName = "Vendor", Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
        public virtual Int32? MatlPOVendorID { get; set; }

        public abstract class matlPOVendorID : PX.Data.BQL.BqlInt.Field<matlPOVendorID> { }
        #endregion
		#region MaterialType
		/// <inheritdoc cref="AMProdMatl.MaterialType"/>
        [PXInt]
        [PXUIField(DisplayName = "Material Type", Visible = false, Visibility = PXUIVisibility.Invisible)]
        [AMMaterialType.ProductionList]
        public virtual int? MaterialType { get; set; }

        public abstract class materialType : PX.Data.BQL.BqlInt.Field<materialType> { }
        #endregion
		#region MatlSubcontractSource
		/// <inheritdoc cref="AMProdMatl.SubcontractSource"/>
        [PXInt]
        [PXUIField(DisplayName = "Subcontract Source", Visible = false, Visibility = PXUIVisibility.Invisible)]
        [AMSubcontractSource.List]
        public virtual int? MatlSubcontractSource { get; set; }
        public abstract class matlSubcontractSource : PX.Data.BQL.BqlInt.Field<matlSubcontractSource> { }
        #endregion
		#region MaterialMarkFor
		/// <summary>
		/// Material mark for
		/// </summary>
		[PXInt]
		[PXUnboundDefault(MaterialDefaultMarkFor.NoDefault)]
        [MaterialDefaultMarkFor.StockItemList]
		[PXIntList(new[] { 
                        MaterialDefaultMarkFor.NoDefault,
                        MaterialDefaultMarkFor.Purchase,
                        MaterialDefaultMarkFor.Production
                    },
                    new[] {
                        Messages.None,
                        Messages.Purchase,
                        Messages.Production,
                    })]
        [PXUIField(DisplayName = "Mark For", Visible = false, Visibility = PXUIVisibility.Invisible)]
        public int? MaterialMarkFor { get; set; }

        public abstract class materialMarkFor : PX.Data.BQL.BqlInt.Field<materialMarkFor> { }
        #endregion
		#region SupplyOrderType
		/// <summary>
		/// Linked Prod Order - Order Type
		/// </summary>
        [PXString]
		[PXUIField(Visible = false, Visibility = PXUIVisibility.Invisible)]
        public virtual string SupplyOrderType { get; set; }

        public abstract class supplyOrderType : PX.Data.BQL.BqlString.Field<supplyOrderType> { }
        #endregion
        #region SupplyProdOrdID
		/// <summary>
		/// Linked Prod Order - Prod Ord ID
		/// </summary>
		[PXString]
		[PXUIField(Visible = false, Visibility = PXUIVisibility.Invisible)]
        public virtual string SupplyProdOrdID { get; set; }
        public abstract class supplyProdOrdID : PX.Data.BQL.BqlString.Field<supplyProdOrdID> { }
        #endregion
		#region IsMatlRegularStockWBom
		/// <summary>
		/// Material Regular Stock Item With BOM
		/// </summary>
		[PXBool]
		[PXUIField(Visible = false,Visibility = PXUIVisibility.Invisible)]
		public virtual bool? IsMatlRegularStockWBom { get; set; }

		public abstract class isMatlRegularStockWBom : BqlBool.Field<isMatlRegularStockWBom> { }
		#endregion
		#region IsMatlRegularStockWBom
		/// <summary>
		/// Material Regular Stock Item Without BOM
		/// </summary>
		[PXBool]
		[PXUIField(Visible = false,Visibility = PXUIVisibility.Invisible)]
		public virtual bool? IsMatlRegularStockWOBom { get; set; }

		public abstract class isMatlRegularStockWOBom : BqlBool.Field<isMatlRegularStockWOBom> { }
		#endregion
		#region IsMatlSubCWBomMFG
		/// <summary>
		/// Material Subcontract Stock Item With BOM
		/// </summary>
		[PXBool]
		[PXUIField(Visible = false,Visibility = PXUIVisibility.Invisible)]
		public virtual bool? IsMatlSubCWBomMFG { get; set; }

		public abstract class isMatlSubCWBomMFG : BqlBool.Field<isMatlSubCWBomMFG> { }
		#endregion
		#region IsMatlSubCWOBomMFG
		/// <summary>
		/// Material Subcontract Stock Item Without BOM
		/// </summary>
		[PXBool]
		[PXUIField(Visible = false,Visibility = PXUIVisibility.Invisible)]
		public virtual bool? IsMatlSubCWOBomMFG { get; set; }

		public abstract class isMatlSubCWOBomMFG : BqlBool.Field<isMatlSubCWOBomMFG> { }
		#endregion
		#region IsMatlRegularNS
		/// <summary>
		/// Material Regular Non Stock
		/// </summary>
		[PXBool]
		[PXUIField(Visible = false,Visibility = PXUIVisibility.Invisible)]
		public virtual bool? IsMatlRegularNS { get; set; }
		public abstract class isMatlRegularNS : BqlBool.Field<isMatlRegularNS> { }
		#endregion
		#region IsMatlSubCNS
		/// <summary>
		/// Material Subcontract Non Stock
		/// </summary>
		[PXBool]
		[PXUIField(Visible = false,Visibility = PXUIVisibility.Invisible)]
		public virtual bool? IsMatlSubCNS { get; set; }

		public abstract class isMatlSubCNS : BqlBool.Field<isMatlSubCNS> { }
		#endregion
    }

	/// <summary>
	/// Projection used during processing of Operations & Materials
	/// </summary>
	[PXHidden]
	[PXProjection(typeof(SelectFrom<InventoryItem>
		.LeftJoin<INItemSite>.On<INItemSite.inventoryID.IsEqual<InventoryItem.inventoryID>>
		.LeftJoin<INSite>.On<INSite.siteID.IsEqual<INItemSite.siteID>>
		.LeftJoin<InventoryItemCurySettings>.On<InventoryItemCurySettings.inventoryID.IsEqual<InventoryItem.inventoryID>
			.And<InventoryItemCurySettings.curyID.IsEqual<INSite.baseCuryID>>>
		.LeftJoin<POVendorInventory>.On<InventoryItem.inventoryID.IsEqual<POVendorInventory.inventoryID>
			.And<InventoryItemCurySettings.preferredVendorID.IsEqual<POVendorInventory.vendorID>>
			.And<InventoryItemCurySettings.preferredVendorLocationID.IsEqual<POVendorInventory.vendorLocationID>>
			.And<Where<InventoryItem.defaultSubItemID.IfNullThen<int0>.IsEqual<POVendorInventory.subItemID.IfNullThen<int0>>.
				Or<Not<FeatureInstalled<FeaturesSet.subItem>>>>>>
		.LeftJoin<INSiteStatusByCostCenter>.On<INItemSite.inventoryID.IsEqual<INSiteStatusByCostCenter.inventoryID>
                        .And<INItemSite.siteID.IsEqual<INSiteStatusByCostCenter.siteID>>
						.And<INSiteStatusByCostCenter.costCenterID.IsEqual<CostCenter.freeStock>>>))]
	public class MRPINItemSiteProjection : PXBqlTable, IBqlTable
	{
		#region InventoryID
		/// <inheritdoc cref="InventoryItem.InventoryID"/>
		[PXDBInt(IsKey = true, BqlField = typeof(InventoryItem.inventoryID))]
		public virtual int? InventoryID { get; set; }
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }
		#endregion
		#region InventoryCD
		/// <inheritdoc cref="InventoryItem.InventoryCD"/>
		[InventoryRaw(BqlField = typeof(InventoryItem.inventoryCD))]
		public virtual String InventoryCD { get; set; }
		public abstract class inventoryCD : BqlString.Field<inventoryCD> { }
		#endregion
		#region SiteID
		/// <inheritdoc cref="INItemSite.SiteID"/>
		[PXDBInt(IsKey = true, BqlField = typeof(INItemSite.siteID))]
		public virtual int? SiteID { get; set; }
		public abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID> { }
		#endregion
		#region ReplenishmentSource
		/// <inheritdoc cref="INItemSite.ReplenishmentSource"/>
		[PXDBString(BqlField = typeof(INItemSite.replenishmentSource))]
		public virtual string ReplenishmentSource { get; set; }
		public abstract class replenishmentSource : PX.Data.BQL.BqlString.Field<replenishmentSource> { }
		#endregion
		#region SiteAMMFGLeadTime
		/// <inheritdoc cref="INItemSiteExt.AMMFGLeadTime"/>
		[PXDBInt(BqlField = typeof(INItemSiteExt.aMMFGLeadTime))]
		public virtual Int32? SiteAMMFGLeadTime { get; set; }
		public abstract class siteAMMFGLeadTime : PX.Data.BQL.BqlInt.Field<siteAMMFGLeadTime> { }
		#endregion
		#region AMTransferLeadTime
		/// <inheritdoc cref="INItemSiteExt.AMTransferLeadTime"/>
		[PXDBInt(BqlField = typeof(INItemSiteExt.aMTransferLeadTime))]
		public virtual Int32? AMTransferLeadTime { get; set; }
		public abstract class aMTransferLeadTime : PX.Data.BQL.BqlInt.Field<aMTransferLeadTime> { }
		#endregion
		#region VendorVLeadTime
		/// <inheritdoc cref="Location.VLeadTime"/>
		[PXShort]
		[PXUIField(DisplayName = "Vendor Lead Time (Days)", Enabled = false)]
		[PXDBScalar(typeof(Search<PX.Objects.CR.Standalone.Location.vLeadTime,
			Where<PX.Objects.CR.Standalone.Location.bAccountID, Equal<POVendorInventory.vendorID>,
				And<PX.Objects.CR.Standalone.Location.locationID, Equal<POVendorInventory.vendorLocationID>>>>))]
		public virtual short? VendorVLeadTime { get; set; }
		public abstract class vendorVLeadTime : PX.Data.BQL.BqlShort.Field<vendorVLeadTime> { }
		#endregion
		#region AddLeadTimeDays
		/// <inheritdoc cref="POVendorInventory.AddLeadTimeDays"/>
		[PXDBShort(BqlField = typeof(POVendorInventory.addLeadTimeDays))]
		public virtual short? AddLeadTimeDays { get; set; }
		public abstract class addLeadTimeDays : PX.Data.BQL.BqlShort.Field<addLeadTimeDays> { }
		#endregion
		#region StkItem
		/// <inheritdoc cref="InventoryItem.StkItem"/>
		[PXDBBool(BqlField = typeof(InventoryItem.stkItem))]
		public virtual bool? StkItem { get; set; }
		public abstract class stkItem : BqlBool.Field<stkItem> { }
		#endregion
		#region QtyOnHand
		/// <inheritdoc cref="INSiteStatusByCostCenter.QtyOnHand"/>
		[PXDBQuantity(BqlField = typeof(INSiteStatusByCostCenter.qtyOnHand))]
		public virtual decimal? QtyOnHand { get; set; }
		public abstract class qtyOnHand : Data.BQL.BqlDecimal.Field<qtyOnHand> { }
		#endregion
		#region SubItemID
		/// <inheritdoc cref="INSiteStatusByCostCenter.SubItemID"/>
		[SubItem(BqlField = typeof(INSiteStatusByCostCenter.subItemID))]
		public virtual int? SubItemID { get; set; }
		public abstract class subItemID : Data.BQL.BqlInt.Field<subItemID> { }
		#endregion
	}
}
