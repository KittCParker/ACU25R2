using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.EP;
using PX.Objects.CM;
using PX.Objects.CS;
using PX.Objects.IN;
using System;
using PX.Data.ReferentialIntegrity.Attributes;

namespace PX.Objects.Portals.SP.DAC
{
	/// <summary>
	/// Product added to the portal shopping cart
	/// </summary>
	// Acuminator disable once PX1034 MissingForeignKeyDeclaration [Justification]
	[PXCacheName(SPMessages.SPInventoryCartItem)]
	public class SPInventoryCartItem : PXBqlTable, IBqlTable
	{
		#region Key
		public class PK : PrimaryKeyOf<SPInventoryCartItem>.By<recordID>
		{
			public static SPInventoryCartItem Find(PXGraph graph, int? recordID) => FindBy(graph, recordID);
		}
		#endregion

		#region RecordID
		public abstract class recordID : BqlInt.Field<recordID> { }

		/// <summary>
		/// Record database identifier
		/// </summary>
		[PXDBIdentity(IsKey = true)]
		public virtual Int32? RecordID { get; set; }
		#endregion

		#region UserID
		public abstract class userID : BqlGuid.Field<userID> { }

		/// <summary>
		/// User database identifier
		/// </summary>
		[PXDBGuid()]
		[PXDefault]
		[PXUIField(Visibility = PXUIVisibility.Invisible, Enabled = false)]
		public virtual Guid? UserID { get; set; }
		#endregion

		#region InventoryID
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }

		/// <summary>
		/// Inventory Item database identifier
		/// </summary>
		[PXDBInt()]
		[PXDefault()]
		[PXUIField(Enabled = false)]
		public virtual Int32? InventoryID { get; set; }
		#endregion

		#region PortalID
		public abstract class portalID : BqlInt.Field<portalID> { }

		/// <summary>
		/// Portal database identifier
		/// </summary>
		[PXDBInt()]
		[PXDefault()]
		[PXUIField(Enabled = false)]
		public virtual Int32? PortalID { get; set; }

		#endregion

		#region Qty
		/// <summary>
		/// Quantity of items ordered
		/// </summary>
		[PXDBQuantity]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Qty")]
		public virtual Decimal? Qty { get; set; }

		public abstract class qty : BqlDecimal.Field<qty> { }
		#endregion

		#region SiteID
		/// <summary>
		/// The warehouse for the line item
		/// </summary>
		[PXUIField(DisplayName = "Warehouse")]
		[Site]
		public virtual Int32? SiteID { get; set; }
		public abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID> { }

		/// <summary>
		/// List of avaiable warehouses	.
		/// </summary>
		[PXInt]
		[PXIntList]
		[PXUIField(DisplayName = "Warehouse")]
		public virtual int? SiteIDList { get; set; }

		public abstract class siteIDList : BqlString.Field<siteIDList> { }
		#endregion

		#region UOM
		/// <summary>
		/// Unit of measure
		/// </summary>
		[PXDefault(typeof(Search<InventoryItem.salesUnit, Where<InventoryItem.inventoryID, Equal<Current<inventoryID>>>>), PersistingCheck = PXPersistingCheck.Nothing)]
		[INUnit(typeof(inventoryID), DisplayName = "Unit")]
		public virtual String? UOM { get; set; }

		public abstract class uOM : BqlString.Field<uOM> { }

		/// <summary>
		/// List of avaiable units of measure.
		/// </summary>
		[PXString]
		[PXStringList]
		[PXUIField(DisplayName = "Unit")]
		public virtual String? UOMList { get; set; }

		public abstract class uOMList : BqlString.Field<uOMList> { }
		#endregion

		#region RemoveFromCart
		/// <summary>
		/// Remove from cart action
		/// </summary>
		[PXString(30)]
		[PXDefault("Remove", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Remove", Enabled = false, Visibility = PXUIVisibility.Visible)]
		public virtual String? RemoveFromCart { get; set; }
		public abstract class removeFromCart : BqlDecimal.Field<removeFromCart> { }
		#endregion

		#region CreatedByID
		[PXDBCreatedByID]
		public virtual Guid? CreatedByID { get; set; }
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }
		#endregion

		#region CreatedByScreenID

		[PXDBCreatedByScreenID]
		public virtual string CreatedByScreenID { get; set; }
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }
		#endregion

