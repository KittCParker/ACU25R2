using System;
using System.Collections;
using System.Linq;
using PX.Common;
using PX.Data;
using PX.Data.Automation;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AR;
using PX.Objects.AR.GraphExtensions;
using PX.Objects.CM;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.Portals.SP.DAC;
using PX.Objects.Portals.SP.Extensions;
using PX.Objects.SO;
using static PX.Objects.AR.CustomerPaymentMethodMaint;

namespace PX.Objects.Portals
{
#nullable disable
	[PXWorkflowInheritance]
	public class SPPayInvoiceMaint : ARPaymentEntry
	{
		[PXHidden]
		public PXSetup<SPPortal>
			.Where<SPPortal.portalID.IsEqual<AccessInfo.portalID.FromCurrent>> PortalConfig; //TODO: should be renamed to PortalSetup once we fix the error of conflicting names

		public virtual ARPayment CreateCCPayment(string docType, string curyID)
		{
			ARPayment payment = PXCache<ARPayment>.CreateCopy(this.Document.Insert(new ARPayment()
			{
				DocType = docType ?? ARPaymentType.Payment,
			}));
			if (payment != null)
			{
				SPPortal portal = PortalConfig.Current;
				payment.CustomerID = this.Accessinfo.BAccountID;
				payment.CuryID = curyID;
				payment.IsMigratedRecord = false;
				payment = this.Document.Update(payment);
				payment = PXCache<ARPayment>.CreateCopy(payment);
				payment.BranchID = portal.DefaultBranchID;
				return this.Document.Update(payment);
			}

			return null;
		}

	}

