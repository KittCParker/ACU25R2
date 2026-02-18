using System;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.EP;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.CM;


namespace PX.Objects.Portals.SP.DAC
{
	
	[PXProjection(typeof(SelectFrom<InventoryItem>
		.LeftJoin<SPInventoryCartItem>
			.On<SPInventoryCartItem.portalID.IsEqual<AccessInfo.portalID.FromCurrent.Value>
				.And<SPInventoryCartItem.userID.IsEqual<AccessInfo.userID.FromCurrent.Value>>
				.And<SPInventoryCartItem.inventoryID.IsEqual<InventoryItem.inventoryID>>
				.And<ARSalesPrice.recordID.FromCurrent.Value.IsNotNull>
				.And<SPInventoryCartItem.siteID.IsEqual<ARSalesPrice.siteID.FromCurrent.Value>
					.Or<ARSalesPrice.siteID.FromCurrent.Value.IsNull>>>
		.LeftJoin<SPUnitToBase>
			.On<SPUnitToBase.inventoryID.IsEqual<InventoryItem.inventoryID>
				.And<SPUnitToBase.fromUnit.IsEqual<SPInventoryCartItem.uOM.IfNullThen<InventoryItem.salesUnit>>
				.And<SPUnitToBase.toUnit.IsEqual<InventoryItem.baseUnit>>>>

		))]
	[PXHidden]
	public class SPCardPrice : PXBqlTable, IBqlTable
	{
		#region CartRecordID
		public abstract class cartRecordID : BqlInt.Field<cartRecordID> { }
		[PXInt()]
		[PXDBCalced(typeof(IsNull<SPInventoryCartItem.recordID,Zero>), typeof(int))]
		public virtual Int32? CartRecordID { get; set; }
		#endregion
		
		#region InventoryID
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }
		[PXDBInt(BqlField = typeof(InventoryItem.inventoryID))]
		[PXDefault]
		[PXUIField(DisplayName = "Inventory ID", Enabled = false)]
		public virtual int? InventoryID { get; set; }
		#endregion
		
		#region SiteID
		public abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID> { }
		[PXInt()]
		[PXDBCalced(typeof(IsNull<SPInventoryCartItem.siteID, CurrentValue<ARSalesPrice.siteID>>), typeof(int))]
		public virtual int? SiteID
		{
			get;
			set;
		}
		#endregion
		
		#region CuryID
		public abstract class curyID : PX.Data.BQL.BqlString.Field<curyID> { }
		[PXDBString(5, BqlField = typeof(ARSalesPrice.curyID))]
		public virtual string CuryID
		{
			get;
			set;
		}
		#endregion
		
		#region UOM
		public abstract class uOM : BqlString.Field<uOM> { }
		[PXString()]
		[PXDBCalced(typeof(IsNull<SPInventoryCartItem.uOM,InventoryItem.salesUnit>),typeof(string))]
		public virtual String? UOM { get; set; }
		#endregion
		
		#region baseUnit
		public abstract class baseUnit : BqlString.Field<baseUnit> { }
		[PXDBString(BqlTable = typeof(InventoryItem))]
		public virtual String? BaseUnit { get; set; }
		#endregion
		
		#region RecordID
		public abstract class recordID : PX.Data.BQL.BqlInt.Field<recordID> { }
		[PXInt()]
		[PXDBScalar(typeof(SelectFrom<SPSalesPriceTop>
			.Where<SPSalesPriceTop.inventoryID.IsEqual<InventoryItem.inventoryID>>
			.OrderBy<SPSalesPriceTop.curyIDOrder.Asc,
					SPSalesPriceTop.priceTypeOrder.Asc,
					SPSalesPriceTop.uOMOrder.Asc,
					SPSalesPriceTop.isPromotionalPrice.Desc,
					SPSalesPriceTop.siteID.Desc,
					SPSalesPriceTop.breakQty.Desc>
			.SearchFor<SPSalesPriceTop.recordID>), Forced = true)]
		public virtual int? RecordID
		{
			get;
			set;
		}
		#endregion
		
		#region CardSiteID
		public abstract class cardSiteID : BqlInt.Field<cardSiteID> { }
		[PXDBInt(BqlField = typeof(SPInventoryCartItem.siteID))]
		public virtual int? CardSiteID { get; set; }
		#endregion

		#region CardUOM
		public abstract class cardUOM : BqlString.Field<cardUOM> { }
		[PXDBString(BqlField = typeof(SPInventoryCartItem.uOM))]
		public virtual string? CardUOM { get; set; }
		#endregion
		