		#region CreatedDateTime
		[PXDBCreatedDateTime]
		[PXUIField(DisplayName = "Created Date Time")]
		public virtual DateTime? CreatedDateTime { get; set; }
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }
		#endregion

		#region LastModifiedByID
		[PXDBLastModifiedByID]
		public virtual Guid? LastModifiedByID { get; set; }
		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }
		#endregion

		#region LastModifiedByScreenID
		[PXDBLastModifiedByScreenID]
		public virtual string LastModifiedByScreenID { get; set; }
		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }
		#endregion

		#region LastModifiedDateTime
		[PXDBLastModifiedDateTime]
		[PXUIField(DisplayName = "Last Modified Date Time")]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
		#endregion

		#region Tstamp
		[PXDBTimestamp]
		[PXUIField(DisplayName = "Tstamp")]
		public virtual byte[] Tstamp { get; set; }
		public abstract class tstamp : PX.Data.BQL.BqlByteArray.Field<tstamp> { }
		#endregion
	}

	[PXHidden]
	public class SPInventoryCart : PXBqlTable, IBqlTable
	{
		#region ItemTotal
		[PXDecimal(0)]
		[PXUIField(DisplayName = "Order quantity", Enabled = false)]
		public virtual Decimal? ItemTotal { get; set; }
		public abstract class itemTotal : BqlDecimal.Field<itemTotal> { }

		#endregion

		#region AllTotalPrice
		[PXBaseCury()]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Items Total", Enabled = false)]
		public virtual Decimal? AllTotalPrice { get; set; }
		public abstract class allTotalPrice : BqlDecimal.Field<allTotalPrice> { }
		#endregion

		#region CuryID
		[PXDBString(5, IsUnicode = true, InputMask = ">LLLLL")]
		[PXSelector(typeof(Currency.curyID))]
		[PXDefault(typeof(Current<AccessInfo.baseCuryID>))]
		[PXUIField(DisplayName = "Currency", Enabled = false)]
		public virtual string CuryID { get; set; }
		public abstract class curyID : PX.Data.BQL.BqlString.Field<curyID> { }
		#endregion
	}

	[PXHidden]
	[PXProjection(typeof(
		SelectFrom<SPInventoryCartItem>
			.LeftJoin<SPInventoryItem>
				.On<SPInventoryCartItem.recordID.IsEqual<SPInventoryItem.cartRecordID>>), Persistent = false)]
	public class SPInventoryCartRow : PXBqlTable, IBqlTable
	{
		#region RecordID
		public abstract class recordID : BqlInt.Field<recordID> { }
		[PXDBIdentity(IsKey = true, BqlTable = typeof(SPInventoryCartItem))]
		public virtual Int32? RecordID { get; set; }
		#endregion
		
		#region InventoryID
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }
		[PXDBInt( BqlField = typeof(SPInventoryCartItem.inventoryID))]
		[PXDefault]
		[PXUIField(DisplayName = "Inventory ID", Enabled = false)]
		public virtual int? InventoryID { get; set; }
		#endregion

		#region UserID
		public abstract class userID : BqlGuid.Field<userID> { }
		[PXDBGuid(BqlField = typeof(SPInventoryCartItem.userID))]
		[PXDefault]
		[PXUIField(Visibility = PXUIVisibility.Invisible, Enabled = false)]
		public virtual Guid? UserID { get; set; }
		#endregion

		#region InventoryCD
		[PXDefault]
		[InventoryRaw(DisplayName = "Inventory ID", BqlField = typeof(SPInventoryItem.inventoryCD), Enabled = false)]
		[PXFieldDescription]
		public virtual String? InventoryCD { get; set; }
		public abstract class inventoryCD : BqlString.Field<inventoryCD> { }
		#endregion

		#region Descr
		[PXDBLocalizableString(255, IsUnicode = true, BqlField = typeof(SPInventoryItem.descr), IsProjection = true)]
		[PXUIField(DisplayName = "Description", Enabled = false)]
		public virtual String? Descr { get; set; }
		public abstract class descr : BqlString.Field<descr> { }
		#endregion

		#region QtyAvail
		[PXDBQuantity(BqlField = typeof(SPInventoryItem.qtyAvail))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[PXUIField(DisplayName = "Qty. Available", Visibility = PXUIVisibility.Visible)]
		public virtual Decimal? QtyAvail { get; set; }
		public abstract class qtyAvail : BqlDecimal.Field<qtyAvail> { }
		#endregion

		#region BasePrice
		[PXDBPriceCost(BqlField = typeof(SPInventoryItem.basePrice))]
		[PXDefault(TypeCode.Decimal, "0.0")]
		[CurySymbol]
		[PXUIField(DisplayName = "Default Price", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual Decimal? BasePrice { get; set; }
		public abstract class basePrice : BqlDecimal.Field<basePrice> { }
		#endregion

		#region Currency
		[PXDBString(BqlField = typeof(SPInventoryItem.curyID))]
		[PXUIField(DisplayName = "Currency", Enabled = true)]
		[PXSelector(typeof(Search<CurrencyList.curyID>))]
		public virtual String? CuryID { get; set; }
		public abstract class curyID : BqlString.Field<curyID> { }
		#endregion

		#region CurySymbol
		[PXDBString(BqlField = typeof(SPInventoryItem.curySymbol))]
		[PXUIField(DisplayName = "Currency Symbol", Enabled = false)]
		public virtual String? CurySymbol { get; set; }
		public abstract class curySymbol : BqlString.Field<curySymbol> { }
		#endregion

		#region Qty
		[PXDBQuantity(BqlField = typeof(SPInventoryCartItem.qty))]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Qty")]
		public virtual Decimal? Qty { get; set; }

		public abstract class qty : BqlDecimal.Field<qty> { }
		#endregion

		#region UOM
		[PXDefault(typeof(Search<InventoryItem.salesUnit, Where<InventoryItem.inventoryID, Equal<Current<inventoryID>>>>), PersistingCheck = PXPersistingCheck.Nothing)]
		[INUnit(typeof(inventoryID), DisplayName = "Unit", BqlField = typeof(SPInventoryCartItem.uOM))]
		public virtual String? UOM { get; set; }

		public abstract class uOM : BqlString.Field<uOM> { }
		#endregion

		#region CuryUnitPrice
		[PXBaseCury()]
		[PXUIField(DisplayName = "Price", Visibility = PXUIVisibility.SelectorVisible, Enabled = false)]
		[PXDefault(TypeCode.Decimal, "0.0", PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual Decimal? CuryUnitPrice { get; set; }

		public abstract class curyUnitPrice : BqlDecimal.Field<curyUnitPrice> { }
		#endregion

		#region CuryUnitPriceWithSymbol
		[PXString]
		[PXUIField(DisplayName = "Price", Enabled = false)]
		public virtual String? CuryUnitPriceWithSymbol { get; set; }
		public abstract class curyUnitPriceWithSymbol : BqlString.Field<curyUnitPriceWithSymbol> { }
		#endregion

		#region CuryUnitPriceWithSymbolTotal
		[PXString]
		[PXUIField(DisplayName = "Price Total", Enabled = false)]
		public virtual String? CuryUnitPriceWithSymbolTotal { get; set; }
		public abstract class curyUnitPriceWithSymbolTotal : BqlString.Field<curyUnitPriceWithSymbolTotal> { }
		#endregion

		#region SiteID

		[PXDBInt(BqlField = typeof(SPInventoryCartItem.siteID))]
		[SPVisibleWarehouseSelector(ValidateValue = true)]
		[PXUIVisible(typeof(FeatureInstalled<FeaturesSet.warehouse>))]
		[PXUIField(DisplayName = "Warehouse", Enabled = false)]
		public virtual Int32? SiteID { get; set; }
		public abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID> { }
		#endregion

		#region RemoveFromCart
		[PXString(30)]
		[PXDefault("Remove", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Remove", Enabled = false, Visibility = PXUIVisibility.Visible)]
		public virtual String RemoveFromCart { get; set; }
		public abstract class removeFromCart : BqlDecimal.Field<removeFromCart> { }
		#endregion
	}
}
