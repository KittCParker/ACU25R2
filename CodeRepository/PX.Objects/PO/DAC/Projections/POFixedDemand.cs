using System;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.CM;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.IN;

namespace PX.Objects.PO
{
	/// <summary>
	/// Specialized version of the Projection Attribute. Defines Projection as <br/>
	/// a select of INItemPlan Join INPlanType Join InventoryItem Join INUnit Left Join INItemSite <br/>
	/// filtered by InventoryItem.workgroupID and InventoryItem.productManagerID according to the values <br/>
	/// in the POCreateFilter: <br/>
	/// 1. POCreateFilter.ownerID is null or  POCreateFilter.ownerID = InventoryItem.productManagerID <br/>
	/// 2. POCreateFilter.workGroupID is null or  POCreateFilter.workGroupID = InventoryItem.productWorkgroupID <br/>
	/// 3. POCreateFilter.myWorkGroup = false or  InventoryItem.productWorkgroupID =InMember{POCreateFilter.currentOwnerID} <br/>
	/// 4. InventoryItem.productWorkgroupID is null or  InventoryItem.productWorkgroupID =Owened{POCreateFilter.currentOwnerID}<br/>
	/// </summary>
	public class POCreateProjectionAttribute : TM.OwnedFilter.ProjectionAttribute
	{
		public POCreateProjectionAttribute() : base(
			typeof(POCreate.POCreateFilter),
			typeof(
				SelectFrom<INItemPlan>.
				InnerJoin<INPlanType>.On<INItemPlan.FK.PlanType>.
				InnerJoin<InventoryItem>.On<INItemPlan.FK.InventoryItem>.
				InnerJoin<INSite>.On<INItemPlan.FK.Site>.
				InnerJoin<INUnit>.On<
					INUnit.inventoryID.IsEqual<InventoryItem.inventoryID>.
					And<INUnit.fromUnit.IsEqual<InventoryItem.purchaseUnit>>.
					And<INUnit.toUnit.IsEqual<InventoryItem.baseUnit>>>.
				LeftJoin<IN.S.INItemSite>.On<
					IN.S.INItemSite.inventoryID.IsEqual<INItemPlan.inventoryID>.
					And<IN.S.INItemSite.siteID.IsEqual<INItemPlan.siteID>>>.
				LeftJoin<INItemClass>.On<InventoryItem.FK.ItemClass>.
				Where<
					INItemPlan.hold.IsEqual<False>.
					And<INItemPlan.fixedSource.IsEqual<INReplenishmentSource.purchased>>.
					And<INPlanType.isFixed.IsEqual<True>>.
					And<INPlanType.isDemand.IsEqual<True>>>),
			typeof(INItemSite.productWorkgroupID),
			typeof(INItemSite.productManagerID))
		{ }
	}

