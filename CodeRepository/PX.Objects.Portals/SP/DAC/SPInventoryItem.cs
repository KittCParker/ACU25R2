using System;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.EP;
using PX.Objects.AR;
using PX.Objects.CM;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.SM;

namespace PX.Objects.Portals.SP.DAC;

[PXHidden]
[PXProjection(typeof(
	SelectFrom<InventoryItem>
		.LeftJoin<SPCardPrice>
			.On<SPCardPrice.inventoryID.IsEqual<InventoryItem.inventoryID>>
		.LeftJoin<ARSalesPrice>
			.On<ARSalesPrice.recordID.IsEqual<SPCardPrice.recordID>>	
		.LeftJoin<SPUnitFromBase>
			.On<SPUnitFromBase.inventoryID.IsEqual<InventoryItem.inventoryID>
				.And<SPUnitFromBase.fromUnit.IsEqual<ARSalesPrice.uOM>>
				.And<SPUnitFromBase.toUnit.IsEqual<InventoryItem.baseUnit>>>
		.LeftJoin<InventoryItemCurySettings>
			.On<InventoryItemCurySettings.inventoryID.IsEqual<InventoryItem.inventoryID>
			.And<InventoryItemCurySettings.curyID.IsEqual<SPCardPrice.baseCuryID>>>
		.LeftJoin<CurrencyList>
			.On<CurrencyList.curyID.IsEqual<SPCardPrice.customerCuryID>>
		.LeftJoin<InventoryAvailability>
			.On<InventoryAvailability.inventoryID.IsEqual<InventoryItem.inventoryID>>
		.LeftJoin<INSiteStatus>
			.On<INSiteStatus.inventoryID.IsEqual<InventoryItem.inventoryID>
				.And<INSiteStatus.siteID.IsEqual<SPCardPrice.siteID>>>
		.LeftJoin<INSite>
			.On<INSite.siteID.IsEqual<INSiteStatus.siteID>>
		.LeftJoin<UploadFileWithData>
			.On<UploadFileWithData.noteID.IsEqual<InventoryItem.noteID>
				.And<UploadFileWithData.name.EndsWith<InventoryItem.imageUrl>>>
		.Where<InventoryItem.itemStatus.IsEqual<InventoryItemStatus.active>>), Persistent = false)]
public class SPInventoryItem : PXBqlTable, IBqlTable
{
	#region InventoryID
	public abstract class inventoryID : BqlInt.Field<inventoryID> { }
	[PXDBInt(BqlField = typeof(InventoryItem.inventoryID), IsKey = true)]
	[PXDefault]
	[PXUIField(DisplayName = "Inventory ID", Enabled = false)]
	public virtual int? InventoryID { get; set; }
	#endregion

	#region InventoryCD
	[PXDefault]
	[PXDBString(BqlField = typeof(InventoryItem.inventoryCD))]
	[PXUIField(DisplayName = "Inventory ID", Enabled = false)]
	[PXFieldDescription]
	public virtual String? InventoryCD { get; set; }
	public abstract class inventoryCD : BqlString.Field<inventoryCD> { }
	#endregion

	#region Category
	/// <remarks>
	/// This artificial field will not contain valid data as there is a "many-to-many" relationship between invenoty items and categories.
	/// But it is required for the quick filter to be present.
	/// </remarks>
	[PXInt]
	[PXUIField(DisplayName = "Category", Enabled = false)]
	[PXIntList]
	[PXDefault(typeof(Search<INItemCategory.categoryID,
		Where<INItemCategory.inventoryID, Equal<Current<inventoryID>>>>),
		PersistingCheck = PXPersistingCheck.Nothing)]
	public virtual int? CategoryID { get; set; }
	public abstract class categoryID : BqlInt.Field<categoryID> { }
	#endregion

	#region CartRecordID
	public abstract class cartRecordID : BqlInt.Field<cartRecordID> { }
	[PXDBInt(BqlField = typeof(SPCardPrice.cartRecordID))]
	public virtual Int32? CartRecordID { get; set; }
	#endregion
	
	#region Descr
	[PXDBLocalizableString(255, IsUnicode = true, BqlField = typeof(InventoryItem.descr), IsProjection = true)]
	[PXUIField(DisplayName = "Description", Enabled = false)]
	public virtual String? Descr { get; set; }
	public abstract class descr : BqlString.Field<descr> { }
	#endregion