	public class SPPayInvoiceMaintPMExt : SPPayMethodsExt<SPPayInvoiceMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
		}
	}

	[PXHidden]
	public sealed class SPPayInvoiceMaintState : PXBqlTable, IBqlTable
	{
		[PXInt()]
		[PXUIField(DisplayName = "", Enabled = false)]
		[PXDefault(0)]
		public int? DocumentCount { get; set; }

		public abstract class documentCount : BqlInt.Field<documentCount> { }
	}

	public class SPPayInvoiceMaintExt : SPBaseExt<SPPayInvoiceMaint, ARPayment>
	{
		internal const string _cancelIconKey = "CancelClose";

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
		}
		public override void Initialize()
		{
			base.Initialize();
			var SOAdjustments = Base.GetOrdersToApplyTabExtension()?.SOAdjustments;
			SOAdjustments.Join<InnerJoin<Customer, On<Customer.bAccountID, Equal<SOOrder.customerID>>>>();
			SOAdjustments.Join<LeftJoin<Location, On<Location.locationID, Equal<SOOrder.customerLocationID>>>>();

			Base.Adjustments.Join<InnerJoin<Customer, On<Customer.bAccountID, Equal<ARAdjust.customerID>>>>();

			foreach (string action in Base.Actions.Keys)
			{
				Base.Actions[action].SetVisible(false);
			}

			openCart.SetVisible(PXAccess.VerifyRights(typeof(SPInventoryCartMaint)));
			addNewCard.SetVisible(true);
			addNewBankAccount.SetVisible(true);

			var payMethosGraphExt = Base.GetExtension<SPPayInvoiceMaintPMExt>();
			payMethosGraphExt.ShowActions(true);

			SPPortal p = Portal.Current;
			Back.SetVisible(true);
			Pay.SetVisible(true);
			Back.SetImageKey(_cancelIconKey);
			RemoveAdjustment.SetVisible(true);
			RemoveSOAdjustment.SetVisible(true);
		}

		#region Select
		public SelectFrom<CustomerPaymentMethod>
			.Where<CustomerPaymentMethod.pMInstanceID.IsEqual<ARPayment.pMInstanceID.FromCurrent>>
			.View.ReadOnly SelectedPaymentMethod;

		public PXFilter<SPPayInvoiceMaintState> PayState;

		#endregion

		#region Action

		public PXAction<ARPayment> addNewCard;
		[PXUIField(DisplayName = "Add New Card", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
		[PXButton]
		public virtual void AddNewCard()
		{
			CustomerPaymentMethodMaint graph = PXGraph.CreateInstance<CustomerPaymentMethodMaint>();

			CustomerPaymentMethod newPaymentMethod = new CustomerPaymentMethod()
			{
				BAccountID = Base.Accessinfo.BAccountID,
				PaymentMethodID = Portal.Current.CCPaymentMethodID,
				CCProcessingCenterID = Portal.Current.ProcessingCenterID,
				IsActive = true
			};

			graph.CustomerPaymentMethod.Current = newPaymentMethod;
			graph.CustomerPaymentMethod.Insert(newPaymentMethod);
			graph.CustomerPaymentMethod.Current.CashAccountID = Portal.Current.CCCashAccountID;

			PaymentProfileHostedForm extension = graph.GetExtension<PaymentProfileHostedForm>();
			extension.createCCPaymentMethodHF.Press();
		}

		public PXAction<ARPayment> addNewBankAccount;
		[PXUIField(DisplayName = "Add Bank Account", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = true)]
		[PXButton]
		public virtual void AddNewBankAccount()
		{
		}


		public PXAction<ARPayment> ViewInvoice;
		[PXUIField(DisplayName = "View Invoice", MapEnableRights = PXCacheRights.Delete, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXButton()]
		public virtual void viewInvoice()
		{
			if (Base.Adjustments.Current?.AdjdRefNbr != null)
			{
				SPInvoiceDetailsMaint graph = PXGraph.CreateInstance<SPInvoiceDetailsMaint>();
				graph.Clear();
				graph.CurrentDocument.Current = PXSelect<ARInvoice,
						Where<ARInvoice.refNbr, Equal<Required<ARInvoice.refNbr>>, And<ARInvoice.docType, Equal<Required<ARInvoice.docType>>>>>
						.Select(Base, Base.Adjustments.Current.AdjdRefNbr, Base.Adjustments.Current.AdjdDocType);
				PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
			}
		}

		public PXAction<ARPayment> ViewOrder;
		[PXUIField(DisplayName = "Order", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXButton]
		public virtual IEnumerable viewOrder(PXAdapter adapter)
		{
			var graph = PXGraph.CreateInstance<SPOrderMaint>();
			graph.Clear();
			var adjustment = Base.GetOrdersToApplyTabExtension()?.SOAdjustments?.Current;
			var current = new SelectFrom<SOOrder>
				.Where<SOOrder.orderType.IsEqual<SOAdjust.adjdOrderType.FromCurrent>
					.And<SOOrder.orderNbr.IsEqual<SOAdjust.adjdOrderNbr.FromCurrent>>>
				.View(Base).SelectSingle();
			graph.Document.Current = current;
			PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
			return adapter.Get();
		}

		public PXAction<ARPayment> Pay;
		[PXUIField(DisplayName = "Pay", MapEnableRights = PXCacheRights.Delete, MapViewRights = PXCacheRights.Select)]
		[PXButton()]
		public virtual IEnumerable pay(PXAdapter adapter)
		{
			var SOAdjustments = Base.GetOrdersToApplyTabExtension()?.SOAdjustments;
			var calledFromOrder = SOAdjustments.Cache.Inserted.Count() > 0;

			if (Base.Document.Current?.CuryOrigDocAmt < 0)
			{
				return adapter.Get();
			}
			Base.Actions.PressSave();
			ARPayment payment = Base.Document.Current;
			ARPaymentEntryPaymentTransaction ext = Base.GetExtension<ARPaymentEntryPaymentTransaction>();

			PXLongOperation.StartOperation(Base, () =>
			{
				ARPaymentEntry graph = PXGraph.CreateInstance<ARPaymentEntry>();
				graph.Document.Current = payment;
				PXLongOperation.SetCustomInfo(ext); // prevent Clear() on the graph

				try
				{
					if (ext.CanCapture())
					{
						ext.captureCCPayment.Press();
					}
				}
				catch (PXPluginRedirectException)
				{
					throw;
				}
				catch (Exception)
				{
					throw new PXException(SPMessages.PaymentError); // show user-friendly error message
				}

				var callerGraph = calledFromOrder
					? (PXGraph)PXGraph.CreateInstance<SPOrdersMaint>()
					: (PXGraph)PXGraph.CreateInstance<SPBalanceOverviewMaint>();

				PXRedirectHelper.TryRedirect(callerGraph, PXRedirectHelper.WindowMode.InlineWindow);
			});

			return adapter.Get();
		}

		public PXAction<ARPayment> Back;
		[PXUIField(DisplayName = "Back", MapEnableRights = PXCacheRights.Delete, MapViewRights = PXCacheRights.Select)]
		[PXButton()]
		public virtual void back()
		{
			var SOAdjustments = Base.GetOrdersToApplyTabExtension()?.SOAdjustments;
			var calledFromOrder = SOAdjustments.Cache.Inserted.Count() > 0;

			SOAdjustments.Cache.Clear();
			Base.Adjustments.Cache.Clear();
			Base.Document.Cache.Clear();

			var callerGraph = calledFromOrder
				? (PXGraph)PXGraph.CreateInstance<SPOrdersMaint>()
				: (PXGraph)PXGraph.CreateInstance<SPBalanceOverviewMaint>();

			PXRedirectHelper.TryRedirect(callerGraph, PXRedirectHelper.WindowMode.InlineWindow);
		}

		public PXAction<SPQuickPayment> RemoveAdjustment;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Delete, MapViewRights = PXCacheRights.Select)]
		[PXButton()]
		public virtual void removeAdjustment()
		{
			if (Base.Adjustments.Current == null || Base.Adjustments.Current.AdjdRefNbr == null)
			{
				return;
			}

			Base.Document.Current.CuryOrigDocAmt -= Base.Adjustments.Current.CuryAdjdAmt;
			Base.Adjustments.DeleteCurrent();
			Base.Document.Update(Base.Document.Current);
		}

		public PXAction<SPQuickPayment> RemoveSOAdjustment;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Delete, MapViewRights = PXCacheRights.Select)]
		[PXButton()]
		public virtual void removeSOAdjustment()
		{
			var soAdjustments = Base.GetOrdersToApplyTabExtension().SOAdjustments;

			if (soAdjustments.Current == null || soAdjustments.Current.AdjgRefNbr == null)
			{
				return;
			}

			Base.Document.Current.CuryOrigDocAmt -= soAdjustments.Current.CuryAdjdAmt;
			soAdjustments.DeleteCurrent();
			Base.Document.Update(Base.Document.Current);
		}

		#endregion

		#region Event

		protected void _(Events.RowSelected<ARPayment> e)
		{
			ARPayment row = e?.Row;

			if (row == null)
			{
				return;
			}

			PXUIFieldAttribute.SetEnabled<ARPayment.customerID>(e.Cache, e.Row, false);
			PXUIFieldAttribute.SetEnabled<ARPayment.customerLocationID>(e.Cache, e.Row, false);
			PXUIFieldAttribute.SetEnabled<ARPayment.docDate>(e.Cache, e.Row, false);
			PXUIFieldAttribute.SetEnabled<ARPayment.curyID>(e.Cache, e.Row, false);
			PXUIFieldAttribute.SetEnabled<ARPayment.curyDiscBal>(e.Cache, e.Row, false);

			PXUIFieldAttribute.SetEnabled<ARPayment.pMInstanceID>(e.Cache, e.Row, true);

			Pay.SetEnabled(row.CuryOrigDocAmt > 0 && row.PMInstanceID != null);
		}

		protected void _(Events.RowUpdated<ARAdjust> e)
		{
			if (Base.Document.Current.CuryUnappliedBal != 0m)
			{
				Base.Document.Current.CuryOrigDocAmt -= Base.Document.Current.CuryUnappliedBal;
				Base.Document.Update(Base.Document.Current);
			}
		}
		protected void _(Events.RowUpdated<SOAdjust> e)
		{
			if (Base.Document.Current.CuryUnappliedBal != 0m)
			{
				Base.Document.Current.CuryOrigDocAmt -= Base.Document.Current.CuryUnappliedBal;
				Base.Document.Update(Base.Document.Current);
			}
		}

		#endregion

		#region CacheAttached

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXUIField(DisplayName = "Cash Discount", IsReadOnly = true)]
		public void _(Events.CacheAttached<ARAdjust.curyDiscBal> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXUIField(DisplayName = "Cash Discount Date", IsReadOnly = true)]
		public void _(Events.CacheAttached<ARInvoice.discDate> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXUIField(DisplayName = "Business Account", IsReadOnly = true)]
		[PXParent(typeof(Select<SPPayInvoiceMaintState>), UseCurrent = true)]
		[PXFormula(null, typeof(CountCalc<SPPayInvoiceMaintState.documentCount>))]
		public void _(Events.CacheAttached<ARAdjust.customerID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Payment Amount")]
		[PXDBCurrency(typeof(ARAdjust.adjgCuryInfoID), typeof(ARAdjust.adjAmt), BaseCalc = false, MinValue = 0)]
		public void _(Events.CacheAttached<ARAdjust.curyAdjgAmt> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Outstanding Amount")]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
		[CuryText(typeof(ARInvoice.curyID))]
		public void _(Events.CacheAttached<ARInvoice.curyDocBal> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Total Amount")]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
		[CuryText(typeof(ARInvoice.curyID))]
		public void _(Events.CacheAttached<ARInvoice.curyOrigDocAmt> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[CuryText(typeof(ARInvoice.curyID))]
		public void _(Events.CacheAttached<ARInvoice.curyOrigDiscAmt> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Payment Total", IsReadOnly = true)]
		[CuryText(typeof(ARPayment.curyID))]
		public void _(Events.CacheAttached<ARPayment.curyOrigDocAmt> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Cash Discount Total", IsReadOnly = true)]
		public void _(Events.CacheAttached<ARPayment.curyDiscBal> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXParent(typeof(Select<SPPayInvoiceMaintState>), UseCurrent = true)]
		[PXFormula(null, typeof(CountCalc<SPPayInvoiceMaintState.documentCount>))]
		public void _(Events.CacheAttached<SOAdjust.recordID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXUIField(DisplayName = "Payment Amount")]
		public void _(Events.CacheAttached<SOAdjust.curyAdjgAmt> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Delivery Date", Visible = true, IsReadOnly = true)]
		public void _(Events.CacheAttached<SOOrder.shipDate> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Order Total", Visible = true, IsReadOnly = true)]
		[CuryText(typeof(SOOrder.curyID))]
		public void _(Events.CacheAttached<SOOrder.curyOrderTotal> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Amount Paid", Visible = true, IsReadOnly = true)]
		[CuryText(typeof(SOOrder.curyID))]
		public void _(Events.CacheAttached<SOOrder.curyPaidAmt> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Unpaid Balance", Visible = true, IsReadOnly = true)]
		[CuryText(typeof(SOOrder.curyID))]
		public void _(Events.CacheAttached<SOOrder.curyUnpaidBalance> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Unbilled Balance", Visible = true, IsReadOnly = true)]
		[CuryText(typeof(SOOrder.curyID))]
		public void _(Events.CacheAttached<SOOrder.curyUnbilledOrderTotal> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXUIField(DisplayName = "Unshipped Amount", Visible = true, IsReadOnly = true)]
		[CuryText(typeof(SOOrder.curyID))]
		public void _(Events.CacheAttached<SOOrder.curyOpenOrderTotal> e) { }


		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDefault(typeof(Search<CustomerPaymentMethod.paymentMethodID, Where<CustomerPaymentMethod.isActive, Equal<True>,
			And<CustomerPaymentMethod.availableOnPortals, Equal<True>,
				And<CustomerPaymentMethod.isPortalDefault, Equal<True>,
				And<CustomerPaymentMethod.bAccountID, Equal<Current<AccessInfo.bAccountID>>>>>>>),
			PersistingCheck = PXPersistingCheck.Nothing)]
		public void _(Events.CacheAttached<ARPayment.paymentMethodID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[PXDefault(typeof(Search<CustomerPaymentMethod.pMInstanceID, Where<CustomerPaymentMethod.isActive, Equal<True>,
			And<CustomerPaymentMethod.availableOnPortals, Equal<True>,
				And<CustomerPaymentMethod.isPortalDefault, Equal<True>,
				And<CustomerPaymentMethod.bAccountID, 
					Equal<Current<AccessInfo.bAccountID>>,
				And<CustomerPaymentMethod.paymentMethodID, 
					Equal<Current<ARPayment.paymentMethodID>>>>>>>>),
			PersistingCheck = PXPersistingCheck.Nothing)]
		public void _(Events.CacheAttached<ARPayment.pMInstanceID> e) { }

		#endregion

	}
#nullable restore

	/// <summary>
	/// Cache Extension for ARAdjust
	/// </summary>
	public sealed class ARAdjustExt : PXCacheExtension<ARAdjust>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
		}

		/// <summary>
		/// Remove Action
		/// </summary>
		#region Remove
		[PXString(30)]
		[PXUIField(DisplayName = "Remove", Enabled = false, Visibility = PXUIVisibility.Visible)]
		public String? Remove { get; set; } = "Remove";
		public abstract class remove : BqlString.Field<remove> { }
		#endregion
	}
}
