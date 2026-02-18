using System;
using System.Collections;
using System.Collections.Generic;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.SO;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.CR;
using PX.Objects.IN;
using PX.Objects.Portals.SP.DAC;
using PX.Data.BQL;
using PX.Objects.Common;
using PX.Data.Automation;
using static PX.Data.PXUIFieldAttribute;
using static PX.Objects.Portals.SP.SPOrdersHelpers;
using PX.Objects.Portals.SP.Extensions;
using System.Linq;
using PX.Objects.GL;

namespace PX.Objects.Portals
{
#nullable disable
	[PXWorkflowInheritance]
	public class SPOrderMaint : PXGraph<SPOrderMaint>, ICaptionable
	{
		public SelectFrom<SOOrder>.View Document;

		public string Caption()
		{
			return GetExtension<SPOrderMaintExt>().Caption();
		}
	}

	public class SPOrderMaintExt : SPBaseExt<SPOrderMaint, SOOrder>, ICaptionable
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
		}

		public override void Initialize()
		{
			base.Initialize();

			foreach (string action in Base.Actions.Keys)
			{
				Base.Actions[action].SetVisible(false);
			}

			openCart.SetVisible(PXAccess.VerifyRights(typeof(SPInventoryCartMaint)));
			printOrder.SetVisible(true);
			copyOrder.SetVisible(true);
			cancelOrder.SetVisible(true);
			printShipment.SetVisible(true);
			viewPackages.SetVisible(true);
			viewPayment.SetVisible(true);
			viewDetails.SetVisible(true);

			BillingAddress.Cache.AllowUpdate = false;
			ShippingAddress.Cache.AllowUpdate = false;
			BillingContact.Cache.AllowUpdate = false;
			ShippingContact.Cache.AllowUpdate = false;
			OrderedItems.Cache.AllowUpdate = false;
			ShipmentList.Cache.AllowUpdate = false;
			Adjustments.Cache.AllowUpdate = false;
			Base.Document.WhereAnd<Where<SOOrder.customerID.IsInSequence<Restriction.PortalConsolidatedCustomers>>>();

		}

		#region Selects

		[PXCopyPasteHiddenFields(typeof(SOOrder.cancelled), typeof(SOOrder.ownerID), typeof(SOOrder.workgroupID), typeof(SOOrder.extRefNbr), typeof(SOOrder.updateNextNumber), typeof(SOOrder.emailed))]
		public SelectFrom<SOOrder>
			.Where<SOOrder.orderType.IsEqual<SOOrder.orderType.FromCurrent>
				.And<SOOrder.orderNbr.IsEqual<SOOrder.orderNbr.FromCurrent>>>.View CurrentDocument;

		public SelectFrom<Location>
			.Where<Location.bAccountID.IsEqual<Current<SOOrder.customerID>>
			.And<MatchWithBranch<Location.cBranchID>>>.View.ReadOnly CustomerLocations;

		public SelectFrom<SOBillingAddress>
			.Where<SOBillingAddress.addressID.IsEqual<SOOrder.billAddressID.FromCurrent>>.View BillingAddress;

		public SelectFrom<SOShippingAddress>
			.Where<SOShippingAddress.addressID.IsEqual<SOOrder.shipAddressID.FromCurrent>>.View ShippingAddress;

		public SelectFrom<SOBillingContact>
			.Where<SOBillingContact.contactID.IsEqual<SOOrder.billContactID.FromCurrent>>.View BillingContact;

		public SelectFrom<SOShippingContact>
			.Where<SOShippingContact.contactID.IsEqual<SOOrder.shipContactID.FromCurrent>>.View ShippingContact;

		public PXFilter<SPShippingAddressSection> ShippingAddressSection;
		public PXFilter<SPBillingAddressSection> BillingAddressSection;

		[PXCopyPasteHiddenView()]
		public SelectFrom<SPInventoryItemBlobOnly>
			.InnerJoin<SOLine>.On<SOLine.inventoryID.IsEqual<SPInventoryItemBlobOnly.inventoryID>>
			.Where<SOLine.orderType.IsEqual<SOOrder.orderType.FromCurrent>
				.And<SOLine.orderNbr.IsEqual<SOOrder.orderNbr.FromCurrent>>>
			.OrderBy<SOLine.orderType.Asc>.View OrderedItems;

		public SelectFrom<SOLine>
			.Where<SOLine.orderType.IsEqual<SOOrder.orderType.FromCurrent>
			.And<SOLine.orderNbr.IsEqual<SOOrder.orderNbr.FromCurrent>>>
			.OrderBy<SOLine.orderType.Asc>.View Lines;


		[PXCopyPasteHiddenView()]
		public
			PXSelectJoin<SOOrderShipment,
			LeftJoin<SOShipment, On<
				SOShipment.shipmentNbr, Equal<SOOrderShipment.shipmentNbr>,
				And<SOShipment.shipmentType, Equal<SOOrderShipment.shipmentType>>>>,
			Where<
				SOOrderShipment.orderType, Equal<Current<SOOrder.orderType>>,
				And<SOOrderShipment.orderNbr, Equal<Current<SOOrder.orderNbr>>>>,
			OrderBy<Asc<SOOrderShipment.shipmentNbr>>> ShipmentList;

		[PXCopyPasteHiddenView()]
		public PXSelect<SPPayment> Adjustments;
		public SelectFrom<SOPackageDetail>
			.Where<SOPackageDetail.shipmentNbr.IsEqual<SOShipment.shipmentNbr.FromCurrent>>.View Packages;

		public SelectFrom<SPInventoryCartItem>
			.Where<SPInventoryCartItem.userID.IsEqual<AccessInfo.userID.FromCurrent>
				.And<SPInventoryCartItem.userID.IsEqual<@P.AsGuid>>
				.And<SPInventoryCartItem.portalID.IsEqual<@P.AsInt>>
				.And<SPInventoryCartItem.inventoryID.IsEqual<@P.AsInt>>
				.And<SPInventoryCartItem.uOM.IsEqual<@P.AsString>>>.View.ReadOnly Items;

		protected virtual IEnumerable packages()
		{
			if (ShipmentList.Current == null)
			{
				yield return Packages.Select();
			}

			foreach (SOPackageDetailEx package in SelectFrom<SOPackageDetailEx>
				.Where<SOPackageDetailEx.shipmentNbr.IsEqual<@P.AsString>>.View.Select(Base, ShipmentList.Current.ShipmentNbr))
			{
				yield return package;
			}
		}

		public virtual IEnumerable adjustments()
		{
			var order = Base.Document.Current;
			var payments = new List<SPPayment>();
			var soAdjustSelector = new PXSelectJoin<SOAdjust,
				InnerJoin<AR.Standalone.ARRegisterAlias, On<AR.Standalone.ARRegisterAlias.docType, Equal<SOAdjust.adjgDocType>, And<AR.Standalone.ARRegisterAlias.refNbr, Equal<SOAdjust.adjgRefNbr>>>,
				InnerJoin<ARPayment, On<AR.Standalone.ARRegisterAlias.docType, Equal<ARPayment.docType>, And<AR.Standalone.ARRegisterAlias.refNbr, Equal<ARPayment.refNbr>>>,
				LeftJoin<CustomerPaymentMethod, On<CustomerPaymentMethod.pMInstanceID, Equal<SOAdjust.pMInstanceID>>,
				LeftJoin<ExternalTransaction, On<ExternalTransaction.transactionID, Equal<ARPayment.cCActualExternalTransactionID>>>>>>,
				Where<SOAdjust.adjdOrderType, Equal<@P.AsString>,
					And<SOAdjust.adjdOrderNbr, Equal<@P.AsString>>>>(Base);

			foreach (PXResult a in soAdjustSelector.Select(order.OrderType, order.OrderNbr))
			{
				var pm = a.GetItem<CustomerPaymentMethod>();
				var payment = a.GetItem<ARPayment>();
				var adjust = a.GetItem<SOAdjust>();

				payments.Add(new SPPayment
				{
					AdjgDocType = adjust.AdjgDocType,
					AdjgRefNbr = adjust.AdjgRefNbr,
					CuryOrigDocAmt = adjust.CuryOrigDocAmt,
					DocDate = payment.DocDate,
					Released = payment.Released,
					Voided = payment.Voided,
					CustomerPaymentMethodDescr = pm.Descr,
					Status = payment.Status,
					RefNbr = payment.RefNbr,
					AdjgCuryInfoID = adjust.AdjdCuryInfoID,
					OrigDocAmt = adjust.OrigDocAmt,
					RecordID = adjust.RecordID,
				});
			}

			var invoiceSelector = new SelectFrom<ARInvoice>
				.InnerJoin<ARTran>.On<ARTran.FK.Invoice>
				.InnerJoin<ARRegister>.On<ARTran.tranType.IsEqual<ARRegister.docType>.And<ARTran.refNbr.IsEqual<ARRegister.refNbr>>>
				.InnerJoin<ARAdjust>.On<ARAdjust.adjdRefNbr.IsEqual<ARRegister.refNbr>.And<ARAdjust.adjdDocType.IsEqual<ARRegister.docType>>>
				.InnerJoin<ARPayment>.On<ARPayment.docType.IsEqual<ARAdjust.adjgDocType>.And<ARPayment.refNbr.IsEqual<ARAdjust.adjgRefNbr>>>
				.InnerJoin<CustomerPaymentMethod>.On<CustomerPaymentMethod.pMInstanceID.IsEqual<ARPayment.pMInstanceID>>
				.Where<ARInvoice.origModule.IsEqual<BatchModule.moduleSO>
					.And<ARTran.sOOrderNbr.IsEqual<@P.AsString>.And<ARTran.sOOrderType.IsEqual<@P.AsString>>>>
				.AggregateTo<GroupBy<ARInvoice.docType, GroupBy<ARInvoice.refNbr>>>
				.OrderBy<ARInvoice.refNbr.Desc, ARTran.sOOrderNbr.Desc>
				.View.ReadOnly(Base);

			// Acuminator disable once PX1015 IncorrectNumberOfSelectParameters
			foreach (var a in invoiceSelector.Select(order.OrderNbr, order.OrderType))
			{
				var pm = a.GetItem<CustomerPaymentMethod>();
				var p = a.GetItem<ARPayment>();

				payments.Add(new SPPayment
				{
					AdjgDocType = p.DocType,
					AdjgRefNbr = p.RefNbr,
					CuryOrigDocAmt = p.CuryOrigDocAmt,
					DocDate = p.DocDate,
					Released = p.Released,
					Voided = p.Voided,
					CustomerPaymentMethodDescr = pm.Descr,
					Status = p.Status,
					RefNbr = p.RefNbr,
					AdjgCuryInfoID = p.CuryInfoID,
					OrigDocAmt = p.OrigDocAmt,
				});
			}
			return payments.GroupBy(x => x.RefNbr).Select(x => x.First());
		}

		#endregion

		#region Actions

		public PXAction<SOOrder> printOrder;
		[PXUIField(DisplayName = "Print Order", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual void PrintOrder()
		{
			SOOrder row = Base.Document.Current;
			if (row == null)
			{
				return;
			}

			Dictionary<string, string> parameters = new Dictionary<string, string>();
			parameters["SOOrder.OrderType"] = row.OrderType;
			parameters["SOOrder.OrderNbr"] = row.OrderNbr;
			throw new PXReportRequiredException(parameters, "SO641010", null);
		}

		public PXAction<SOOrder> copyOrder;
		[PXUIField(DisplayName = "Copy Order to Cart", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual void CopyOrder()
		{
			Items.View.Clear();
			Items.Cache.Clear();
			foreach (SOLine line in Lines.Select())
			{
				AddLineToCart(line);
			}

			if (Items.Cache.IsDirty)
			{
				using (PXTransactionScope scope = new PXTransactionScope())
				{
					Items.Cache.Persist(PXDBOperation.Insert);
					Items.Cache.Persist(PXDBOperation.Update);
					scope.Complete();
				}
			}

			SPInventoryCartMaint graph = PXGraph.CreateInstance<SPInventoryCartMaint>();
			PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
		}

		public PXAction<SOOrder> cancelOrder;
		[PXUIField(DisplayName = "Cancel Order", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual void CancelOrder()
		{
			SOOrder row = Base.Document.Current;
			if (row == null || row.Status != SOOrderStatus.Open)
			{
				return;
			}

			row.Status = SOOrderStatus.Cancelled;
			Base.Document.Update(row);
			Base.Actions.PressSave();
		}

		public PXAction<SOOrder> printShipment;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual void PrintShipment()
		{
			SOOrderShipment row = ShipmentList.Current;
			if (row == null)
			{
				return;
			}

			Dictionary<string, string> parameters = new Dictionary<string, string>();
			parameters["SOShipment.ShipmentNbr"] = row.ShipmentNbr;
			throw new PXReportRequiredException(parameters, "SO642000", null);
		}

		public PXAction<SOOrder> ViewInvoice;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual void viewInvoice()
		{
			SOOrderShipment row = ShipmentList.Current;
			if (row == null)
			{
				return;
			}

			var parameters = new Dictionary<string, string>();
			parameters["DocType"] = row.InvoiceType;
			parameters["RefNbr"] = row.InvoiceNbr;

			throw new PXReportRequiredException(parameters, ARReports.InvoiceMemoReportID, "Invoice/Memo");
		}

		public PXAction<SOOrder> viewPackages;
		[PXUIField(DisplayName = "View Packages", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual void ViewPackages()
		{
			Packages.AskExt();
		}

		public PXAction<SOOrder> viewPayment;
		[PXUIField(DisplayName = "View Payment", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual void ViewPayment()
		{
			if (Adjustments.Current == null)
			{
				return;
			}

			SPPaymentDetailsMaint graph = PXGraph.CreateInstance<SPPaymentDetailsMaint>();
			graph.Clear();
			graph.CurrentDocument.Current = PXSelect<ARPayment,
				Where<ARPayment.refNbr, Equal<Required<ARPayment.refNbr>>, And<ARPayment.docType, Equal<Required<ARPayment.docType>>>>>
				.Select(Base, Adjustments.Current.AdjgRefNbr, Adjustments.Current.AdjgDocType);
			PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
		}

		public PXAction<SOOrder> viewDetails;
		[PXUIField(DisplayName = "View Inventory Item", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
		[PXButton]
		public virtual void ViewDetails()
		{
			if (OrderedItems.Current?.InventoryID == null) return;

			var graph = PXGraph.CreateInstance<SPInventoryItemMaint>();
			graph.Clear();

			var inventoryExt = graph.GetExtension<SPInventoryItemMaintExt>();
			if (inventoryExt == null) return;

			inventoryExt.UpdateCurrencyInfo();
			graph.SPInventoryItem.Current = inventoryExt.GetByID(OrderedItems.Current.InventoryID.Value);
			PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.Popup);
		}

		#endregion

		#region Events

		protected void _(Events.RowSelected<SOOrder> e)
		{
			SOOrder row = e?.Row;
			if (row == null)
			{
				cancelOrder.SetEnabled(false);
				return;
			}

			cancelOrder.SetEnabled(row.Status == SOOrderStatus.Open);

			bool showShipment = ShipmentList.Any();
			bool showAdjustment = Adjustments.Any();

			Base.Document.SetValueExt<SPOrderExt.showShipmentEmptyPanel>(row, !showShipment);
			Base.Document.SetValueExt<SPOrderExt.showAdjustmentEmptyPanel>(row, !showAdjustment);

			BillingAddress.Current = BillingAddress.SelectSingle();
			BillingContact.Current = BillingContact.SelectSingle();
			ShippingAddress.Current = ShippingAddress.SelectSingle();
			ShippingContact.Current = ShippingContact.SelectSingle();

			var shippingAddress = new SPShippingAddressSection()
			{
				Address = MakeAddressStringFrom(ShippingAddress.Current),
				Contact = MakeShortContactStringFrom(ShippingContact.Current),
			};
			ShippingAddressSection.Current = shippingAddress;

			var billingAddress = new SPBillingAddressSection()
			{
				Address = MakeAddressStringFrom(BillingAddress.Current),
				Contact = MakeShortContactStringFrom(BillingContact.Current),
			};
			var sameAsShipping = shippingAddress.Address == billingAddress.Address && shippingAddress.Contact == billingAddress.Contact;
			BillingAddressSection.Current = billingAddress;
			SetVisible<SOContact.phone1>(Base.Caches[typeof(SOBillingContact)], null, !sameAsShipping);
			SetVisible<SOContact.email>(Base.Caches[typeof(SOBillingContact)], null, !sameAsShipping);
			SetVisible<SPAddressSectionData.address>(Base.Caches[typeof(SPBillingAddressSection)], null, !sameAsShipping);
			SetVisible<SPAddressSectionData.contact>(Base.Caches[typeof(SPBillingAddressSection)], null, !sameAsShipping);
			SetVisible<SPBillingAddressSection.sameAsShippingLabel>(Base.Caches[typeof(SPBillingAddressSection)], null, sameAsShipping);

			SetVisible<SOOrder.customerOrderNbr>(e.Cache, null, !string.IsNullOrEmpty(CurrentDocument.Current.CustomerOrderNbr));
			SetVisible<SOOrder.customerRefNbr>(e.Cache, null, !string.IsNullOrEmpty(CurrentDocument.Current.CustomerRefNbr));
			SetVisible<SOOrder.orderDesc>(e.Cache, null, !string.IsNullOrEmpty(CurrentDocument.Current.OrderDesc));
			SetVisible<SOOrder.customerLocationID>(e.Cache, null, CustomerLocations.Select().Count > 1);
		}

		#endregion

		#region CacheAttached

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Order Nbr.", IsReadOnly = true)]
		public void _(Events.CacheAttached<SOOrder.orderNbr> e) { }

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
		public void _(Events.CacheAttached<SOOrder.curyFreightTot> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Tax Total", IsReadOnly = true)]
		[CuryText(typeof(SOOrder.curyID))]
		public void _(Events.CacheAttached<SOOrder.curyTaxTotal> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Delivery Date", Visibility = PXUIVisibility.SelectorVisible)]
		public void _(Events.CacheAttached<SOOrder.requestDate> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Order Total", IsReadOnly = true)]
		[CuryText(typeof(SOOrder.curyID))]
		public void _(Events.CacheAttached<SOOrder.curyOrderTotal> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Item Name", IsReadOnly = true)]
		public void _(Events.CacheAttached<SOLine.tranDesc> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[SPDBQuantity(typeof(InventoryItem.weightItem), typeof(InventoryItem.decimalSalesUnit))]
		[PXUIField(DisplayName = "Quantity", IsReadOnly = true)]
		public void _(Events.CacheAttached<SOLine.orderQty> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Unit of Measure", IsReadOnly = true)]
		public void _(Events.CacheAttached<SOLine.uOM> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[CuryText(typeof(SOOrder.curyID))]
		public void _(Events.CacheAttached<SOLine.curyExtPrice> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[CuryText(typeof(SOOrder.curyID))]
		public void _(Events.CacheAttached<SOLine.curyLineAmt> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[CuryText(typeof(SOOrder.curyID))]
		public void _(Events.CacheAttached<SOLine.curyDiscAmt> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Price", IsReadOnly = true)]
		[CuryText(typeof(SOOrder.curyID))]
		public void _(Events.CacheAttached<SOLine.curyUnitPrice> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Discount", IsReadOnly = true)]
		public void _(Events.CacheAttached<SOLine.discPct> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Package Nbr.", IsReadOnly = true)]
		public void _(Events.CacheAttached<SOPackageDetailEx.lineNbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Tracking Nbr.", IsReadOnly = true)]
		public void _(Events.CacheAttached<SOPackageDetail.trackNumber> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[CuryText(typeof(SOOrder.curyID))]
		public void _(Events.CacheAttached<SOAdjust.curyOrigDocAmt> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Shipment Nbr.", Enabled = false, IsReadOnly = true)]
		public void _(Events.CacheAttached<SOOrderShipment.shipmentNbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDBQuantity(0)]
		public void _(Events.CacheAttached<SOOrderShipment.shipmentQty> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(Visibility = PXUIVisibility.Invisible)]
		public void _(Events.CacheAttached<SOOrderShipment.shippingRefNoteID> e) { }
		#endregion

		protected virtual SPInventoryCartItem AddLineToCart(SOLine row)
		{
			// Acuminator disable once PX1015 IncorrectNumberOfSelectParameters [Items selector requires exactly 4 parameters. Acuminator issue https://jira.acumatica.com/browse/ATR-782]
			SPInventoryCartItem cartItem = Items.Select(Base.Accessinfo.UserID, Base.Accessinfo.PortalID, row.InventoryID, row.UOM);
			int? defaultSiteId = row.IsStockItem.HasValue && row.IsStockItem.Value
				? Portal.Current.DefaultStockItemWareHouse
				: Portal.Current.DefaultNonStockItemWareHouse;

			if (cartItem == null)
			{
				cartItem = Items.Cache.CreateInstance() as SPInventoryCartItem;
				cartItem.UserID = Base.Accessinfo.UserID;
				cartItem.InventoryID = row.InventoryID;
				cartItem.UOM = row.UOM;
				cartItem.Qty = row.Qty;
				cartItem.SiteID = row.SiteID ?? defaultSiteId;
				cartItem.PortalID = Portal.Current.PortalID;

				using (new PXReadBranchRestrictedScope())
				{
					cartItem = Items.Insert(cartItem);
				}
			}
			else
			{
				cartItem.Qty += row.Qty;
				cartItem.SiteID ??= row.SiteID ?? defaultSiteId;
				Items.Update(cartItem);
			}

			return cartItem;
		}

		public string Caption()
		{
			if (CurrentDocument.Current == null)
				return string.Empty;

			if (!String.IsNullOrEmpty(CurrentDocument.Current.OrderDesc))
			{
				return $"{CurrentDocument.Current.OrderNbr} - {CurrentDocument.Current.OrderDesc}";
			}
			else
			{
				return $"{CurrentDocument.Current.OrderNbr}";
			}
		}
	}

#nullable restore

	/// <summary>
	/// Defines Portal cache extension for <see cref="SOOrder" />. Contains additional shipment and adjustments options.
	/// </summary>
	public sealed class SPOrderExt : PXCacheExtension<SOOrder>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
		}

		#region ShowShipmentEmptyPanel
		/// <summary>
		/// Marks that order does not have any shipments.
		/// </summary>
		[PXBool()]
		public bool? ShowShipmentEmptyPanel { get; set; }
		public abstract class showShipmentEmptyPanel : BqlBool.Field<showShipmentEmptyPanel> { }

		#endregion

		#region ShowAdjustmentEmptyPanel
		/// <summary>
		/// Marks that order does not have any adjustments.
		/// </summary>
		[PXBool()]
		public bool? ShowAdjustmentEmptyPanel { get; set; }
		public abstract class showAdjustmentEmptyPanel : BqlBool.Field<showAdjustmentEmptyPanel> { }

		/// <summary>
		/// Contains comment text for shipment complete mode.
		/// </summary>
		[PXString(IsUnicode = true)]
		[PXUIField(DisplayName = "", Enabled = false)]
		[PXFormula(typeof(Switch<
			Case<Where<SOOrder.shipComplete, Equal<shipComplete>>, shipCompleteHint,
			Case<Where<SOOrder.shipComplete, Equal<backOrderAllowed>>, backOrderAllowedHint,
			Case<Where<SOOrder.shipComplete, Equal<cancelReminder>>, cancelReminderHint>>>,
			emptyHint>
			))]
		public string ShipCompleteComment { get; set; }

		/// <inheritdoc cref="ShipCompleteComment"/>
		public abstract class shipCompleteComment : BqlString.Field<shipCompleteComment> { }

		#endregion

		public abstract class customerLocationIDList : PX.Data.BQL.BqlInt.Field<customerLocationIDList> { }

		/// <summary>
		/// Contains list of available customer locations
		/// </summary>
		[PXInt]
		[PXIntList]
		public int? CustomerLocationIDList { get; set; }

		#region Constants
		public class shipComplete : BqlString.Constant<shipComplete>
		{
			public shipComplete()
				: base(SPSOShipComplete.ShipComplete)
			{
			}
		}

		public class shipCompleteHint : BqlString.Constant<shipCompleteHint>
		{
			public shipCompleteHint()
				: base(SPMessages.ShipCompleteHint)
			{
			}
		}

		public class backOrderAllowed : BqlString.Constant<backOrderAllowed>
		{
			public backOrderAllowed()
				: base(SPSOShipComplete.BackOrderAllowed)
			{
			}
		}

		public class backOrderAllowedHint : BqlString.Constant<backOrderAllowedHint>
		{
			public backOrderAllowedHint()
				: base(SPMessages.BackOrderAllowedHint)
			{
			}
		}

		public class cancelReminder : BqlString.Constant<cancelReminder>
		{
			public cancelReminder()
				: base(SPSOShipComplete.CancelRemainder)
			{
			}
		}

		public class cancelReminderHint : BqlString.Constant<cancelReminderHint>
		{
			public cancelReminderHint()
				: base(SPMessages.CancelRemainderHint)
			{
			}
		}

		public class emptyHint : BqlString.Constant<emptyHint>
		{
			public emptyHint()
				: base("")
			{
			}
		}

		#endregion
	}
}