	#region Body
	[PXDBLocalizableString(IsUnicode = true, BqlField = typeof(InventoryItem.body), IsProjection = true)]
	[PXUIField(DisplayName = "Body", Enabled = false)]
	public virtual String? Body { get; set; }
	public abstract class body : BqlString.Field<body> { }
	#endregion

	#region ImageUrl
	[PXDBString(255, BqlField = typeof(InventoryItem.imageUrl))]
	[PXUIField(DisplayName = "Image", Enabled = false)]
	public virtual String? ImageUrl { get; set; }
	public abstract class imageUrl : BqlString.Field<imageUrl> { }
	#endregion

	#region BasePrice
	[PXDBPriceCost(BqlField = typeof(InventoryItemCurySettings.basePrice))]
	[PXDefault(TypeCode.Decimal, "0.0")]
	[CurySymbol]
	[PXUIField(DisplayName = "Default Price", Visibility = PXUIVisibility.SelectorVisible)]
	public virtual Decimal? BasePrice { get; set; }
	public abstract class basePrice : BqlDecimal.Field<basePrice> { }
	#endregion

	#region Currency
	[PXDBString(BqlField = typeof(InventoryItemCurySettings.curyID))]
	[PXUIField(DisplayName = "Currency", Enabled = true)]
	[PXSelector(typeof(Search<CurrencyList.curyID>))]
	public virtual String? CuryID { get; set; }
	public abstract class curyID : BqlString.Field<curyID> { }
	#endregion

	#region CurySymbol
	[PXDBString(BqlField = typeof(CurrencyList.curySymbol))]
	[PXUIField(DisplayName = "Currency Symbol", Enabled = false)]
	public virtual String? CurySymbol { get; set; }
	public abstract class curySymbol : BqlString.Field<curySymbol> { }
	#endregion

	#region ItemStatus
	[PXDBString(BqlField = typeof(InventoryItem.itemStatus))]
	[PXUIField(DisplayName = "Item Status", Enabled = false)]
	public virtual String ItemStatus { get; set; }
	public abstract class itemStatus : BqlString.Field<itemStatus> { }
	#endregion

	#region DecimalSalesUnit
	[PXDBBool(BqlField = typeof(InventoryItem.decimalSalesUnit))]
	[PXUIField(DisplayName = "", Visible = false)]
	public virtual bool? DecimalSalesUnit { get; set; }
	public abstract class decimalSalesUnit : BqlBool.Field<decimalSalesUnit> { }
	#endregion

	#region WeightItem
	/// <summary>
	/// When set to <c>true</c>, indicates that this item is a Weight Item.
	/// </summary>
	[PXDBBool(BqlField = typeof(InventoryItem.weightItem))]
	[PXUIField(DisplayName = "", Visible = false)]
	public virtual Boolean? WeightItem { get; set; }
	public abstract class weightItem : BqlBool.Field<weightItem> { }
	#endregion