	/// <inheritdoc/>
	[POCreateProjection]
	[PXCacheName("PO Fixed Demand")]
	public class POFixedDemand : INItemPlan
	{
		#region Selected
		public new abstract class selected : BqlBool.Field<selected> { }
		#endregion
		#region InventoryID
		public new abstract class inventoryID : BqlInt.Field<inventoryID> { }
		#endregion
		#region SiteID
		public new abstract class siteID : BqlInt.Field<siteID> { }
		#endregion
		#region RequestedDate
		/// <inheritdoc cref="INItemPlan.PlanDate"/>
		[PXDBDate(BqlField = typeof(INItemPlan.planDate))]
		[PXUIField(DisplayName = "Requested On")]
		public virtual DateTime? RequestedDate { get; set; }
		public new abstract class requestedDate : BqlDateTime.Field<requestedDate> { }
		#endregion
		#region PlanDate
		public new abstract class planDate : BqlDateTime.Field<planDate> { }
		#endregion
		#region PlanID
		public new abstract class planID : BqlLong.Field<planID> { }
		#endregion
		#region FixedSource
		public new abstract class fixedSource : BqlString.Field<fixedSource> { }
		#endregion
		#region PlanType
		/// <inheritdoc/>
		[PXDBString(2, IsFixed = true)]
		[PXDefault]
		[PXSelector(typeof(Search<INPlanType.planType>), CacheGlobal = true, DescriptionField = typeof(INPlanType.localizedDescr))]
		public override string PlanType { get; set; }
		public new abstract class planType : BqlString.Field<planType> { }
		#endregion
		#region PlanDescr
		/// <inheritdoc cref="INPlanType.Descr"/>
		[PXDBString(60, IsUnicode = true, BqlField = typeof(INPlanType.descr))]
		public virtual string PlanDescr { get; set; }
		public abstract class planDescr : BqlString.Field<planDescr> { }
		#endregion
		#region LocalizedPlanDescr
		/// <inheritdoc cref="INPlanType.LocalizedDescr"/>
		[PXString(60, IsUnicode = true)]
		[INPlanType.LocalizedField(typeof(planDescr))]
		[PXUIField(DisplayName = Messages.PlanTypeDescr)]
		public virtual string LocalizedPlanDescr { get; set; }
		public abstract class localizedPlanDescr : BqlString.Field<localizedPlanDescr> { }
		#endregion
		#region SubItemID
		public new abstract class subItemID : BqlInt.Field<subItemID> { }
		#endregion
		#region LocationID
		public new abstract class locationID : BqlInt.Field<locationID> { }
		#endregion
		#region LotSerialNbr
		public new abstract class lotSerialNbr : BqlString.Field<lotSerialNbr> { }
		#endregion
		#region SourceSiteID
		/// <inheritdoc cref="INItemPlan.SourceSiteID"/>
		[Site(DisplayName = "Demand Warehouse", DescriptionField = typeof(INSite.descr), BqlField = typeof(INItemPlan.sourceSiteID))]
		[PXFormula(typeof(Default<fixedSource>))]
		[PXDefault(typeof(
			SearchFor<INItemSiteSettings.replenishmentSourceSiteID>.
			Where<
				INItemSiteSettings.inventoryID.IsEqual<inventoryID.FromCurrent>.
				And<INItemSiteSettings.siteID.IsEqual<siteID.FromCurrent>>.
				And<fixedSource.IsIn<INReplenishmentSource.transfer, INReplenishmentSource.purchased>>>),
			PersistingCheck = PXPersistingCheck.Nothing)]
		public override int? SourceSiteID { get; set; }
		public new abstract class sourceSiteID : BqlInt.Field<sourceSiteID> { }
		#endregion
		#region SourceSiteDescr
		/// <inheritdoc cref="INSite.Descr"/>
		[PXString(60, IsUnicode = true)]
		[PXFormula(typeof(INSite.descr.FromSelectorOf<sourceSiteID>))]
		[PXUIField(DisplayName = "Demand Warehouse Description", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string SourceSiteDescr { get; set; }
		public abstract class sourceSiteDescr : BqlString.Field<sourceSiteDescr> { }
		#endregion
		#region POSiteID
		/// <inheritdoc cref="INItemPlan.SiteID"/>
		[PXDBInt(BqlField = typeof(INItemPlan.siteID))]
		[PXUIField(DisplayName = "Warehouse", Visibility = PXUIVisibility.Visible, FieldClass = SiteAttribute.DimensionName)]
		[PXDimensionSelector(SiteAttribute.DimensionName,
			typeof(SearchFor<INSite.siteID>.Where<MatchUserFor<INSite>>),
			typeof(INSite.siteCD), DescriptionField = typeof(INSite.descr), CacheGlobal = true)]
		[PXRestrictor(typeof(Where<INSite.active, Equal<True>>), IN.Messages.InactiveWarehouse, typeof(INSite.siteCD))]
		[PXRestrictor(typeof(Where<INSite.siteID, NotEqual<SiteAttribute.transitSiteID>>), IN.Messages.TransitSiteIsNotAvailable)]
		public virtual int? POSiteID { get; set; }
		public abstract class pOSiteID : BqlInt.Field<pOSiteID> { }
		#endregion
		#region VendorID
		/// <inheritdoc cref="BAccount.BAccountID"/>
		[Vendor(typeof(
			Search2<BAccountR.bAccountID,
			LeftJoin<GL.BranchAlias, On<
				BAccountR.isBranch.IsEqual<True>.
				And<GL.BranchAlias.bAccountID.IsEqual<BAccountR.bAccountID>>>>,
			Where<Vendor.type.IsNotEqual<BAccountType.employeeType>>>))]
		[PXRestrictor(typeof(Where<
			Vendor.vStatus.IsNull.Or<Vendor.vStatus.IsIn<VendorStatus.active, VendorStatus.oneTime, VendorStatus.holdPayments>>>),
			AP.Messages.VendorIsInStatus, typeof(Vendor.vStatus))]
		public override int? VendorID { get; set; }
		public new abstract class vendorID : BqlInt.Field<vendorID> { }
		#endregion
		#region VendorLocationID
		/// <inheritdoc cref="Location.LocationID"/>
		[LocationID(typeof(Where<Location.bAccountID.IsEqual<vendorID.FromCurrent>>), DescriptionField = typeof(Location.descr), Visibility = PXUIVisibility.SelectorVisible)]
		[PXFormula(typeof(Default<vendorID>))]
		public override int? VendorLocationID { get; set; }
		public new abstract class vendorLocationID : BqlInt.Field<vendorLocationID> { }
		#endregion
		#region PriceRecordID
		/// <inheritdoc cref="POVendorInventory.RecordID"/>
		[PXInt, PXDBScalar(typeof(priceRecordID.SearchBy<INItemPlan.vendorID, INItemPlan.vendorLocationID, INItemPlan.inventoryID, INItemPlan.subItemID>))]
		[PXDefault(typeof(priceRecordID.SearchBy<vendorID.FromCurrent, vendorLocationID.FromCurrent, inventoryID.FromCurrent, subItemID.FromCurrent>), PersistingCheck = PXPersistingCheck.Nothing)]
		[PXFormula(typeof(Default<vendorLocationID>))]
		public virtual int? PriceRecordID { get; set; }
		public abstract class priceRecordID : BqlInt.Field<priceRecordID>
		{
			public class SearchBy<TVendorID, TVendorLocationID, TInventoryID, TSubItemID> :
				SelectFrom<POVendorInventory>.
				InnerJoin<BAccountR>.On<BAccountR.bAccountID.IsEqual<POVendorInventory.vendorID>>.
				InnerJoin<InventoryItem>.On<POVendorInventory.FK.InventoryItem>.
				Where<
					POVendorInventory.vendorID.IsEqual<TVendorID>.
					And<POVendorInventory.inventoryID.IsEqual<TInventoryID>>.
					And<POVendorInventory.active.IsEqual<True>>.
					And<
						POVendorInventory.vendorLocationID.IsEqual<TVendorLocationID>.
						Or<POVendorInventory.vendorLocationID.IsNull>>.
					And<
						POVendorInventory.subItemID.IsEqual<TSubItemID>.
						Or<POVendorInventory.subItemID.IsEqual<InventoryItem.defaultSubItemID>>>>.
				OrderBy<
					Desc<TestIf<POVendorInventory.vendorLocationID.IsEqual<TVendorLocationID>>>,
					Desc<TestIf<POVendorInventory.subItemID.IsEqual<TSubItemID>>>>.
				SearchFor<POVendorInventory.recordID>
				where TVendorID : IBqlOperand, IImplement<IBqlInt>
				where TVendorLocationID : IBqlOperand, IImplement<IBqlInt>
				where TInventoryID : IBqlOperand, IImplement<IBqlInt>
				where TSubItemID : IBqlOperand, IImplement<IBqlInt>
			{ }
		}
		#endregion
		#region SupplyPlanID
		public new abstract class supplyPlanID : BqlLong.Field<supplyPlanID> { }
		#endregion
		#region PlanQty
		[PXDBQuantity]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Requested Qty.")]
		public override decimal? PlanQty { get; set; }
		public new abstract class planQty : BqlDecimal.Field<planQty> { }
		#endregion
		#region DemandUOM
		/// <inheritdoc cref="INUnit.FromUnit"/>
		[PXDBString(BqlField = typeof(INUnit.fromUnit))]
		[PXUIField(DisplayName = "UOM")]
		public virtual string DemandUOM { get; set; }
		public abstract class demandUOM : BqlString.Field<demandUOM> { }
		#endregion
		#region UnitMultDiv
		/// <inheritdoc cref="INUnit.UnitMultDiv"/>
		[PXDBString(1, IsFixed = true, BqlField = typeof(INUnit.unitMultDiv))]
		public virtual string UnitMultDiv { get; set; }
		public abstract class unitMultDiv : BqlString.Field<unitMultDiv> { }
		#endregion
		#region UnitRate
		/// <inheritdoc cref="INUnit.UnitRate"/>
		[PXDBDecimal(6, BqlField = typeof(INUnit.unitRate))]
		public virtual decimal? UnitRate { get; set; }
		public abstract class unitRate : BqlDecimal.Field<unitRate> { }
		#endregion
		#region PlanUnitQty
		[PXQuantity, PXDBCalced(typeof(
			INItemPlan.planQty.Multiply<INUnit.unitRate>.When<INUnit.unitMultDiv.IsEqual<MultDiv.divide>>.
			Else<INItemPlan.planQty.Divide<INUnit.unitRate>>),
			typeof(decimal))]
		public virtual decimal? PlanUnitQty { get; set; }
		public abstract class planUnitQty : BqlDecimal.Field<planUnitQty> { }
		#endregion
		#region OrderQty
		[PXQuantity]
		[PXUIField(DisplayName = "Quantity")]
		public virtual decimal? OrderQty
		{
			[PXDependsOnFields(typeof(planUnitQty))]
			get => _OrderQty ?? PlanUnitQty;
			set => _OrderQty = value;
		}
		protected decimal? _OrderQty;
		public abstract class orderQty : BqlDecimal.Field<orderQty> { }
		#endregion
		#region NoteID
		[PXNote(BqlTable = typeof(IN.S.INItemSite))]
		public virtual Guid? NoteID { get; set; }
		public abstract class noteID : BqlGuid.Field<noteID> { }
		#endregion
		#region RefNoteID
		/// <inheritdoc/>
		[PXRefNote]
		[PXUIField(DisplayName = "Reference Nbr.")]
		public override Guid? RefNoteID { get; set; }
		public new abstract class refNoteID : BqlGuid.Field<refNoteID> { }
		#endregion
		#region Hold
		public new abstract class hold : BqlBool.Field<hold> { }
		#endregion
		#region AddLeadTimeDays
		[PXShort]
		[PXUIField(DisplayName = "Add. Lead Time (Days)")]
		public virtual short? AddLeadTimeDays { get; set; }
		public abstract class addLeadTimeDays : BqlShort.Field<addLeadTimeDays> { }
		#endregion
		#region EffPrice
		[PXPriceCost]
		[PXUIField(DisplayName = "Vendor Price", Enabled = false)]
		public virtual decimal? EffPrice { get; set; }
		public abstract class effPrice : BqlDecimal.Field<effPrice> { }
		#endregion
		#region ExtWeight
		[PXDecimal(6)]
		[PXFormula(typeof(planQty.Multiply<InventoryItem.baseWeight.FromSelectorOf<inventoryID>>))]
		[PXUIField(DisplayName = "Weight")]
		public virtual decimal? ExtWeight { get; set; }
		public abstract class extWeight : BqlDecimal.Field<extWeight> { }
		#endregion
		#region ExtVolume
		[PXDecimal(6)]
		[PXFormula(typeof(planQty.Multiply<InventoryItem.baseVolume.FromSelectorOf<inventoryID>>))]
		[PXUIField(DisplayName = "Volume")]
		public virtual decimal? ExtVolume { get; set; }
		public abstract class extVolume : BqlDecimal.Field<extVolume> { }
		#endregion
		#region ExtCost
		[PXDecimal(typeof(SearchFor<Currency.decimalPlaces>.Where<Currency.curyID.IsEqual<Vendor.curyID.FromSelectorOf<POCreate.POCreateFilter.vendorID.FromCurrent>>>))]
		[PXFormula(typeof(orderQty.Multiply<effPrice>))]
		[PXUIField(DisplayName = "Extended Amt.", Enabled = false)]
		public virtual decimal? ExtCost { get; set; }
		public abstract class extCost : BqlDecimal.Field<extCost> { }
		#endregion
		#region DemandProjectID
		/// <inheritdoc cref="PM.PMProject.ProjectID"/>
		[PXInt]
		public virtual int? DemandProjectID { get; set; }
		public abstract class demandProjectID : BqlInt.Field<demandProjectID> { }
		#endregion
		#region ItemClassCD
		/// <inheritdoc cref="INItemClass.ItemClassCD"/>
		[PXDBString(30, IsUnicode = true, InputMask = "", BqlField = typeof(INItemClass.itemClassCD))]
		[PXDimensionSelector(INItemClass.Dimension, typeof(
			SearchFor<INItemClass.itemClassCD>.
			Where<
				INItemClass.stkItem.IsEqual<False>.
				Or<
					INItemClass.stkItem.IsEqual<True>.
					And<FeatureInstalled<FeaturesSet.distributionModule>>>>),
			DescriptionField = typeof(INItemClass.descr))]
		[PXUIField(DisplayName = "Class ID", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string ItemClassCD { get; set; }
		public abstract class itemClassCD : BqlString.Field<itemClassCD> { }
		#endregion
		#region CuryID
		/// <inheritdoc cref="CM.Currency.CuryID"/>
		[PXString(5, IsUnicode = true, InputMask = ">LLLLL")]
		[PXFormula(typeof(Default<POFixedDemand.vendorID>))]
		[PXUnboundDefault(typeof(Vendor.curyID.FromSelectorOf<POFixedDemand.vendorID>))]
		[PXSelector(typeof(Currency.curyID))]
		[PXUIField(DisplayName = "Currency", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string CuryID { get; set; }
		public abstract class curyID : BqlString.Field<curyID> { }
		#endregion
		#region SorterString
		/// <summary>
		/// Defines the order in which demands are processed upon Purchase Order creation.
		/// </summary>
		[PXString(IsUnicode = true)]
		public string SorterString { get; set; } = string.Empty;
		public abstract class sorterString : BqlString.Field<sorterString> { }
		#endregion
	}
}