		#region CardQty
		[PXDBQuantity(BqlField = typeof(SPInventoryCartItem.qty))]
		public virtual decimal? CardQty { get; set; }
		public abstract class cardQty : BqlDecimal.Field<cardQty> { }
		#endregion
		
		#region CustomerCuryID
		public abstract class customerCuryID : PX.Data.BQL.BqlString.Field<customerCuryID> { }
		[PXString]
		[PXDBCalced(typeof(CurrentValue<CurrencyInfo.curyID>), typeof(string))]
		public virtual string CustomerCuryID
		{
			get;
			set;
		}
		#endregion
		
		#region BaseCuryID
		public abstract class baseCuryID : PX.Data.BQL.BqlString.Field<baseCuryID> { }
		[PXString]
		[PXDBCalced(typeof(CurrentValue<CurrencyInfo.baseCuryID>), typeof(string))]
		public virtual string BaseCuryID
		{
			get;
			set;
		}
		#endregion
		
		#region CuryRate
		public abstract class curyRate : PX.Data.BQL.BqlDecimal.Field<curyRate> { }
		
		/// <summary>
		/// The currency calculated rate.
		/// </summary>
		/// <value>
		/// Defaults to <c>1.0</c>.
		/// </value>
		[PXDecimal(8)]
		[PXDBCalced(typeof(
			IIf<
				Where<CurrentValue<CurrencyInfo.curyMultDiv>, Equal<MultDiv.divide>>,
				CurrentValue<CurrencyInfo.curyRate>,
				Div<decimal1,CurrentValue<CurrencyInfo.curyRate>>>), typeof(decimal))]
		public virtual decimal? CuryRate
		{
			get;
			set;
		}
		#endregion
		#region baseUnitRate
		public abstract class cardToBaseUnitRate : PX.Data.BQL.BqlDecimal.Field<curyRate> { }
		/// <summary>
		/// The card unit rate to base unit.
		/// </summary>
		/// <value>
		/// Defaults to <c>1.0</c>.
		/// </value>
		[PXDecimal(8)]
		[PXDBCalced(typeof(SPUnitToBase.baseUnitRate), typeof(decimal))]
		public virtual decimal? CardToBaseUnitRate
		{
			get;
			set;
		}
		#endregion

	}

	[PXHidden]
	[PXProjection(typeof(SelectFrom<ARSalesPrice>
		.LeftJoin<SPUnitFromBase>
			.On<SPUnitFromBase.inventoryID.IsEqual<ARSalesPrice.inventoryID>
				.And<SPUnitFromBase.fromUnit.IsEqual<ARSalesPrice.uOM>>>
		.Where<ARSalesPrice.inventoryID.IsEqual<InventoryItem.inventoryID>
		.And<SPUnitFromBase.toUnit.IsEqual<InventoryItem.baseUnit>
		.And<ARSalesPrice.isFairValue.IsEqual<ARSalesPrice.isFairValue.FromCurrent.Value>>
		.And<ARSalesPrice.curyID.IsIn<CurrencyInfo.curyID.FromCurrent.Value,CurrencyInfo.baseCuryID.FromCurrent.Value>>
		.And<ARSalesPrice.breakQty.IsLessEqual<
			decimal1
				.When<SPCardPrice.cartRecordID.IsEqual<Zero>>
			.Else<SPCardPrice.cardQty>
				.When<ARSalesPrice.uOM.IsEqual<SPCardPrice.uOM>>
			.Else<SPCardPrice.cardQty.Divide<SPCardPrice.cardToBaseUnitRate>>
				.When<ARSalesPrice.uOM.IsEqual<InventoryItem.baseUnit>>
			.Else<SPCardPrice.cardQty
				.Multiply<SPUnitFromBase.unitRate>
				.Divide<SPCardPrice.cardToBaseUnitRate>>>>
		.And<SPSalesPriceTop.uOM.IsIn<SPInventoryCartItem.uOM,InventoryItem.salesUnit,InventoryItem.baseUnit>>
		.And<SPInventoryCartItem.siteID.IsNotNull.And<ARSalesPrice.siteID.IsEqual<SPInventoryCartItem.siteID>>
			.Or<SPInventoryCartItem.siteID.IsNull.Or<ARSalesPrice.siteID.IsEqual<ARSalesPrice.siteID.FromCurrent.Value>>>
			.Or<ARSalesPrice.siteID.IsNull>>
		.And<ARSalesPrice.priceType.IsEqual<PriceTypes.customer>
				.And<ARSalesPrice.customerID.IsEqual<ARSalesPrice.customerID.FromCurrent.Value>>
			.Or<ARSalesPrice.priceType.IsEqual<PriceTypes.customerPriceClass>
				.And<ARSalesPrice.custPriceClassID.IsEqual<ARSalesPrice.custPriceClassID.FromCurrent.Value>>>
			.Or<ARSalesPrice.priceType.IsEqual<PriceTypes.basePrice>>>
		.And<ARSalesPrice.effectiveDate.IsLessEqual<ARSalesPrice.effectiveDate.FromCurrent.Value>
				.And<ARSalesPrice.expirationDate.IsGreaterEqual<ARSalesPrice.expirationDate.FromCurrent.Value>>
			.Or<ARSalesPrice.effectiveDate.IsLessEqual<ARSalesPrice.effectiveDate.FromCurrent.Value>
				.And<ARSalesPrice.expirationDate.IsNull>>
			.Or<ARSalesPrice.expirationDate.IsGreaterEqual<ARSalesPrice.expirationDate.FromCurrent.Value>
				.And<ARSalesPrice.effectiveDate.IsNull>>
			.Or<ARSalesPrice.effectiveDate.IsNull
					.And<ARSalesPrice.expirationDate.IsNull>>>>>))]
	public class SPSalesPriceTop : PXBqlTable, IBqlTable
	{
		#region RecordID
		public abstract class recordID : PX.Data.BQL.BqlInt.Field<recordID> { }
		[PXDBIdentity(IsKey = true, BqlTable = typeof(ARSalesPrice))]
		public virtual int? RecordID
		{
			get;
			set;
		}
		#endregion
		#region CuryIDOrder
		public abstract class curyIDOrder : PX.Data.BQL.BqlString.Field<curyIDOrder> { }
		[PXInt]
		[PXDBCalced(typeof(
			int0
				.When<ARSalesPrice.curyID.IsEqual<CurrencyInfo.curyID.FromCurrent.Value.IfNullThen<StringEmpty>>>
			.Else<int1>), typeof(int))]
		public virtual int? CuryIDOrder
		{
			get;
			set;
		}
		#endregion
		#region PriceTypeOrder
		public abstract class priceTypeOrder : PX.Data.BQL.BqlInt.Field<priceTypeOrder> { }
		[PXInt]
		[PXDBCalced(typeof(Switch<
			Case<Where<ARSalesPrice.priceType, Equal<PriceTypes.customer>>, int0,
			Case<Where<ARSalesPrice.priceType, Equal<PriceTypes.customerPriceClass>>, int1>>,
			int2>), typeof(int))]
		public virtual int? PriceTypeOrder
		{
			get;
			set;
		}
		#endregion
		#region UOMOrder
		public abstract class uOMOrder : PX.Data.BQL.BqlInt.Field<uOMOrder> { }
		[PXInt]
		[PXDBCalced(typeof(
				Switch<
					Case<Where<ARSalesPrice.uOM,Equal<IsNull<SPInventoryCartItem.uOM,InventoryItem.salesUnit>>>, int0,
					Case<Where<ARSalesPrice.uOM,Equal<InventoryItem.baseUnit>>, int1,
					Case<Where<ARSalesPrice.uOM,Equal<InventoryItem.salesUnit>>, int2>>>,
						 int3>), typeof(int))]
		public virtual int? UOMOrder
		{
			get;
			set;
		}
		#endregion
		#region IsPromotionalPrice
		public abstract class isPromotionalPrice : PX.Data.BQL.BqlBool.Field<isPromotionalPrice> { }
		[PXDBBool(BqlTable = typeof(ARSalesPrice))]
		public virtual bool? IsPromotionalPrice
		{
			get;
			set;
		}
		#endregion
		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }
		[PXDBInt(BqlTable = typeof(ARSalesPrice))]
		public virtual Int32? InventoryID
		{
			get;
			set;
		}
		#endregion
		#region UOM
		public abstract class uOM : PX.Data.BQL.BqlString.Field<uOM> { }
		[PXDBString(BqlTable=typeof(ARSalesPrice))]
		public virtual string? UOM
		{
			get;
			set;
		}
		#endregion
		#region SiteID
		public abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID> { }
		[PXDBInt(BqlTable=typeof(ARSalesPrice))]
		public virtual Int32? SiteID
		{
			get;
			set;
		}
		#endregion
		#region BreakQty
		public abstract class breakQty : PX.Data.BQL.BqlDecimal.Field<breakQty> { }
		[PXDBQuantity(MinValue=0, BqlTable=typeof(ARSalesPrice))]
		[PXUIField(DisplayName = "Break Qty", Visibility = PXUIVisibility.Visible)]
		[PXDefault(TypeCode.Decimal, "0.0")]
		public virtual decimal? BreakQty
		{
			get;
			set;
		}
		#endregion
	}
}
