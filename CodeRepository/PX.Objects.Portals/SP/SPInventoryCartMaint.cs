using System;
using System.Collections;
using System.Linq;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.DependencyInjection;
using PX.Objects.AR;
using PX.Objects.CM;
using PX.Objects.Common;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.Portals.SP.DAC;
using PX.Objects.Portals.SP.Extensions;

namespace PX.Objects.Portals;

#nullable disable
public class SPInventoryCartMaint : PXGraph<SPInventoryCartMaint>, IGraphWithInitialization
{
	public void Initialize()
	{
		clearCart.SetVisible(false);
		CartDetails.AllowInsert = false;
	}

	#region Selects

	public PXFilter<SPInventoryCart> CartDetails;

	[PXFilterable]
	public SelectFrom<SPInventoryItem>
		.Where<SPInventoryItem.cartRecordID.IsGreater<Zero>>
		.OrderBy<SPInventoryItem.inventoryCD.Asc>
		.View FilteredItems;


	protected virtual IEnumerable filteredItems()
	{
		return GetExtension<SPInventoryCartMaintExt>()?.FetchItems(FetchItemsSource.Cart);
	}

	#endregion

	public override object GetStateExt(string viewName, object data, string fieldName)
	{
		if (fieldName == nameof(SPInventoryItem.CategoryID))
		{
			var categories = PXSelectOrderBy<INCategory, OrderBy<Asc<INCategory.description>>>
				.Select(this)
				.FirstTableItems
				.Where(c => c.CategoryID.HasValue)
				.ToArray();

			PXIntListAttribute.SetList<SPInventoryItem.categoryID>(
				FilteredItems.Cache,
				null,
				categories.Select(c => c.CategoryID.Value).ToArray(),
				categories.Select(c => c.Description).ToArray());
		}

		return base.GetStateExt(viewName, data, fieldName);
	}

	#region Action

	public PXSave<SPInventoryCart> Save;