	#region Qty
	[SPQuantity(typeof(weightItem))]
	[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
	[PXUIField(DisplayName = "Qty.")]
	[PXDBCalced(typeof(IsNull<SPCardPrice.cardQty, decimal1>), typeof(decimal))]
	public virtual Decimal? Qty { get; set; }

	public abstract class qty : BqlDecimal.Field<qty> { }
	#endregion

	#region LineTotal
	[PXBaseCury()]
	[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
	[PXUIField(DisplayName = "Line Total")]
	[PXDBCalced(typeof(Mult<qty, curyUnitPrice>), typeof(decimal))]
	public virtual Decimal? LineTotal { get; set; }

	public abstract class lineTotal : BqlDecimal.Field<lineTotal> { }
	#endregion

	#region IAStatus
	[PXString(30)]
	[PXUIField(DisplayName = "Availability", Enabled = false, Visibility = PXUIVisibility.Visible)]
	public virtual String? IAStatus { get; set; }
	public abstract class iAStatus : BqlString.Field<iAStatus> { }
	#endregion

	#region UOM
	[INUnit(typeof(inventoryID), DisplayName = "Unit", BqlField = typeof(SPCardPrice.uOM))]
	public virtual String? UOM { get; set; }
	public abstract class uOM : BqlString.Field<uOM> { }

	[PXString]
	[PXStringList]
	[PXUIField(DisplayName = "Unit")]
	public virtual String? UOMList { get; set; }

	public abstract class uOMList : BqlString.Field<uOMList> { }
	#endregion

	#region StkItem
	[PXDBBool(BqlField = typeof(InventoryItem.stkItem))]
	[PXUIField(DisplayName = "Stock Item")]
	public virtual Boolean? StkItem { get; set; }
	public abstract class stkItem : BqlBool.Field<stkItem> { }
	#endregion
	
	#region CuryUnitPrice
	[PXBaseCury()]
	[PXUIField(DisplayName = "Price", Visibility = PXUIVisibility.SelectorVisible, Enabled = false)]
	[PXDBCalced(typeof(
		PX.Data.Round<
		//Same UOM
		ARSalesPrice.salesPrice
			.When<ARSalesPrice.uOM.IsEqual<SPCardPrice.uOM>>
		//Base UOM
		.Else<ARSalesPrice.salesPrice.Divide<SPCardPrice.cardToBaseUnitRate>>
			.When<ARSalesPrice.uOM.IsEqual<InventoryItem.baseUnit>>
		//Sles UOM 
		.Else<ARSalesPrice.salesPrice
			.Multiply<SPUnitFromBase.unitRate>
			.Divide<SPCardPrice.cardToBaseUnitRate>>
			.When<ARSalesPrice.recordID.IsNotNull>
		.Else<InventoryItemCurySettings.basePrice.Divide<SPCardPrice.cardToBaseUnitRate>>
		.Multiply<
			//Same CuryID
			decimal1.
				When<ARSalesPrice.curyID.IsEqual<SPCardPrice.customerCuryID>>
				.Else<SPCardPrice.curyRate>
			>, CurrentValue<CurrencyInfo.curyPrecision>>
			), typeof(Decimal))]
	[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
	public virtual Decimal? CuryUnitPrice { get; set; }
	[CuryText(typeof(SPCardPrice.customerCuryID))]
	public abstract class curyUnitPrice : BqlDecimal.Field<curyUnitPrice> { }
	#endregion
	
	#region BaseQtyAvail
	[PXDBQuantity(BqlField = typeof(InventoryAvailability.qtyAvail))]
	[PXDefault(TypeCode.Decimal, "0.0")]
	[PXUIField(DisplayName = "Qty. Available", Visibility = PXUIVisibility.Visible)]
	public virtual Decimal? BaseQtyAvail { get; set; }
	public abstract class baseQtyAvail : BqlDecimal.Field<baseQtyAvail> { }
	#endregion
	
	#region QtyAvail
	[PXQuantity]
	[PXDefault(TypeCode.Decimal, "0.0")]
	[PXUIField(DisplayName = "Qty. Available", Visibility = PXUIVisibility.Visible)]
	[PXDBCalced(typeof(
		PX.Data.Round<
			IIf<Where<SPCardPrice.uOM.IsEqual<InventoryItem.baseUnit>>, 
				InventoryAvailability.qtyAvail,
				Mult<InventoryAvailability.qtyAvail,SPCardPrice.cardToBaseUnitRate>>,
		CurrentValue<CommonSetup.decPlQty>>	), typeof(decimal))]
	public virtual Decimal? QtyAvail { get; set; }
	public abstract class qtyAvail : BqlDecimal.Field<qtyAvail> { }
	#endregion
	
	#region SiteCD
	[PXDefault]
	[PXDBString(BqlField = typeof(INSite.siteCD))]
	[PXUIField(DisplayName = "Warehouse", Enabled = false)]
	public virtual String? siteCD { get; set; }
	public abstract class SiteCD : BqlString.Field<SiteCD> { }
	#endregion
	
	#region SiteId
	[PXDBInt(BqlField = typeof(SPCardPrice.siteID))]
	[SPVisibleWarehouseSelector(ValidateValue = true)]
	[PXUIVisible(typeof(FeatureInstalled<FeaturesSet.warehouse>))]
	[PXUIField(DisplayName = "Warehouse", Visible = false)]
	public virtual Int32? SiteId { get; set; }
	public abstract class siteId : BqlInt.Field<siteId> { }

	/// <summary>
	/// List of available warehouses
	/// </summary>
	[PXInt]
	[PXIntList]
	[PXUIField(DisplayName = "Warehouse")]
	public virtual int? SiteIdList { get; set; }

	public abstract class siteIdList : BqlString.Field<siteIdList> { }
	#endregion

	#region SiteBaseQtyAvail
	[PXDBQuantity(BqlField = typeof(INSiteStatus.qtyAvail))]
	[PXDefault(typeof(Search<INSiteStatus.qtyAvail, 
		Where<INSiteStatus.inventoryID, Equal<Current<inventoryID>>,
		And<INSiteStatus.siteID, Equal<Current<siteId>>>>>), PersistingCheck = PXPersistingCheck.Nothing)]
	public virtual Decimal? SiteBaseQtyAvail { get; set; }
	public abstract class siteBaseQtyAvail : BqlDecimal.Field<siteBaseQtyAvail> { }
	#endregion
	
	#region SiteQtyAvail
	[PXUIField(DisplayName = "In Stock", Enabled = false)]
	[SPQuantity(typeof(weightItem))]
	[PXDBCalced(typeof(PX.Data.Round<
		IIf<Where<SPCardPrice.uOM.IsEqual<InventoryItem.baseUnit>>, 
			INSiteStatus.qtyAvail,
			Mult<INSiteStatus.qtyAvail,SPCardPrice.cardToBaseUnitRate>>,
		CurrentValue<CommonSetup.decPlQty>>), typeof(decimal))]
	public virtual Decimal? SiteQtyAvail { get; set; }
	public abstract class siteQtyAvail : BqlDecimal.Field<siteQtyAvail> { }
	#endregion
	#region CardUOM
	public abstract class cardUOM : BqlString.Field<cardUOM> { }
	[PXDBString(BqlTable = typeof(SPCardPrice))]
	public virtual string? CardUOM { get; set; }
	#endregion
	
	#region CardQty
	[PXDBQuantity(BqlTable = typeof(SPCardPrice))]
	public virtual Decimal? CardQty { get; set; }
	public abstract class cardQty : BqlDecimal.Field<cardQty> { }
	#endregion
	
	#region BaseCardQty
	[PXDBQuantity(BqlTable = typeof(SPCardPrice))]
	public virtual Decimal? BaseCardQty { get; set; }
	public abstract class baseCardQty : BqlDecimal.Field<baseCardQty> { }
	#endregion

	//Discount

	#region BaseDiscountAmt
	[PXDecimal(6)]
	[PXUIField(DisplayName = "Discount Amt", Enabled = false)]
	public decimal? BaseDiscountAmt { get; set; }
	public abstract class baseDiscountAmt : BqlDecimal.Field<baseDiscountAmt> { }
	#endregion

	#region BaseDiscountPct
	[PXDecimal(6)]
	[PXUIField(DisplayName = "Discount Pct,%", Enabled = false)]
	public decimal? BaseDiscountPct { get; set; }
	public abstract class baseDiscountPct : BqlDecimal.Field<baseDiscountPct> { }
	#endregion

	#region Subtotal
	[PXString]
	[PXUIField(DisplayName = "Discount", Enabled = false)]
	public virtual String? Discount { get; set; }
	public abstract class discount : BqlString.Field<discount> { }
	#endregion

	#region BaseDiscountID
	[PXString(10, IsUnicode = true)]
	public virtual String BaseDiscountID { get; set; }
	public abstract class baseDiscountID : BqlDecimal.Field<baseDiscountID> { }
	#endregion

	#region BaseDiscountSeq
	[PXString(10, IsUnicode = true)]
	public virtual String BaseDiscountSeq { get; set; }
	public abstract class baseDiscountSeq : BqlDecimal.Field<baseDiscountSeq> { }
	#endregion

	#region CuryInfoID
	[PXLong()]
	public virtual Int64? CuryInfoID { get; set; }
	public abstract class curyInfoID : BqlInt.Field<curyInfoID> { }
	#endregion

	//Discount

	#region AddToCart
	[PXString(30)]
	[PXUIField(DisplayName = "Add to Cart", Enabled = true, Visibility = PXUIVisibility.Visible)]
	public virtual String? AddToCart { get; set; }
	public abstract class addToCart : BqlString.Field<addToCart> { }
	#endregion
	
	#region CuryUnitPriceWithSymbol
	[PXString]
	[PXUIField(DisplayName = "Price", Enabled = false)]
	public virtual String? CuryUnitPriceWithSymbol { get; set; }
	public abstract class curyUnitPriceWithSymbol : BqlString.Field<curyUnitPriceWithSymbol> { }
	#endregion

	#region CuryUnitPriceWithSymbolTotal
	public abstract class curyUnitPriceWithSymbolTotal : BqlString.Field<curyUnitPriceWithSymbolTotal> { }
	[PXString]
	[PXUIField(DisplayName = "Price Total", Enabled = false)]
	public virtual String? CuryUnitPriceWithSymbolTotal { get; set; }
	#endregion
	
	#region RemoveFromCart
	[PXString(30)]
	[PXDefault("Remove", PersistingCheck = PXPersistingCheck.Nothing)]
	[PXUIField(DisplayName = "Remove", Enabled = true, Visibility = PXUIVisibility.Visible)]
	public virtual String RemoveFromCart { get; set; }
	public abstract class removeFromCart : BqlDecimal.Field<removeFromCart> { }
	#endregion

	#region Data
	protected Byte[] _Data;
	protected Boolean isDataLoaded;
	public virtual Byte[] Data
	{
		[PXDependsOnFields(typeof(blobHandler), typeof(blobData))]
		get
		{
			if (!this.BlobHandler.HasValue)
			{
				return this.BlobData;
			}
			if (!isDataLoaded)
			{
				isDataLoaded = true;
				_Data = PXBlobStorage.Load(BlobHandler.Value);
			}
			return _Data;
		}
	}
	#endregion

	#region BlobData
	public abstract class blobData : PX.Data.BQL.BqlByteArray.Field<blobData> { }
	[PXDBBinary(BqlField = typeof(UploadFileWithData.blobData), DatabaseFieldName = "Data")]
	public virtual Byte[] BlobData { get; set; }
	#endregion

	#region BlobHandler
	public abstract class blobHandler : PX.Data.BQL.BqlGuid.Field<blobHandler> { }
	[PXDBGuid(IsKey = false, BqlField = typeof(UploadFileWithData.blobHandler))]
	public Guid? BlobHandler { get; set; }
	#endregion
}

[PXHidden]
[PXProjection(typeof(
	SelectFrom<INSiteStatus>
		.InnerJoin<INSite>
		.On<INSite.siteID.IsEqual<INSiteStatus.siteID>
			.And<INSite.siteID.IsInSubselect<
				SelectFrom<SPWarehouseReference>
				.Where<SPWarehouseReference.portalID.IsEqual<SPPortal.portalID.FromCurrent.Value>>
				.SearchFor<SPWarehouseReference.siteID>>
			.Or<INSite.siteID.IsIn<
				SPPortal.defaultStockItemWareHouse.FromCurrent.Value,
				SPPortal.defaultNonStockItemWareHouse.FromCurrent.Value>>>>
		.Aggregate<To<
			GroupBy<INSiteStatus.inventoryID>,
			Sum<INSiteStatus.qtyOnHand>,
			Sum<INSiteStatus.qtyAvail>>>), Persistent = false)]
public class InventoryAvailability : PXBqlTable, IBqlTable
{
	#region InventoryID
	public abstract class inventoryID : BqlInt.Field<inventoryID> { }
	[PXDBInt(IsKey = true, BqlField = typeof(INSiteStatus.inventoryID))]
	[PXDefault]
	public virtual int? InventoryID
	{
		get;
		set;
	}
	#endregion

	#region QtyOnHand
	public abstract class qtyOnHand : BqlDecimal.Field<qtyOnHand> { }
	[PXDBQuantity(BqlField = typeof(INSiteStatus.qtyOnHand))]
	[PXDefault(TypeCode.Decimal, "0.0")]
	public virtual decimal? QtyOnHand
	{
		get;
		set;
	}
	#endregion
	#region QtyAvail
	public abstract class qtyAvail : BqlDecimal.Field<qtyAvail> { }
	[PXDBQuantity(BqlField = typeof(INSiteStatus.qtyAvail))]
	[PXDefault(TypeCode.Decimal, "0.0")]
	public virtual decimal? QtyAvail
	{
		get;
		set;
	}
	#endregion
}
