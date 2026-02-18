using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.CM;
using PX.Objects.Common.Discount;
using PX.Objects.Common.Discount.Mappers;
using PX.Objects.CR;
using PX.Objects.CR.Extensions;
using PX.Objects.IN;
using PX.Objects.Portals.SP.DAC;
using PX.Objects.SO;
using static PX.Objects.SO.SOOrderStatus;

namespace PX.Objects.Portals.SP.Extensions;

public enum FetchItemsSource
{
	Catalog = 0,
	Cart = 1,
	PastOrders = 2,
}

[PXHidden]
[Serializable]
public class SPInventoryCartLaunchItem : PXBqlTable, IBqlTable
{
	#region InventoryCD
	[PXString]
	public virtual string? InventoryCD { get; set; }
	public abstract class inventoryCD : BqlString.Field<inventoryCD> { }
	#endregion
}

public abstract class SPInventoryItemExt<TGraph, PrimaryDAC> : SPBaseExt<TGraph, PrimaryDAC>
	where TGraph : PXGraph, new()
	where PrimaryDAC : class, IBqlTable, new()
{
	public SelectFrom<SPInventoryCartItem>
		.Where<SPInventoryCartItem.userID.IsEqual<AccessInfo.userID.FromCurrent>
			.And<SPInventoryCartItem.userID.IsEqual<@P.AsGuid>>
			.And<SPInventoryCartItem.portalID.IsEqual<@P.AsInt>>
			.And<SPInventoryCartItem.inventoryID.IsEqual<@P.AsInt>>
			.And<SPInventoryCartItem.uOM.IsEqual<@P.AsString>
			.And<SPInventoryCartItem.siteID.IsEqual<@P.AsInt>>>>
		.View CartLines;

	public SelectFrom<SPInventoryCartItem>
		.Where<SPInventoryCartItem.userID.IsEqual<AccessInfo.userID.FromCurrent>>
		.View CartItems;

	public SelectFrom<SPWarehouseReference>
		.Where<SPWarehouseReference.portalID.IsEqual<@P.AsInt>>.View PortalWarehouses;

	public PXFilter<SPInventoryCartLaunchItem> LaunchItem;
	public SelectFrom<SPInventoryItem>
		.Where<SPInventoryItem.inventoryCD.IsEqual<@P.AsString>>
		.View SelectedItem;


	#region Actions
	public PXAction<PrimaryDAC> addToCart;
	[PXUIField(DisplayName = "Add To Cart", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
	[PXButton]
	public virtual IEnumerable AddToCart(PXAdapter adapter)
	{
		if (Item.Current == null || Item.Current.Qty <= 0)
		{
			return adapter.Get();
		}

		SPInventoryItem row = Item.Current;
		SPPortal portal = Portal.Current;

		SPInventoryCartItem cartItem =
			CartLines.Select(Base.Accessinfo.UserID, Base.Accessinfo.PortalID, row.InventoryID, row.UOM, row.SiteId);

		if (cartItem == null)
		{
			cartItem = CartLines.Cache.CreateInstance() as SPInventoryCartItem;
			cartItem.UserID = Base.Accessinfo.UserID;
			cartItem.InventoryID = row.InventoryID;
			cartItem.UOM = row.UOM;
			cartItem.Qty = row.Qty;
			cartItem.SiteID = row.SiteId;
			cartItem.PortalID = portal.PortalID;

			CartLines.Insert(cartItem);
		}
		else
		{
			cartItem.UOM = row.UOM;
			cartItem.SiteID = row.SiteId;
			cartItem.Qty = cartItem.Qty + row.Qty;

			CartLines.Update(cartItem);
		}
		Base.Actions.PressSave();
		Item.Cache.Clear();
		return adapter.Get();

		//throw new PXOperationCompletedException(SPMessages.ItemAddedToCart);
	}

	public void RemoveFromCart(bool all = false)
	{
		foreach (SPInventoryCartItem item in all
				 ? CartItems.Select()
				 : CartItems.Search<SPInventoryCartItem.recordID>(Item.Current.CartRecordID))
		{
			CartItems.Cache.Delete(item);
		}
		Base.Actions.PressSave();
		Base.Caches[typeof(SPInventoryItem)].Clear();
		Base.Caches[typeof(SPInventoryCartItem)].Clear();
	}


	public PXAction<SPInventoryCartItem> openItem;
	[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
	[PXButton]
	public virtual void OpenItem()
	{
		if (LaunchItem.Current?.InventoryCD == null) return;

		UpdatePriceParameters(Base);
		Item.Current = SelectedItem.SelectSingle([LaunchItem.Current?.InventoryCD!]);
		ViewDetails();
	}


	public PXAction<SPInventoryCartItem> viewDetails;
	[PXUIField(DisplayName = "View Details", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
	[PXButton]
	public virtual void ViewDetails()
	{
		if (Item.Current == null)
		{
			return;
		}

		SPInventoryItemMaint graph = PXGraph.CreateInstance<SPInventoryItemMaint>();
		graph.Clear();
		graph.SPInventoryItem.Current = Item.Current;
		PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.Popup);
	}

	#endregion

	#region Events
	protected void _(Events.RowSelected<SPInventoryItem> e)
	{

		SPInventoryItem row = e?.Row;
		if (row == null)
		{
			return;
		}

		SPPortal portal = Portal.Current!;

		if (row.IAStatus == null)
		{
			SetDefaultValue(row, portal);
		}

		PXUIFieldAttribute.SetWarning<SPInventoryItem.qty>(Item.Cache, row,
			row.Qty > 0 && row.Qty > row.SiteQtyAvail
				? SPMessages.MoreThanAvailable
				: null);
		var uoms = PXSelectorAttribute.SelectAll<SPInventoryItem.uOM>(e.Cache, e.Row);
		PXUIFieldAttribute.SetEnabled<SPInventoryItem.uOMList>(e.Cache, row,
			portal != null && portal.AllowOnlySalesUnitForPurchase.HasValue ? !portal.AllowOnlySalesUnitForPurchase.Value && uoms.Count > 1 : false);

		PXUIFieldAttribute.SetVisible<SPInventoryItem.siteIdList>(e.Cache, row, PortalWarehouses.Select(portal.PortalID).Count > 1);
		Item.SetValueExt<SPInventoryItem.removeFromCart>(e.Row, SPMessages.Remove);

		// we use pseudo-field to store the list of UOMs
		// for dropdown selector

		var uomFromUnits = uoms.Select(x => (x as INUnit)!.FromUnit).ToArray();

		PXStringListAttribute.SetList<SPInventoryItem.uOMList>(
			e.Cache,
			e.Row,
			uomFromUnits,
			uomFromUnits);

		Item.SetValueExt<SPInventoryItem.uOMList>(e.Row, row.UOM);

		var warehouses = PXSelectorAttribute.SelectAll<SPInventoryItem.siteId>(e.Cache, e.Row)
			.Select(x => ((PXResult<INSite, SPSiteStatus>)x).GetItem<INSite>()).ToList();
		PXIntListAttribute.SetList<SPInventoryItem.siteIdList>(
			e.Cache,
			e.Row,
			warehouses.Select(x => x.SiteID!.Value).ToArray(),
			warehouses.Select(x => x.SiteCD).ToArray());

		Item.SetValueExt<SPInventoryItem.siteIdList>(e.Row, row.SiteId);
	}

	protected void _(Events.FieldUpdated<SPInventoryItem.uOMList> e)
	{
		if (e.Row is not SPInventoryItem row)
		{
			return;
		}

		row.UOM = e.NewValue as string;
	}

	protected void _(Events.RowUpdated<SPInventoryItem> e)
	{
		if (!(e.Row is SPInventoryItem row)) return;

		if (!e.Cache.ObjectsEqual<SPInventoryItem.qty, SPInventoryItem.uOM, SPInventoryItem.siteId>(e.Row, e.OldRow))
		{
			var price = CalculatePrice(row, Item.Cache);
			Item.SetValueExt<SPInventoryItem.curyUnitPrice>(row, price);
		}

		if (!e.Cache.ObjectsEqual<SPInventoryItem.uOM>(e.Row, e.OldRow))
		{
			row.QtyAvail =
				INUnitAttribute.ConvertFromBase(e.Cache, e.Row.InventoryID, e.Row.UOM, e.Row.BaseQtyAvail.GetValueOrDefault(), INPrecision.QUANTITY);

			row.SiteQtyAvail =
				INUnitAttribute.ConvertFromBase(e.Cache, e.Row.InventoryID, e.Row.UOM, e.Row.SiteBaseQtyAvail.GetValueOrDefault(), INPrecision.QUANTITY);
		}
		SetDefaultValue(row, Portal.Current);
	}

	protected void _(Events.FieldUpdated<SPInventoryItem.siteIdList> e)
	{
		if (!(e.Row is SPInventoryItem row))
		{
			return;
		}

		if (!row.SiteId.Equals(e.NewValue))
		{
			row.SiteId = e.NewValue as int?;
		}

		e.Cache.SetDefaultExt<SPInventoryItem.siteBaseQtyAvail>(row);
		row.SiteQtyAvail =
			INUnitAttribute.ConvertFromBase(e.Cache, row.InventoryID, row.UOM, row.SiteBaseQtyAvail.GetValueOrDefault(), INPrecision.QUANTITY);
	}
	#endregion

	private void SetDefaultValue(SPInventoryItem row, SPPortal portal)
	{
		bool isAvailable = row.SiteQtyAvail > 0;
		string qtyformat = "0." + new string('0', SPQuantityAttributeHelper.GetQuantityPrecision(row.WeightItem ?? true, false));

		string inStock =
			portal?.DisplayAvailableQuantities == true && isAvailable
			? String.Format(SPMessages.InStockWithQty,
				row.SiteQtyAvail.Value.ToString(qtyformat)
				//  + "/" + row.QtyAvail.Value.ToString(qtyformat)
				)
			: SPMessages.InStock;

		string currformat = "0." + new string('0', CurrencyCollection.GetCurrency(row.CuryID)?.DecimalPlaces ?? 2);
		decimal price = row.CuryUnitPrice.GetValueOrDefault();
		decimal totalPrice = row.Qty > 0 ? price * row.Qty.Value : price;

		Item.SetValueExt<SPInventoryItem.curyUnitPriceWithSymbol>(row, string.Format(SPMessages.PriceFormat, row.CurySymbol, price.ToString(currformat)));
		Item.SetValueExt<SPInventoryItem.curyUnitPriceWithSymbolTotal>(row, string.Format(SPMessages.PriceFormat, row.CurySymbol, totalPrice.ToString(currformat)));

		Item.SetValueExt<SPInventoryItem.iAStatus>(row, isAvailable ? inStock : SPMessages.OutOfStock);
	}

	public virtual IEnumerable FetchItems(
		FetchItemsSource source = FetchItemsSource.Catalog,
		bool readOnly = false)
	{
		BqlCommand cmd;
		PXFilterRow[] filters = PXView.Filters;
		var parameters = PXView.Parameters;

		if (source == FetchItemsSource.Catalog || source == FetchItemsSource.Cart)
		{
			var categoryFilters = filters
				.Where(f => f.DataField == nameof(SPInventoryItem.CategoryID))
				.ToArray();

			if (categoryFilters.Length > 0)
			{
				// We'll process this filter by ourselves
				filters = filters.Except(categoryFilters).ToArray();

				cmd = new SelectFrom<SPInventoryItem>
					.InnerJoin<INItemCategory>.On<INItemCategory.inventoryID.IsEqual<SPInventoryItem.inventoryID>>
					.Where<INItemCategory.categoryID.IsIn<@P.AsInt>
						.And<SPInventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.inactive>>
						.And<SPInventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.markedForDeletion>>>
					.OrderBy<SPInventoryItem.inventoryCD.Asc>();

				parameters = parameters.Append([categoryFilters.Select(f => f.Value == null ? -1 : int.Parse(f.Value.ToString()))]);
			}
			else
			{
				cmd = new SelectFrom<SPInventoryItem>
					.Where<SPInventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.inactive>
					.And<SPInventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.markedForDeletion>
						.And<Exists<SelectFrom<INItemCategory>.Where<INItemCategory.inventoryID.IsEqual<SPInventoryItem.inventoryID>>>>>>
					.OrderBy<SPInventoryItem.inventoryCD.Asc>();
			}

			if (source == FetchItemsSource.Cart)
			{
				cmd = cmd.WhereAnd<Where<SPInventoryItem.cartRecordID.IsGreater<Zero>>>();
			}
		}
		else // source == FetchItemsSource.PastOrders
		{
			cmd = new SelectFrom<SPInventoryItem>
				.InnerJoin<SOLine>.On<SOLine.inventoryID.IsEqual<SPInventoryItem.inventoryID>>
				.InnerJoin<SPSOOrder>.On<SPSOOrder.orderType.IsEqual<SOLine.orderType>.And<SPSOOrder.orderNbr.IsEqual<SOLine.orderNbr>>>
				.Where<SPSOOrder.customerID.IsInSequence<Restriction.PortalConsolidatedCustomers>
					.And<SPSOOrder.status.IsNotIn<cancelled, voided, expired>>
					.And<SPSOOrder.cancelled.IsNotEqual<True>>
					.And<SPSOOrder.behavior.IsNotEqual<SOBehavior.qT>>
					.And<SPInventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.inactive>>
					.And<SPInventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.markedForDeletion>>>
				.AggregateTo<GroupBy<SPInventoryItem.inventoryID>, GroupBy<SPInventoryItem.blobData>, Max<SPSOOrder.createdDateTime>>
				.OrderBy<SPSOOrder.createdDateTime.Desc>();
		}

		UpdatePriceParameters(Base, source == FetchItemsSource.Cart);
		if (source == FetchItemsSource.Cart)
			((ARSalesPrice)Base.Caches[typeof(ARSalesPrice)].Current).SiteID = null;
		var view = new PXView(Base, readOnly, cmd);
		var delegateResult = new PXDelegateResult { IsResultFiltered = true, IsResultTruncated = true, IsResultSorted = true };
		var startRow = PXView.StartRow;
		int totalRows = 0;

		var list = view.Select(
			PXView.Currents,
			parameters,
			PXView.Searches,
			PXView.SortColumns,
			PXView.Descendings,
			filters,
			ref startRow,
			PXView.MaximumRows,
			ref totalRows);

		PXView.StartRow = 0;
		delegateResult.AddRange(list);

		return delegateResult;
	}

	public SPInventoryItem GetByID(int inventoryID)
	{
		return SelectFrom<SPInventoryItem>
			.Where<SPInventoryItem.inventoryID.IsEqual<@P.AsInt>>.View.Select(Base, inventoryID);
	}

	public decimal? CalculatePrice(SPInventoryItem row, PXCache cache)
	{
		Customer customer = Customer.PK.Find(Base, Base.Accessinfo.BAccountID);
		Location location = Location.PK.Find(Base, customer?.BAccountID, customer?.DefLocationID);

		string customerPriceClass = ARPriceClass.EmptyPriceClass;
		customerPriceClass = location?.CPriceClassID;

		CurrencyInfo info = Currencyinfo.Current;
		decimal? price =
			ARSalesPriceMaint.CalculateSalesPrice(cache, customerPriceClass,
				customer?.BAccountID,
				row.InventoryID,
				info,
				row.UOM,
				row.Qty.HasValue && row.Qty > 0 ? row.Qty : 1,
				Base.Accessinfo?.BusinessDate ?? DateTime.Now.Date, 0);

		return price ?? 0m;
	}

	public void CalculateDiscount(SPInventoryItem row, PXCache cache)
	{
		Customer customer = Customer.PK.Find(Base, Base.Accessinfo.BAccountID);
		Location location = Location.PK.Find(Base, customer?.BAccountID, customer?.DefLocationID);
		CurrencyInfo info = Currencyinfo.Current;
		decimal price = row.CuryUnitPrice.HasValue ? row.CuryUnitPrice.Value : 0m;
		row.CuryInfoID = info.CuryInfoID;

		DiscountEngine.SetLineDiscountOnly(cache, row,
			new DiscountLineFields
			<DiscountLineFields.skipDisc,
				SPInventoryItem.baseDiscountAmt,
				SPInventoryItem.baseDiscountPct,
				SPInventoryItem.baseDiscountID,
				SPInventoryItem.baseDiscountSeq,
				DiscountLineFields.discountsAppliedToLine,
				DiscountLineFields.manualDisc,
				DiscountLineFields.manualPrice,
				DiscountLineFields.lineType,
				DiscountLineFields.isFree,
				DiscountLineFields.calculateDiscountsOnImport,
				DiscountLineFields.automaticDiscountsDisabled,
				DiscountLineFields.skipLineDiscounts>(cache, row),
			row.BaseDiscountID,
			price,
			row.Qty * price,
			row.Qty,
			location?.LocationID,
			customer?.BAccountID,
			info.CuryID,
			Base.Accessinfo?.BusinessDate ?? DateTime.Now.Date, null,
			row.InventoryID,
			false);
	}

}