	public PXAction<SPInventoryCart> removeFromCart;
	[PXUIField(DisplayName = "Remove From Cart", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
	[PXButton]
	public virtual void RemoveFromCart()
	{
		this.GetExtension<SPInventoryCartMaintExt>()?.RemoveFromCart();
		FilteredItems.View.RequestRefresh();
	}

	public PXAction<SPInventoryCart> clearCart;
	[PXUIField(DisplayName = "Clear Cart", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
	[PXButton]
	public virtual void ClearCart()
	{
		if (CartDetails.Ask(PXMessages.Localize(SPMessages.ClearCart), PXMessages.Localize(SPMessages.ClearCartMessage), MessageButtons.YesNo) == WebDialogResult.Yes)
		{
			this.GetExtension<SPInventoryCartMaintExt>()?.RemoveFromCart(true);
		}
	}

	public PXAction<SPInventoryCart> proceedToCheckout;
	[PXUIField(DisplayName = "Proceed to checkout", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
	[PXButton]
	public virtual void ProceedToCheckout()
	{
		Caches[typeof(SPInventoryItem)].Clear();
		Actions.PressSave();
		SPCheckoutMaint graph = PXGraph.CreateInstance<SPCheckoutMaint>();
		PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.Same);
	}

	public PXAction<SPInventoryCart> continueShopping;
	[PXUIField(DisplayName = "Continue Shopping", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
	[PXLookupButton]
	public virtual void ContinueShopping()
	{
		Actions.PressSave();
		SPCatalogMaint graph = PXGraph.CreateInstance<SPCatalogMaint>();
		PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.Same);
	}

	public PXAction<SPInventoryCart> shopNow;
	[PXUIField(DisplayName = "Shop Now", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
	[PXLookupButton]
	public virtual void ShopNow()
	{
		SPCatalogMaint graph = PXGraph.CreateInstance<SPCatalogMaint>();
		PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.Same);
	}

	#endregion

	#region Events

	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXRemoveBaseAttribute(typeof(PXDBIntAttribute))]
	[PXDBInt(BqlField = typeof(SPCardPrice.cartRecordID), IsKey = true)]
	public void _(Events.CacheAttached<SPInventoryItem.cartRecordID> e)
	{

	}
	[PXMergeAttributes(Method = MergeMethod.Append)]
	[PXRemoveBaseAttribute(typeof(PXDBIntAttribute))]
	[PXDBInt(BqlField = typeof(InventoryItem.inventoryID), IsKey = false)]

	public void _(Events.CacheAttached<SPInventoryItem.inventoryID> e)
	{

	}


	public void _(Events.RowSelected<SPInventoryCart> e)
	{
		SPInventoryCart row = e?.Row;
		if (row == null)
		{
			return;
		}

		// Acuminator disable once PX1044 ChangesInPXCacheInEventHandlers [We need to update price parameter for the filters to work correctly]
		this.GetExtension<SPInventoryCartMaintExt>()?.UpdatePriceParameters(this, true);
		((ARSalesPrice)Caches[typeof(ARSalesPrice)].Current).SiteID = null;
		var totals =
			SelectFrom<SPInventoryItem>
				.Where<SPInventoryItem.cartRecordID.IsGreater<Zero>>
				.View.Select(this)
				.Select(rec => (SPInventoryItem)rec)
				.Sum(rec => rec.Qty * rec.CuryUnitPrice);

		bool exists = totals != null;
		decimal priceTotal = totals ?? 0m;

		CartDetails.SetValueExt<SPInventoryCart.subtotal>(row, priceTotal);
		CartDetails.SetValueExt<SPInventoryCart.showCartEmptyPanel>(row, !exists);
		var curyId = this.GetExtension<SPInventoryCartMaintExt>()?.Currencyinfo?.Current?.CuryID;
		CartDetails.SetValueExt<SPInventoryCart.curyID>(row, curyId);

		clearCart.SetVisible(exists);
	}

	public void _(Events.RowInserted<SPInventoryCartItem> e)
	{
		e.Row.UOMList = e.Row.UOM;
		e.Row.SiteIDList = e.Row.SiteID;
	}

	public void _(Events.RowSelected<SPInventoryCartItem> e)
	{
		var uoms = PXSelectorAttribute.SelectAll<SPInventoryCartItem.uOM>(e.Cache, e.Row);
		var uomFromUnits = uoms.Select(x => (x as INUnit)!.FromUnit).ToArray();

		PXStringListAttribute.SetList<SPInventoryCartItem.uOMList>(
			e.Cache,
			e.Row,
			uomFromUnits,
			uomFromUnits);

		var warehouses = PXSelectorAttribute.SelectAll<SPInventoryCartItem.siteID>(e.Cache, e.Row)
		.Select(x =>(INSite)x).ToList();
		PXIntListAttribute.SetList<SPInventoryCartItem.siteIDList>(
			e.Cache,
			e.Row,
			warehouses.Select(x => x.SiteID!.Value).ToArray(),
			warehouses.Select(x => x.SiteCD).ToArray());
	}

	public void _(Events.RowUpdated<SPInventoryItem> e)
	{
		if (e.Row.CartRecordID == null)
			return;
		if (!e.Cache.ObjectsEqual<SPInventoryItem.qty, SPInventoryItem.uOMList, SPInventoryItem.siteIdList>(e.Row, e.OldRow))
		{
			var ext = this.GetExtension<SPInventoryCartMaintExt>();
			SPInventoryCartItem cart =
				ext.CartItems.Search<SPInventoryCartItem.recordID>(e.Row.CartRecordID);
			cart.Qty = e.Row.Qty;
			cart.SiteID = e.Row.SiteIdList;
			cart.UOM = e.Row.UOMList;
			ext.CartItems.Update(cart);
			// Acuminator disable once PX1043 SavingChangesInEventHandlers [We need to save cart item here as there is no explicit save button on this screen]
			// Acuminator disable once PX1071 PXActionExecutionInEventHandlers [We need to save cart item here as there is no explicit save button on this screen]
			Save.Press();
			FilteredItems.View.RequestRefresh();
		}

	}

	#endregion
}
#nullable restore
public class SPInventoryCartMaintExt : SPInventoryItemExt<SPInventoryCartMaint, SPInventoryCart>
{
	public static bool IsActive()
	{
		return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
	}
}

[PXHidden]
public class SPInventoryCart : PXBqlTable, IBqlTable
{
	#region ItemTotal
	[PXDecimal(2)]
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

	#region Subtotal
	[PXDecimal]
	[PXUIField(DisplayName = "Total", Enabled = false)]
	[CuryText(typeof(curyID))]
	public virtual decimal? Subtotal { get; set; }
	public abstract class subtotal : BqlDecimal.Field<subtotal> { }
	#endregion

	#region CuryID
	[PXDBString(5, IsUnicode = true, InputMask = ">LLLLL")]
	[PXSelector(typeof(Currency.curyID))]
	[PXDefault(typeof(Current<Customer.curyID>))]
	[PXUIField(DisplayName = "Currency", Enabled = false)]
	public virtual String? CuryID { get; set; }
	public abstract class curyID : BqlString.Field<curyID> { }
	#endregion

	#region ShowCartEmptyPanel
	[PXBool()]
	[PXUIField(DisplayName = "Show Cart Empty Panel", Enabled = false)]
	public virtual bool? ShowCartEmptyPanel { get; set; }
	public abstract class showCartEmptyPanel : BqlBool.Field<showCartEmptyPanel> { }

	#endregion
}
