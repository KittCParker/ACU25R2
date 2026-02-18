using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.AR.GraphExtensions;
using PX.Objects.CM;
using PX.Objects.Common;
using PX.Objects.CR;
using PX.Objects.CR.Extensions;
using PX.Objects.CS;
using PX.Objects.Portals.SP.DAC;
using PX.Objects.Portals.SP.Extensions;
using PX.Objects.SO;
using PX.SP;
using static PX.Data.PXUIFieldAttribute;
using static PX.Objects.CS.SharedRecordAttribute;
using static PX.Objects.Portals.SP.DAC.SPCheckoutWizardStep;
using static PX.Objects.Portals.SP.SPOrdersHelpers;
using static PX.Objects.SO.SOOrderEntry;

namespace PX.Objects.Portals;

#nullable disable
public class SPSOShipComplete
{
	public class ListAttribute : PXStringListAttribute
	{
		public ListAttribute() : base(
			new[]
			{
				Pair(ShipComplete, SPMessages.ShipComplete),
				Pair(BackOrderAllowed, SPMessages.BackOrderAllowed),
				Pair(CancelRemainder, SPMessages.CancelRemainder),
			})
		{ }
	}

	public const string ShipComplete = "C";
	public const string BackOrderAllowed = "B";
	public const string CancelRemainder = "L";

	public class shipComplete : PX.Data.BQL.BqlString.Constant<shipComplete>
	{
		public shipComplete() : base(ShipComplete) {; }
	}

	public class backOrderAllowed : PX.Data.BQL.BqlString.Constant<backOrderAllowed>
	{
		public backOrderAllowed() : base(BackOrderAllowed) {; }
	}

	public class cancelRemainder : PX.Data.BQL.BqlString.Constant<cancelRemainder>
	{
		public cancelRemainder() : base(CancelRemainder) {; }
	}
}

public class SPCheckoutMaint : SOOrderEntry
{
	protected override void SOOrder_PaymentMethodID_FieldUpdated(PXCache sender, PXFieldUpdatedEventArgs e)
	{
		// Prevent defaulting of pMInstanceID in parent's method
	}

	public override void Clear(PXClearOption option)
	{
		// Do nothing -- prevent clearing of graph after Long Operation
	}

	public override int ExecuteInsert(string viewName, IDictionary values, params object[] parameters)
	{
		if (viewName == PrimaryView && Views[PrimaryView].Cache.Current != null)
		{
			return 1; // We don't need to insert new document as we already have one
		}

		return base.ExecuteInsert(viewName, values, parameters);
	}
}

public class SPCheckoutMaintPMExt : SPPayMethodsExt<SPCheckoutMaint>
{
	public static bool IsActive()
	{
		return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
	}
}
[PXHidden]
[PXBreakInheritance]
[PXProjection(typeof(Select<SOOrder, Where<True, Equal<True>>, OrderBy<Desc<SOOrder.lastModifiedDateTime>>>), Persistent = false)]
public class LastSOOrder : PXBqlTable, IBqlTable
{

	public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }
	protected String _OrderType;


	[PXDBString(2, BqlField = typeof(SOOrder.orderType))]

	public virtual String OrderType
	{
		get
		{

			return this._OrderType;
		}
		set
		{
			this._OrderType = value;
		}
	}

	public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
	protected DateTime? _LastModifiedDateTime;
	[PXDBDateAttribute(BqlField = typeof(SOOrder.lastModifiedDateTime))]
	public virtual DateTime? LastModifiedDateTime
	{
		get
		{
			return this._LastModifiedDateTime;
		}
		set
		{
			this._LastModifiedDateTime = value;
		}
	}
}

public class SPCheckoutMaintExt : SPInventoryItemExt<SPCheckoutMaint, SOOrder>
{
	protected int MAX_LAST_USER_ORDERS = 100;
	protected int MAX_LAST_OPTIONS = 100;

	public static bool IsActive()
	{
		return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>() && PortalHelper.IsPortalContext();
	}

	#region Select

	public SelectFrom<Location>
		.Where<Location.bAccountID.IsEqual<SOOrder.customerID.FromCurrent>
		.And<MatchWithBranch<Location.cBranchID>>>.View.ReadOnly CustomerLocations;

	public SelectFrom<SOOrderType>
		.Where<SOOrderType.orderType.IsEqual<SPPortal.defaultOrderType.FromCurrent>>.View OrderType;

	public SelectFrom<CustomerPaymentMethod>
		.Where<CustomerPaymentMethod.pMInstanceID.IsEqual<SOOrder.pMInstanceID.FromCurrent>>
		.View.ReadOnly SelectedPaymentMethod;

	public SelectFrom<SPInventoryItem>
		.InnerJoin<SOLine>.On<SOLine.inventoryID.IsEqual<SPInventoryItem.inventoryID>>
		.View.ReadOnly OrderedItems;
	protected virtual IEnumerable orderedItems()
	{
		var delegateResult = new PXDelegateResult() { IsResultFiltered = true, IsResultTruncated = true, IsResultSorted = true };
		var sOLines = Base.Transactions.View.SelectWithViewContext().RowCast<SOLine>();

		foreach (var sOLine in sOLines)
		{
			var inventoryItem = OrderedItems.Cache.Locate(new SPInventoryItem { InventoryID = sOLine.InventoryID }) as SPInventoryItem;
			delegateResult.Add(new PXResult<SPInventoryItem, SOLine>(inventoryItem, sOLine));
		}

		return delegateResult;
	}


	public PXFilter<SPCheckoutWizard> CheckoutWizard;
	public PXFilter<SPShippingAddressSection> ShippingAddressSection;
	public PXFilter<SPBillingAddressSection> BillingAddressSection;
	public PXFilter<SPPaymentMethodSection> PaymentMethodSection;

	public PXFilter<SPLocationShippingAddress> LocationShippingAddress;
	public PXFilter<SPLocationBillingAddress> LocationBillingAddress;


	#region RecentShippingAddresses
	public SelectFrom<SPShippingAddress>.View.ReadOnly RecentShippingAddresses;

	protected virtual IEnumerable recentShippingAddresses()
	{
		var addresses = new OrderedDictionary();

		var locationAddress = LocationShippingAddress.SelectSingle();
		if (locationAddress != null)
		{
			addresses.Add($"{locationAddress.Address}{locationAddress.Contact}", locationAddress);
		}

		var orders = SelectFrom<SOOrder>
			.InnerJoin<SOShippingContact>
				.On<SOShippingContact.contactID.IsEqual<SOOrder.shipContactID>>
			.InnerJoin<SOShippingAddress>
				.On<SOShippingAddress.addressID.IsEqual<SOOrder.shipAddressID>>
			.Where<SOOrder.customerID.IsEqual<SOOrder.customerID.FromCurrent>
				.And<SOOrder.createdByID.IsEqual<AccessInfo.userID.FromCurrent>>>
			.AggregateTo<GroupBy<SOOrder.shipAddressID, GroupBy<SOOrder.shipContactID>>>
			.OrderBy<SOOrder.createdDateTime.Desc>
			.View.ReadOnly.SelectWindowed(Base, 0, MAX_LAST_USER_ORDERS);

		foreach (PXResult<SOOrder, SOShippingContact, SOShippingAddress> it in orders)
		{
			SOOrder order = it;
			SOShippingAddress address = it;
			SOShippingContact contact = it;

			var shipAddress = new SPShippingAddress()
			{
				Address = MakeAddressStringFrom(address),
				Contact = MakeContactStringFrom(contact),
				OrderNbr = order.OrderNbr,
				OrderType = order.OrderType,
			};

			var signature = $"{shipAddress.Address}{shipAddress.Contact}";
			if (addresses.Contains(signature))
			{
				continue;
			}

			addresses.Add(signature, shipAddress);

			if (addresses.Count >= MAX_LAST_OPTIONS)
			{
				break;
			}
		}

		return addresses.Values;
	}
	#endregion

	#region RecentBillingAddresses
	public SelectFrom<SPBillingAddress>.View.ReadOnly RecentBillingAddresses;

	protected virtual IEnumerable recentBillingAddresses()
	{
		var addresses = new OrderedDictionary();

		var locationAddress = LocationBillingAddress.SelectSingle();
		if (locationAddress != null)
		{
			addresses.Add($"{locationAddress.Address}{locationAddress.Contact}", locationAddress);
		}

		var orders = SelectFrom<SOOrder>
			.InnerJoin<SOBillingContact>
				.On<SOBillingContact.contactID.IsEqual<SOOrder.billContactID>>
			.InnerJoin<SOBillingAddress>
				.On<SOBillingAddress.addressID.IsEqual<SOOrder.billAddressID>>
			.Where<SOOrder.customerID.IsEqual<SOOrder.customerID.FromCurrent>
				.And<SOOrder.createdByID.IsEqual<AccessInfo.userID.FromCurrent>>>
			.AggregateTo<GroupBy<SOOrder.billAddressID, GroupBy<SOOrder.billContactID>>>
			.OrderBy<SOOrder.createdDateTime.Desc>
			.View.ReadOnly.SelectWindowed(Base, 0, MAX_LAST_USER_ORDERS);

		foreach (PXResult<SOOrder, SOBillingContact, SOBillingAddress> it in orders)
		{
			SOOrder order = it;
			SOBillingAddress address = it;
			SOBillingContact contact = it;

			var billAddress = new SPBillingAddress()
			{
				Address = MakeAddressStringFrom(address),
				Contact = MakeContactStringFrom(contact),
				OrderNbr = order.OrderNbr,
				OrderType = order.OrderType,
			};

			var signature = $"{billAddress.Address}{billAddress.Contact}";
			if (addresses.Contains(signature))
			{
				continue;
			}

			addresses.Add(signature, billAddress);

			if (addresses.Count >= MAX_LAST_OPTIONS)
			{
				break;
			}
		}

		return addresses.Values;
	}
	#endregion

	#endregion

	#region Actions

	public PXAction<SOOrder> placeOrder;
	[PXUIField(DisplayName = "Place Order", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
	[PXButton]
	public virtual IEnumerable PlaceOrder(PXAdapter adapter)
	{
		SOOrder order = Base.Document.Current;
		Base.Document.Cache.SetValueExt<SOOrder.curyControlTotal>(order, order.CuryOrderTotal);
		Base.Document.Cache.Update(order);

		var paymentNeeded =
			Base.Document.Current.PMInstanceID != null &&
			Base.Document.Current.CuryUnpaidBalance != 0;

		if (paymentNeeded && Base.Document.Current.CashAccountID == null)
		{
			throw new PXException(SPMessages.PaymentError); // show user-friendly error message  
		}

		// We save new address only on placing order
		PrepareShippingInfo();
		PrepareBillingInfo();

		Base.Actions.PressSave();

		SPCheckoutMaint procGraph = Base.Clone<SPCheckoutMaint>();
		PXLongOperation.StartOperation(Base, () =>
		{
			SPCheckoutMaintExt ext = procGraph.GetExtension<SPCheckoutMaintExt>();
			ext.DoPlaceOrder(paymentNeeded);
		});
		return adapter.Get();
	}

	private void PrepareShippingInfo()
	{
		if (ShippingAddressSection.Current.IsEdited == true)
		{
			var currentShippingAddress = Base.Shipping_Address.Current;
			if (currentShippingAddress != null)
			{
				currentShippingAddress = (SOShippingAddress)Base.Shipping_Address.Cache.CreateCopy(currentShippingAddress);
				currentShippingAddress.AddressID = null;
				currentShippingAddress.RevisionID = 0;
				currentShippingAddress = Base.Shipping_Address.Insert(currentShippingAddress);
				Base.Document.Current.ShipAddressID = currentShippingAddress.AddressID;

				var currentShippingContact = Base.Shipping_Contact.Current;
				currentShippingContact = (SOShippingContact)Base.Shipping_Contact.Cache.CreateCopy(currentShippingContact);
				currentShippingContact.ContactID = null;
				currentShippingContact.RevisionID = 0;
				currentShippingContact = Base.Shipping_Contact.Insert(currentShippingContact);
				Base.Document.Current.ShipContactID = currentShippingContact.ContactID;
			}
		}
	}

	private void PrepareBillingInfo()
	{

		var billingSection = BillingAddressSection.Current;

		if ((ShippingAddressSection.Current.IsEdited == true && billingSection.SameAsShipping == true)
			|| billingSection.IsEdited == true)
		{
			if (ShippingAddressSection.Current.IsEdited == true && billingSection.SameAsShipping == true)
			{
				CloneShippingAddressToBilling();
				CloneShippingContactToBilling();
			}

			var currentBillingAddress = Base.Billing_Address.Current;
			currentBillingAddress = (SOBillingAddress)Base.Billing_Address.Cache.CreateCopy(currentBillingAddress);
			currentBillingAddress.AddressID = null;
			currentBillingAddress.RevisionID = 0;
			currentBillingAddress = Base.Billing_Address.Insert(currentBillingAddress);
			Base.Document.Current.BillAddressID = currentBillingAddress.AddressID;

			var currentBillingContact = Base.Billing_Contact.Current;
			currentBillingContact = (SOBillingContact)Base.Billing_Contact.Cache.CreateCopy(currentBillingContact);
			currentBillingContact.ContactID = null;
			currentBillingContact.RevisionID = 0;
			currentBillingContact = Base.Billing_Contact.Insert(currentBillingContact);
			Base.Document.Current.BillContactID = currentBillingContact.ContactID;

		}
	}
	

	protected virtual void DoPlaceOrder(bool withPayment)
	{
		try
		{
			SPPayInvoiceMaint payGraph = withPayment ? PXGraph.CreateInstance<SPPayInvoiceMaint>() : null;
			ARPaymentEntryPaymentTransaction payExt = payGraph?.GetExtension<ARPaymentEntryPaymentTransaction>();

			if (payGraph != null)
			{
				OnCreatePayment(payGraph);
			}

			using (var tr = new PXTransactionScope())
			{
				OnPersistOrder();
				tr.Complete();
			}

			if (payGraph?.Document.Current != null)
			{
				OnCapturePayment(payGraph);
			}
		}
		catch
		{
			throw new PXException(SPMessages.PaymentError); // show user-friendly error message
		}

		SPOrderMaint graph = PXGraph.CreateInstance<SPOrderMaint>();
		graph.Document.Current = Base.Document.Current;
		PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.Same);
	}

	protected virtual void OnPersistOrder()
	{
		Base.Actions.PressSave();
		var inventoryExt = Base.GetExtension<SPCheckoutMaintInventoryExt>();
		inventoryExt.RemoveFromCart(true);
	}

	protected virtual void OnCreatePayment(SPPayInvoiceMaint graph)
	{
		ARPayment payment = graph.CreateCCPayment(null, Base.Document.Current.CuryID);
		payment.PaymentMethodID = Base.Document.Current.PaymentMethodID;
		payment.PMInstanceID = Base.Document.Current.PMInstanceID;
		payment.CashAccountID = Base.Document.Current.CashAccountID;
		payment.CuryOrigDocAmt = Base.Document.Current.CuryUnpaidBalance;
		graph.Document.Update(payment);
		var ccproc = graph.GetExtension<ARPaymentEntryPaymentTransaction>();
		if (ccproc.CanAuthorize())
		{
			ccproc.authorizeCCPayment.Press();
		}
		else
		{
			graph.Save.Press();
		}

		SOAdjust adj = Base.Adjustments.Cache.CreateInstance() as SOAdjust;
		adj.AdjgRefNbr = payment.RefNbr;
		adj.AdjgDocType = payment.DocType;
		adj = PXCache<SOAdjust>.CreateCopy(Base.Adjustments.Insert(adj));
		adj.CuryAdjdAmt = Base.Document.Current.CuryUnpaidBalance;
		Base.Adjustments.Update(adj);
	}

	protected virtual void OnCapturePayment(SPPayInvoiceMaint graph)
	{
		ARPayment payment = graph.Document.Search<ARPayment.refNbr>(graph.Document.Current.RefNbr, graph.Document.Current.DocType);
		if (payment.Released == true) return;
		var ccproc = graph.GetExtension<ARPaymentEntryPaymentTransaction>();
		if (ccproc.CanCapture())
		{
			ccproc.captureCCPayment.Press();
		}
	}

	protected virtual void EnterEditingMode(SPCheckoutWizardStep step)
	{
		CheckoutWizard.Current.CurrentStep = step;
		CheckoutWizard.Current.EditingMode = true;
	}

	protected virtual void ExitEditingMode()
	{
		CheckoutWizard.Current.EditingMode = false;
	}

	public PXAction<SPCheckoutWizard> changeCustomerLocation;
	[PXUIField(DisplayName = "Change", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
	[PXButton]
	public virtual void ChangeCustomerLocation()
	{
		EnterEditingMode(FillingCustomerLocation);
	}

	public PXAction<SPCheckoutWizard> changeShippingAddress;
	[PXUIField(DisplayName = "Change", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
	[PXButton]
	public virtual void ChangeShippingAddress()
	{
		EnterEditingMode(FillingShippingAddress);
	}

	public PXAction<SPCheckoutWizard> changeBillingAddress;
	[PXUIField(DisplayName = "Change", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
	[PXButton]
	public virtual void ChangeBillingAddress()
	{
		EnterEditingMode(FillingBillingAddress);
	}

	public PXAction<SPCheckoutWizard> changeShippingInformation;
	[PXUIField(DisplayName = "Change", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
	[PXButton]
	public virtual void ChangeShippingInformation()
	{
		EnterEditingMode(FillingShippingInformation);
	}

	public PXAction<SPCheckoutWizard> changePaymentMethod;
	[PXUIField(DisplayName = "Change", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
	[PXButton]
	public virtual void ChangePaymentMethod()
	{
		EnterEditingMode(FillingPaymentMethod);
	}

	public PXAction<SPCheckoutWizard> continueCustomerLocation;
	[PXUIField(DisplayName = "Continue", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
	[PXButton]
	public virtual void ContinueCustomerLocation()
	{
		ExitEditingMode();
	}

	public PXAction<SPCheckoutWizard> continueShippingAddress;
	[PXUIField(DisplayName = "Continue", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
	[PXButton]
	public virtual IEnumerable ContinueShippingAddress(PXAdapter adapter)
	{
		ExitEditingMode();
		return UpdateShippingAddress(adapter);
	}

	public PXAction<SPCheckoutWizard> continueBillingAddress;
	[PXUIField(DisplayName = "Continue", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
	[PXButton]
	public virtual IEnumerable ContinueBillingAddress(PXAdapter adapter)
	{
		ExitEditingMode();
		return UpdateBillingAddress(adapter);
	}

	public PXAction<SPCheckoutWizard> continueShippingInformation;
	[PXUIField(DisplayName = "Continue", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
	[PXButton]
	public virtual void ContinueShippingInformation()
	{
		ExitEditingMode();
	}

	public PXAction<SPCheckoutWizard> continuePaymentMethod;
	[PXUIField(DisplayName = "Continue", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
	[PXButton]
	public virtual void ContinuePaymentMethod()
	{
		ExitEditingMode();
	}


	public PXAction<SPShippingAddressSection> updateShippingAddress;
	[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
	[PXButton]
	public virtual IEnumerable UpdateShippingAddress(PXAdapter adapter)
	{
		UpdateShippingAddressInSO(Base.Document.Current);
		UpdateBillingAddressInSO(Base.Document.Current); // it may be affected if "same as" is checked
		return adapter.Get();
	}

	public PXAction<SPBillingAddressSection> updateBillingAddress;
	[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
	[PXButton]
	public virtual IEnumerable UpdateBillingAddress(PXAdapter adapter)
	{
		// TODO: the Acuminator error is cause by calls to DefaultRecord -- sort it out
		UpdateBillingAddressInSO(Base.Document.Current);
		return adapter.Get();
	}

	public PXAction<SPPaymentMethodSection> updatePaymentMethod;
	[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
	[PXButton]
	public virtual void UpdatePaymentMethod()
	{
		var paymentMethod = SelectedPaymentMethod.SelectSingle();
		SelectedPaymentMethod.Cache.SetStatus(paymentMethod, PXEntryStatus.Held);
	}

	#endregion

	#region Events

	protected void _(Events.RowInserted<SOOrder> e)
	{
		var order = PXCache<SOOrder>.CreateCopy(e.Row);
		order.CustomerID = Base.Accessinfo.BAccountID;
		e.Cache.SetDefaultExt<SOOrder.paymentMethodID>(order);
		e.Cache.SetDefaultExt<SOOrder.pMInstanceID>(order);
		if (order.CustomerLocationID != null)
		{
			e.Cache.SetValueExt<SPOrderExt.customerLocationIDList>(order, order.CustomerLocationID);
		}
		Base.Document.Update(order);

		var inventoryExt = Base.GetExtension<SPCheckoutMaintInventoryExt>();
		if (inventoryExt == null) return;

		inventoryExt.UpdateCurrencyInfo();
		var portal = Portal.Current;
		foreach (SPInventoryItem item in inventoryExt.FetchItems(FetchItemsSource.Cart, true))
		{
			SOLine soline = Base.Transactions.Cache.CreateInstance() as SOLine;
			soline.InventoryID = item.InventoryID;
			soline.Qty = item.Qty;
			soline.UOM = item.UOM;
			soline.CuryUnitPrice = item.CuryUnitPrice;
			soline.SiteID = item.SiteId;
			soline.BranchID = portal.DefaultBranchID;

			using (new PXReadBranchRestrictedScope())
			{
				soline = Base.Transactions.Cache.Insert(soline) as SOLine;
				OrderedItems.Cache.SetStatus(item, PXEntryStatus.Held);
			}
		}

		order = PXCache<SOOrder>.CreateCopy(Base.Document.Current);
		order.Status = SOOrderStatus.Open;
		order.CuryControlTotal = order.CuryOrderTotal;
		Base.Document.Update(order);

		try
		{
			Base.CalculateFreight(new PXAdapter(OrderedItems));
		}
		catch (PXException ex)
		{
			SetWarning<SOOrder.curyFreightAmt>(e.Cache, e.Row, ex.Message);
		}

		RefreshCarrierRates();
	}


	/// <summary>
	/// Calculate Carrier rates for filtering items 
	/// </summary>
	private void RefreshCarrierRates()
	{
		// We calculate carrier rates in isolated graph to avoid
		// unnecessary updates of the SOOrder 
		var cloneGraph = Base.Clone();
		cloneGraph.FindImplementation<CarrierRates>().UpdateRates();
		if (cloneGraph.Caches[typeof(SOCarrierRate)].Cached != null)
		{
			var baseGraph = Base.Caches[typeof(SOCarrierRate)];
			foreach (SOCarrierRate it in cloneGraph.Caches[typeof(SOCarrierRate)].Cached)
			{
				if (it.Amount > 0)
				{
					baseGraph.Insert(it);
				}
			}
		}
	}

	protected void _(Events.RowSelected<SOOrder> e)
	{
		SOOrder order = e?.Row;
		if (order == null)
		{
			return;
		}
		SOOrderType orderType = OrderType.Select();

		SetRequired<SOOrder.customerOrderNbr>(e.Cache, orderType.CustomerOrderIsRequired == true);
		SetVisible<SOOrder.useCustomerAccount>(e.Cache, e.Row, order.UseCustomerAccount == true);
		SetVisible<SPOrderExt.customerLocationIDList>(e.Cache, e.Row, CustomerLocations.Select().Count > 1);

		UpdateWizard();

		FillLocationList(e);
		FillShipViaList(e);
	}

	private void FillLocationList(Events.RowSelected<SOOrder> e)
	{
		var locations = PXSelectorAttribute.SelectAll<SOOrder.customerLocationID>(e.Cache, e.Row).Select(x => (Location)x);

		PXIntListAttribute.SetList<SPOrderExt.customerLocationIDList>(
			e.Cache,
			e.Row,
			locations.Select(x => x.LocationID.Value).ToArray(),
			locations.Select(x => x.LocationCD).ToArray());
	}

	private void FillShipViaList(Events.RowSelected<SOOrder> e)
	{
		var l = new List<(string Id, string Descr)>();
		if (Base.Caches[typeof(SOCarrierRate)].Cached != null)
		{
			foreach (SOCarrierRate it in Base.Caches[typeof(SOCarrierRate)].Cached)
			{
				l.Add((it.Method, $"{it.Description} - {CurrencyCollection.GetCurrency(Base.Document.Current.CuryID)?.CurySymbol}{it.Amount}"));
			}
		}
		PXStringListAttribute.SetList<SOOrder.shipVia>(
			e.Cache,
			e.Row,
			l.Select(x => x.Id).ToArray(),
			l.Select(x => x.Descr).ToArray());
	}

	protected void _(Events.FieldUpdated<SPOrderExt.customerLocationIDList> e)
	{
		SOOrder order = e.Row as SOOrder;
		if (!e.NewValue.Equals(order.CustomerLocationID))
		{
			Base.Document.SetValueExt<SOOrder.customerLocationID>((SOOrder)e.Row, e.NewValue);
		}
	}

	protected void _(Events.FieldUpdated<SOOrder.customerLocationID> e)
	{
		SOOrder order = e.Row as SOOrder;
		Base.Document.SetValueExt<SPOrderExt.customerLocationIDList>((SOOrder)e.Row, e.NewValue);
		try
		{
			DefaultRecord<SOOrder.billAddressID>(e.Cache, e.Row);
			DefaultRecord<SOOrder.billContactID>(e.Cache, e.Row);
		}
		catch (SharedRecordMissingException)
		{
			// TODO: mark billing address as old and don't show it
		}

		StoreLocationBillingAddress();
		StoreLocationShippingAddress();
	}

	protected void _(Events.FieldUpdated<SOOrder.shipVia> e)
	{
		if (e.NewValue == null)
		{
			return;
		}

		try
		{
			// Invoking CalculateFreight Action (no need to enumerate result)
			Base.CalculateFreight(new PXAdapter(OrderedItems));
		}
		catch (PXException)
		{
			// This logic is transferred as-is from legacy Portal (see SP.Objects.IN.SOOrderEntryExt.SOOrder_ShipVia_FieldUpdated())
			var row = e.Row as SOOrder;
			row.FreightCost = 0;
			PXResultset<SOLine> res = Base.Transactions.Select();
			FreightCalculator fc = Base.CreateFreightCalculator();
			fc.CalcFreight<SOOrder, SOOrder.curyFreightCost, SOOrder.curyFreightAmt>(e.Cache, row, res.Count);
			SetWarning<SOOrder.curyFreightAmt>(e.Cache, row, SO.Messages.AtleastOnePackageIsRequired);
		}
	}

	#endregion


	protected virtual void StoreLocationShippingAddress()
	{
		SOShippingContact shippingContact = Base.Shipping_Contact.Select();
		SOShippingAddress shippingAddress = Base.Shipping_Address.Select();

		if (shippingContact == null || shippingAddress == null) return;

		var locationShippingAddress = new SPLocationShippingAddress()
		{
			Address = MakeAddressStringFrom(shippingAddress),
			Contact = MakeContactStringFrom(shippingContact),
			IsEdited = false
		};
		LocationShippingAddress.Current = locationShippingAddress;
		LocationShippingAddress.Cache.Update(locationShippingAddress);

		shippingContact.IsDefaultContact = false;
		Base.Caches[typeof(SOShippingContact)].Update(shippingContact);

		shippingAddress.IsDefaultAddress = false;
		Base.Caches[typeof(SOShippingAddress)].Update(shippingAddress);

		var section = ShippingAddressSection.Current;
		section.Contact = locationShippingAddress.Contact;
		section.Address = locationShippingAddress.Address;
		section.OrderNbr = "";
		section.OrderType = "";
		section.IsEdited = false;
		ShippingAddressSection.Cache.SetStatus(section, PXEntryStatus.Updated);
	}

	protected virtual void StoreLocationBillingAddress()
	{
		// TODO: This legacy code works, but should be rewritten - some parts seem to be redundant

		SOBillingContact billingContact = Base.Billing_Contact.Select();
		SOBillingAddress billingAddress = Base.Billing_Address.Select();

		billingContact.IsDefaultContact = false;
		Base.Caches[typeof(SOBillingContact)].Update(billingContact);

		billingAddress.IsDefaultAddress = false;
		Base.Caches[typeof(SOBillingAddress)].Update(billingAddress);

		billingContact = Base.Billing_Contact.Select();
		billingAddress = Base.Billing_Address.Select();

		if (billingContact == null || billingAddress == null) return;

		var locationBillingAddress = new SPLocationBillingAddress()
		{
			Address = MakeAddressStringFrom(billingAddress),
			Contact = MakeContactStringFrom(billingContact),
			IsEdited = false,
		};
		LocationBillingAddress.Current = locationBillingAddress;
		LocationBillingAddress.Cache.Update(locationBillingAddress);

		billingContact.IsDefaultContact = false;
		Base.Caches[typeof(SOBillingContact)].Update(billingContact);

		billingAddress.IsDefaultAddress = false;
		Base.Caches[typeof(SOBillingAddress)].Update(billingAddress);

		var section = BillingAddressSection.Current;
		section.Contact = locationBillingAddress.Contact;
		section.Address = locationBillingAddress.Address;
		section.OrderNbr = "";
		section.OrderType = "";
		section.IsEdited = false;
		section.SameAsShipping = true;
		BillingAddressSection.Cache.SetStatus(section, PXEntryStatus.Updated);
	}

	protected void UpdateShippingAddressInSO(SOOrder order)
	{
		// 3 different cases:
		// -- default address (from location)
		// -- address from a previos SO
		// -- new (edited) address

		SOShippingContact shippingContact = Base.Shipping_Contact.Select();
		SOShippingAddress shippingAddress = Base.Shipping_Address.Select();

		var section = ShippingAddressSection.Current;

		if (section.IsEdited == true) return; // set up already

		if (string.IsNullOrEmpty(section.OrderNbr))
		{
			shippingContact.IsDefaultContact = true;
			shippingAddress.IsDefaultAddress = true;
			return;
		}

		SOShippingAddress originalAddress = SelectFrom<SOShippingAddress>
			.InnerJoin<SOOrder>.On<SOShippingAddress.addressID.IsEqual<SOOrder.shipAddressID>>
			.Where<SOOrder.orderNbr.IsEqual<SPShippingAddressSection.orderNbr.FromCurrent>
				.And<SOOrder.orderType.IsEqual<SPShippingAddressSection.orderType.FromCurrent>>>
			.View.ReadOnly.SelectSingleBound(Base, null, null);

		SOShippingContact originalContact = SelectFrom<SOShippingContact>
			.InnerJoin<SOOrder>.On<SOShippingContact.contactID.IsEqual<SOOrder.shipContactID>>
			.Where<SOOrder.orderNbr.IsEqual<SPShippingAddressSection.orderNbr.FromCurrent>
				.And<SOOrder.orderType.IsEqual<SPShippingAddressSection.orderType.FromCurrent>>>
			.View.ReadOnly.SelectSingleBound(Base, null, null);

		Base.Document.Cache.SetValueExt<SOOrder.shipAddressID>(order, originalAddress.AddressID);
		Base.Document.Cache.SetValueExt<SOOrder.shipContactID>(order, originalContact.ContactID);
	}

	protected void UpdateBillingAddressInSO(SOOrder order)
	{
		// 4 different cases:
		// -- same as shipping
		//    --- subcases: existing, from location, from edited
		// -- default address (from location)
		// -- address from a previos SO
		// -- new (edited) address

		SOBillingContact billingContact = Base.Billing_Contact.Select();
		SOBillingAddress billingAddress = Base.Billing_Address.Select();

		var shippingSection = ShippingAddressSection.Current;
		var billingSection = BillingAddressSection.Current;

		if (billingSection.IsEdited == true) return; // set up already

		if (billingSection.SameAsShipping == true)
		{
			if (shippingSection.IsEdited == true)
			{
				CloneShippingAddressToBilling();
				CloneShippingContactToBilling();
			}
			else if (order.ShipAddressID > 0 && order.ShipContactID > 0)
			{
				Base.Document.Cache.SetValueExt<SOOrder.billAddressID>(order, order.ShipAddressID);
				Base.Document.Cache.SetValueExt<SOOrder.billContactID>(order, order.ShipContactID);
			}
			else // from location
			{
				DefaultRecord<SOOrder.shipAddressID>(Base.Document.Cache, order);
				DefaultRecord<SOOrder.shipContactID>(Base.Document.Cache, order);
				Base.Shipping_Contact.Current = Base.Shipping_Contact.Select();

				// Note: defaulting works differently for contact and adress
				Base.Document.Cache.SetValueExt<SOOrder.billContactID>(order, order.ShipContactID);
				CloneShippingAddressToBilling();
			}
			return;
		}

		if (string.IsNullOrEmpty(billingSection.OrderNbr))
		{
			billingContact.IsDefaultContact = true;
			billingAddress.IsDefaultAddress = true;
			return;
		}

		// Copy from existing order (billingSection.OrderNbr)
		SOBillingAddress originalAddress = SelectFrom<SOBillingAddress>
			.InnerJoin<SOOrder>.On<SOBillingAddress.addressID.IsEqual<SOOrder.billAddressID>>
			.Where<SOOrder.orderNbr.IsEqual<SPBillingAddressSection.orderNbr.FromCurrent>
				.And<SOOrder.orderType.IsEqual<SPBillingAddressSection.orderType.FromCurrent>>>
			.View.ReadOnly.SelectSingleBound(Base, null, null);

		SOBillingContact originalContact = SelectFrom<SOBillingContact>
			.InnerJoin<SOOrder>.On<SOBillingContact.contactID.IsEqual<SOOrder.billContactID>>
			.Where<SOOrder.orderNbr.IsEqual<SPBillingAddressSection.orderNbr.FromCurrent>
				.And<SOOrder.orderType.IsEqual<SPBillingAddressSection.orderType.FromCurrent>>>
			.View.ReadOnly.SelectSingleBound(Base, null, null);

		Base.Document.Cache.SetValueExt<SOOrder.billAddressID>(order, originalAddress.AddressID);
		Base.Document.Cache.SetValueExt<SOOrder.billContactID>(order, originalContact.ContactID);
	}

	protected void CloneShippingContactToBilling()
	{
		foreach (var field in Base.Caches[typeof(SOBillingContact)].BqlFields)
		{
			var fieldName = field.Name.ToLower();
			if (fieldName == nameof(SOBillingContact.ContactID).ToLower()) continue;
			if (fieldName == nameof(SOBillingContact.NoteID).ToLower()) continue;
			if (fieldName == nameof(SOBillingContact.tstamp).ToLower()) continue;
			if (fieldName == nameof(SOBillingContact.OverrideContact).ToLower()) continue;
			if (fieldName == nameof(SOBillingContact.IsDefaultContact).ToLower()) continue;

			var val = Base.Caches[typeof(SOShippingContact)].GetValueExt(Base.Shipping_Contact.Current, field.Name) as PXFieldState;
			if (val == null) continue;

			Base.Caches[typeof(SOBillingContact)].SetValueExt(Base.Billing_Contact.Current, field.Name, val.Value);
		}
	}

	protected void CloneShippingAddressToBilling()
	{
		foreach (var field in Base.Caches[typeof(SOBillingAddress)].BqlFields)
		{
			var fieldName = field.Name.ToLower();
			if (fieldName == nameof(SOBillingAddress.AddressID).ToLower()) continue;
			if (fieldName == nameof(SOBillingAddress.NoteID).ToLower()) continue;
			if (fieldName == nameof(SOBillingAddress.tstamp).ToLower()) continue;
			if (fieldName == nameof(SOBillingAddress.OverrideAddress).ToLower()) continue;
			if (fieldName == nameof(SOBillingAddress.IsDefaultAddress).ToLower()) continue;

			var val = Base.Caches[typeof(SOShippingAddress)].GetValueExt(Base.Shipping_Address.Current, field.Name) as PXFieldState;
			if (val == null) continue;

			Base.Caches[typeof(SOBillingAddress)].SetValueExt(Base.Billing_Address.Current, field.Name, val.Value);
		}
	}

	#region CacheAttached

	[PXMergeAttributes(Method = MergeMethod.Replace)]
	[PXUIField(DisplayName = "Ship Via")]
	[PXDBString]
	[PXStringList]
	[PXDefault(typeof(Coalesce<
		Search<Location.cCarrierID,
			Where<Location.bAccountID, Equal<Current<SOOrder.customerID>>,
			And<Location.locationID, Equal<Current<SOOrder.customerLocationID>>,
			And<Current<SOOrder.behavior>, NotEqual<SOBehavior.bL>>>>>,
		Search<SOOrder.shipVia,
			Where<SOOrder.orderType, Equal<Current<SOOrder.orderType>>,
			And<SOOrder.createdByID, Equal<AccessInfo.userID.FromCurrent>,
				And<Not<Exists<SelectFrom<LastSOOrder>.Where<LastSOOrder.orderType.IsEqual<SOOrder.orderType.FromCurrent>
					.And<LastSOOrder.lastModifiedDateTime.IsGreater<SOOrder.lastModifiedDateTime>>
					>>>>>>>>),
		PersistingCheck = PXPersistingCheck.Nothing)]
	public void _(Events.CacheAttached<SOOrder.shipVia> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXDefault(typeof(Coalesce<
					Search<CustomerPaymentMethod.paymentMethodID,
						Where<CustomerPaymentMethod.isActive, Equal<True>,
							And<CustomerPaymentMethod.availableOnPortals, Equal<True>,
							And<CustomerPaymentMethod.isPortalDefault, Equal<True>,
							And<CustomerPaymentMethod.bAccountID, Equal<Current<SOOrder.customerID>>>>>>>,
					Search<SOOrder.paymentMethodID,
						Where<SOOrder.orderType, Equal<Current<SOOrder.orderType>>,
					And<SOOrder.createdByID, Equal<AccessInfo.userID.FromCurrent>,
						And<Not<Exists<SelectFrom<LastSOOrder>.Where<LastSOOrder.orderType.IsEqual<SOOrder.orderType.FromCurrent>
						.And<LastSOOrder.lastModifiedDateTime.IsGreater<SOOrder.lastModifiedDateTime>>>>>>>>>,
					Search<CustomerPaymentMethod.paymentMethodID,
					Where<CustomerPaymentMethod.isActive, Equal<True>,
						And<CustomerPaymentMethod.availableOnPortals, Equal<True>,
						And<CustomerPaymentMethod.bAccountID, Equal<Current<SOOrder.customerID>>>>>>>),
				PersistingCheck = PXPersistingCheck.Nothing)]
	public void _(Events.CacheAttached<SOOrder.paymentMethodID> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXDefault(typeof(Coalesce<
		Search<CustomerPaymentMethod.pMInstanceID,
			Where<CustomerPaymentMethod.isActive, Equal<True>,
			And<CustomerPaymentMethod.availableOnPortals, Equal<True>,
			And<CustomerPaymentMethod.isPortalDefault, Equal<True>,
			And<CustomerPaymentMethod.bAccountID, Equal<Current<SOOrder.customerID>>>>>>>,
		Search<SOOrder.pMInstanceID,
			Where<SOOrder.orderType, Equal<Current<SOOrder.orderType>>,
			And<SOOrder.createdByID, Equal<AccessInfo.userID.FromCurrent>,
				And<Not<Exists<SelectFrom<LastSOOrder>.Where<LastSOOrder.orderType.IsEqual<SOOrder.orderType.FromCurrent>
					.And<LastSOOrder.lastModifiedDateTime.IsGreater<SOOrder.lastModifiedDateTime>>>>>>>>>,
		Search<CustomerPaymentMethod.pMInstanceID,
			Where<CustomerPaymentMethod.isActive, Equal<True>,
			And<CustomerPaymentMethod.availableOnPortals, Equal<True>,
			And<CustomerPaymentMethod.bAccountID, Equal<Current<SOOrder.customerID>>>>>>>),
		PersistingCheck = PXPersistingCheck.Nothing)]
	public void _(Events.CacheAttached<SOOrder.pMInstanceID> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXUIField(DisplayName = "Order Quantity", IsReadOnly = true)]
	public void _(Events.CacheAttached<SOOrder.orderQty> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXUIField(DisplayName = "Subtotal", IsReadOnly = true)]
	[CuryText(typeof(SOOrder.curyID))]
	public void _(Events.CacheAttached<SOOrder.curyLineTotal> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXUIField(DisplayName = "Discount Total", IsReadOnly = true)]
	[CuryText(typeof(SOOrder.curyID))]
	public void _(Events.CacheAttached<SOOrder.curyDiscTot> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXUIField(DisplayName = "Freight Total", IsReadOnly = true)]
	[CuryText(typeof(SOOrder.curyID))]
	public void _(Events.CacheAttached<SOOrder.curyFreightAmt> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXUIField(DisplayName = "Tax Total", IsReadOnly = true)]
	[CuryText(typeof(SOOrder.curyID))]
	public void _(Events.CacheAttached<SOOrder.curyTaxTotal> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXUIField(DisplayName = "Order Total", IsReadOnly = true)]
	[CuryText(typeof(SOOrder.curyID))]
	public void _(Events.CacheAttached<SOOrder.curyOrderTotal> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXUIField(DisplayName = "Currency", IsReadOnly = true)]
	[PXDefault(typeof(Current<AccessInfo.baseCuryID>))]
	public void _(Events.CacheAttached<SOOrder.curyID> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXDefault(typeof(Current<AccessInfo.branchID>))]
	public void _(Events.CacheAttached<SOOrder.branchID> e) { }

	[PXMergeAttributes(Method = MergeMethod.Replace)]
	[PXUIField(DisplayName = "Shipping Preference", IsReadOnly = true)]

	[PXDBString(1, IsFixed = true)]
	[PXDefault(SPSOShipComplete.CancelRemainder)]
	[SPSOShipComplete.List()]
	public void _(Events.CacheAttached<SOOrder.shipComplete> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXUIField(DisplayName = "Location", Enabled = false)]
	public void _(Events.CacheAttached<SPOrderExt.customerLocationIDList> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXUIField(DisplayName = "Item Name", IsReadOnly = true)]
	public void _(Events.CacheAttached<SOLine.tranDesc> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[SPDBQuantity(typeof(SPInventoryItem.weightItem), typeof(SOLine.uOM), typeof(SOLine.baseOrderQty))]
	[PXUIField(DisplayName = "Quantity", IsReadOnly = true)]
	public void _(Events.CacheAttached<SOLine.orderQty> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXUIField(DisplayName = "Unit of Measure", IsReadOnly = true)]
	public void _(Events.CacheAttached<SOLine.uOM> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXUIField(DisplayName = "Price", IsReadOnly = true)]
	[CuryText(typeof(SOOrder.curyID))]
	public void _(Events.CacheAttached<SOLine.curyUnitPrice> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[CuryText(typeof(SOOrder.curyID))]
	public void _(Events.CacheAttached<SOLine.curyDiscAmt> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXUIField(DisplayName = "Discount", IsReadOnly = true)]
	public void _(Events.CacheAttached<SOLine.discPct> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[CuryText(typeof(SOOrder.curyID))]
	public void _(Events.CacheAttached<SOLine.curyExtPrice> e) { }

	[PXMergeAttributes(Method = MergeMethod.Merge)]
	[PXUIField(DisplayName = "Total Price", IsReadOnly = true)]
	[CuryText(typeof(SOOrder.curyID))]
	public void _(Events.CacheAttached<SOLine.curyLineAmt> e) { }

	#endregion

	private bool isFillingCustomerLocation
	{ get => CheckoutWizard.Current.CurrentStep == FillingCustomerLocation; }
	private bool isFillingShippingAddress
	{ get => CheckoutWizard.Current.CurrentStep == FillingShippingAddress; }
	private bool isFillingBillingAddress
	{ get => CheckoutWizard.Current.CurrentStep == FillingBillingAddress; }
	private bool isFillingShippingInformation
	{ get => CheckoutWizard.Current.CurrentStep == FillingShippingInformation; }
	private bool isFillingPaymentMethod
	{ get => CheckoutWizard.Current.CurrentStep == FillingPaymentMethod; }

	protected virtual void UpdateWizard()
	{
		foreach (string action in Base.Actions.Keys)
		{
			Base.Actions[action].SetVisible(false);
		}

		openCart.SetVisible(PXAccess.VerifyRights(typeof(SPInventoryCartMaint)));

		if (Base.Document.Current == null || Base.Document.Current.BillAddressID == null && Base.Document.Current.ShipAddressID == null)
		{
			// Premature initialization
			return;
		}

		CheckoutWizard.Current = CheckoutWizard.SelectSingle();
		var wizard = CheckoutWizard.Current;

		UpdateShippingAddressSection();
		UpdateBillingAddressSection();
		UpdateShippingInfoSection();
		UpdatePaymentMethodSection();

		var shippingAddressFilled = ShippingAddressSection.Current?.Address?.Length > 0 && ShippingAddressSection.Current?.Contact?.Length > 0;
		var billingAddressFilled = BillingAddressSection.Current?.SameAsShipping == true || BillingAddressSection.Current?.Address?.Length > 0 && BillingAddressSection.Current?.Contact?.Length > 0;
		var shippingInformationFilled = true;
		var paymentMethodFilled = true;

		if (wizard.CurrentStep == null || wizard.EditingMode != true)
		{
			wizard.EditingMode = true;
			// Move through steps 
			if (!shippingAddressFilled)
			{
				wizard.CurrentStep = FillingShippingAddress;
			}
			else if (!billingAddressFilled)
			{
				wizard.CurrentStep = FillingBillingAddress;
			}
			else if (!shippingInformationFilled)
			{
				wizard.CurrentStep = FillingShippingInformation;
			}
			else if (!paymentMethodFilled)
			{
				wizard.CurrentStep = FillingPaymentMethod;
			}
			else
			{
				wizard.CurrentStep = Filled;
				wizard.EditingMode = false;
			}
		}

		viewDetails.SetVisible(true);

		placeOrder.SetVisible(true);
		placeOrder.SetEnabled(shippingAddressFilled & billingAddressFilled & shippingInformationFilled & paymentMethodFilled);

		changeCustomerLocation.SetVisible(!isFillingCustomerLocation); // Customer location is always provided
		changeShippingAddress.SetVisible(!isFillingShippingAddress && shippingAddressFilled);
		changeBillingAddress.SetVisible(!isFillingBillingAddress && billingAddressFilled);
		changeShippingInformation.SetVisible(!isFillingShippingInformation && shippingInformationFilled);
		changePaymentMethod.SetVisible(!isFillingPaymentMethod && paymentMethodFilled);

		continueCustomerLocation.SetVisible(isFillingCustomerLocation);
		continueShippingAddress.SetVisible(isFillingShippingAddress);
		continueBillingAddress.SetVisible(isFillingBillingAddress);
		continueShippingInformation.SetVisible(isFillingShippingInformation);
		continuePaymentMethod.SetVisible(isFillingPaymentMethod);

		continueShippingAddress.SetEnabled(shippingAddressFilled);
		continueBillingAddress.SetEnabled(billingAddressFilled);
		continueShippingInformation.SetEnabled(shippingInformationFilled);

		SetEnabled<SPOrderExt.customerLocationIDList>(Base.Document.Cache, null, isFillingCustomerLocation);
	}

	protected virtual void UpdateShippingAddressSection()
	{
		if (Base.Shipping_Contact.Current is not null
			&& Base.Shipping_Address.Current is not null)
		{
			Base.Shipping_Contact.Current.IsDefaultContact = false;
			Base.Shipping_Address.Current.IsDefaultAddress = false;

			ShippingAddressSection.Current = ShippingAddressSection.SelectSingle(); // TODO: check if it's needed

			SetVisible<SOShippingContact.phone1>(Base.Shipping_Contact.Cache, null, isFillingShippingAddress);
			SetVisible<SOShippingContact.email>(Base.Shipping_Contact.Cache, null, isFillingShippingAddress);
			SetVisible<SOShippingAddress.addressLine1>(Base.Shipping_Address.Cache, null, isFillingShippingAddress);
			SetVisible<SOShippingContact.fullName>(Base.Shipping_Contact.Cache, null, isFillingShippingAddress);
			SetVisible<SOShippingAddress.addressLine2>(Base.Shipping_Address.Cache, null, isFillingShippingAddress);
			SetVisible<SOShippingAddress.city>(Base.Shipping_Address.Cache, null, isFillingShippingAddress);
			SetVisible<SOShippingAddress.state>(Base.Shipping_Address.Cache, null, isFillingShippingAddress);
			SetVisible<SOShippingAddress.postalCode>(Base.Shipping_Address.Cache, null, isFillingShippingAddress);
			SetVisible<SOShippingAddress.countryID>(Base.Shipping_Address.Cache, null, isFillingShippingAddress);

			SetVisible<SPShippingAddress.contact>(ShippingAddressSection.Cache, null, !isFillingShippingAddress);
			SetVisible<SPShippingAddress.address>(ShippingAddressSection.Cache, null, !isFillingShippingAddress);

			SetVisible<SPShippingAddress.isEdited>(ShippingAddressSection.Cache, null, true);
			SetVisible<SPShippingAddress.orderNbr>(ShippingAddressSection.Cache, null, true);
			SetVisible<SPShippingAddress.orderType>(ShippingAddressSection.Cache, null, true);

			if (ShippingAddressSection.Current.IsEdited == true)
			{
				ShippingAddressSection.Current.Contact = MakeContactStringFrom(Base.Shipping_Contact.Current);
				ShippingAddressSection.Current.Address = MakeAddressStringFrom(Base.Shipping_Address.Current);
			}
		}
	}

	protected virtual void UpdateBillingAddressSection()
	{
		if (Base.Billing_Contact.Current != null)
			Base.Billing_Contact.Current.IsDefaultContact = false;
		if (Base.Billing_Address.Current != null)
			Base.Billing_Address.Current.IsDefaultAddress = false;

		BillingAddressSection.Current = BillingAddressSection.SelectSingle(); // TODO: check if it's needed

		SetVisible<SOBillingContact.phone1>(Base.Billing_Contact.Cache, null, isFillingBillingAddress);
		SetVisible<SOBillingContact.email>(Base.Billing_Contact.Cache, null, isFillingBillingAddress);
		SetVisible<SOBillingAddress.addressLine1>(Base.Billing_Address.Cache, null, isFillingBillingAddress);
		SetVisible<SOBillingContact.fullName>(Base.Billing_Contact.Cache, null, isFillingBillingAddress);
		SetVisible<SOBillingAddress.addressLine2>(Base.Billing_Address.Cache, null, isFillingBillingAddress);
		SetVisible<SOBillingAddress.city>(Base.Billing_Address.Cache, null, isFillingBillingAddress);
		SetVisible<SOBillingAddress.state>(Base.Billing_Address.Cache, null, isFillingBillingAddress);
		SetVisible<SOBillingAddress.postalCode>(Base.Billing_Address.Cache, null, isFillingBillingAddress);
		SetVisible<SOBillingAddress.countryID>(Base.Billing_Address.Cache, null, isFillingBillingAddress);

		SetVisible<SPBillingAddressSection.contact>(BillingAddressSection.Cache, null, BillingAddressSection.Current.SameAsShipping != true && !isFillingBillingAddress);
		SetVisible<SPBillingAddressSection.address>(BillingAddressSection.Cache, null, BillingAddressSection.Current.SameAsShipping != true && !isFillingBillingAddress);

		SetVisible<SPBillingAddressSection.isEdited>(BillingAddressSection.Cache, null, true);

		SetVisible<SPBillingAddressSection.sameAsShipping>(BillingAddressSection.Cache, null, isFillingBillingAddress);
		SetVisible<SPBillingAddressSection.sameAsShippingLabel>(BillingAddressSection.Cache, null, BillingAddressSection.Current.SameAsShipping == true && !isFillingBillingAddress);

		if (BillingAddressSection.Current.SameAsShipping != true && BillingAddressSection.Current.IsEdited == true)
		{
			BillingAddressSection.Current.Contact = MakeContactStringFrom(Base.Billing_Contact.Current);
			BillingAddressSection.Current.Address = MakeAddressStringFrom(Base.Billing_Address.Current);
		}
	}

	protected virtual void UpdateShippingInfoSection()
	{
		SetVisible<SOOrder.shipVia>(Base.Document.Cache, null, isFillingShippingInformation || Base.Document.Current.ShipVia != null);
		SetReadOnly<SOOrder.shipVia>(Base.Document.Cache, null, !isFillingShippingInformation);
		SetReadOnly<SOOrder.useCustomerAccount>(Base.Document.Cache, null, !isFillingShippingInformation);
		SetReadOnly<SOOrder.shipComplete>(Base.Document.Cache, null, !isFillingShippingInformation);
		SetVisible<SPOrderExt.shipCompleteComment>(Base.Document.Cache, null, isFillingShippingInformation);
	}

	protected virtual void UpdatePaymentMethodSection()
	{
		SetReadOnly<SPPaymentMethodSection.descr>(PaymentMethodSection.Cache, null, true);
		SetReadOnly<SPPaymentMethodSection.expirationDate>(PaymentMethodSection.Cache, null, true);

		var paymentMethod = SelectedPaymentMethod.SelectSingle();

		SetVisible<SPPaymentMethodSection.descr>(PaymentMethodSection.Cache, null, paymentMethod != null && !isFillingPaymentMethod);
		SetVisible<SPPaymentMethodSection.expirationDate>(PaymentMethodSection.Cache, null, paymentMethod?.ExpirationDate != null && !isFillingPaymentMethod);
		SetVisible<SPPaymentMethodSection.proceedNoPaymentLabel>(PaymentMethodSection.Cache, null, paymentMethod == null && !isFillingPaymentMethod);

		var payMethosGraphExt = Base.GetExtension<SPCheckoutMaintPMExt>();
		payMethosGraphExt.ShowActions(isFillingPaymentMethod);

		PaymentMethodSection.Current.Descr = paymentMethod?.Descr;
		PaymentMethodSection.Current.ExpirationDate = paymentMethod?.ExpirationDate?.ToString("MM/yyyy") ?? "";
	}

	protected virtual void _(Events.RowPersisting<SOBillingAddress> e)
	{
		if (e.Row.AddressID > 0)
			e.Cancel = true;
	}
	protected virtual void _(Events.RowPersisting<SOBillingContact> e)
	{
		if (e.Row.ContactID > 0)
			e.Cancel = true;
	}
	protected virtual void _(Events.RowPersisting<SOShippingAddress> e)
	{
		if (e.Row.AddressID > 0)
			e.Cancel = true;
	}
	protected virtual void _(Events.RowPersisting<SOShippingContact> e)
	{
		if (e.Row.ContactID > 0)
			e.Cancel = true;
	}
	public class SPCheckoutMaintInventoryExt : SPInventoryItemExt<SPCheckoutMaint, SOOrder>
{
	public static bool IsActive()
	{
		return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
	}
}
}
#nullable restore

