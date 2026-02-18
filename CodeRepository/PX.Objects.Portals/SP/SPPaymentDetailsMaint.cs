using System;
using System.Collections;
using System.Linq;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.CM;
using PX.Objects.CS;
using PX.Objects.Portals.SP.Extensions;

namespace PX.Objects.Portals
{
	/// <summary>
	/// Cache Extension for ARRegisterAlias
	/// </summary>
	public sealed class ARRegisterAliasExt : PXCacheExtension<AR.Standalone.ARRegisterAlias>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
		}

		#region OverdueBalance
		/// <summary>
		/// Invoice total
		/// </summary>
		[PXBaseCury()]
		[PXUIField(DisplayName = "Invoice Total")]
		[PXDBCalced(typeof(Add<AR.Standalone.ARRegisterAlias.curyOrigDocAmt, AR.Standalone.ARRegisterAlias.curyRetainageTotal>), typeof(Decimal?))]
		public Decimal? InvoiceTotal { get; set; }
		public abstract class invoiceTotal : PX.Data.BQL.BqlDecimal.Field<invoiceTotal> { }
		#endregion
	}

#nullable disable

	public class SPPaymentDetailsMaint : PXGraph<SPPaymentDetailsMaint>
	{
		public PXSelectJoin<ARPayment,
			LeftJoin<CustomerPaymentMethod, On<CustomerPaymentMethod.pMInstanceID, Equal<ARPayment.pMInstanceID>>>,
			Where<ARPayment.customerID.IsInSequence<Restriction.PortalCustomers>>>
				CurrentDocument;

		public PXSelect<ARPayment,
			Where<ARPayment.docType, Equal<Current<ARPayment.docType>>,
				And<ARPayment.refNbr, Equal<Current<ARPayment.refNbr>>,
				And<ARPayment.customerID.IsInSequence<Restriction.PortalCustomers>>>>
			> Document;
	}

	public class SPPaymentDetailsMaintExt : SPBaseExt<SPPaymentDetailsMaint, ARPayment>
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
			ARPost.Cache.AllowUpdate = false;
			ARPost.Cache.AllowInsert = false;
			ARPost.Cache.AllowDelete = false;

			SPPortal p = Portal.Current;
		}

		#region Select

		[PXCopyPasteHiddenView]
		public PXSelectJoin<ARTranPostBal,
				LeftJoinSingleTable<ARInvoice,
					On<ARInvoice.docType, Equal<ARTranPostBal.sourceDocType>,
					And<ARInvoice.refNbr, Equal<ARTranPostBal.sourceRefNbr>>>,
				LeftJoin<AR.Standalone.ARRegisterAlias,
					On<AR.Standalone.ARRegisterAlias.docType, Equal<ARTranPostBal.sourceDocType>,
					And<AR.Standalone.ARRegisterAlias.refNbr, Equal<ARTranPostBal.sourceRefNbr>>>,
				LeftJoin<CM.CurrencyInfo,
					On<CM.CurrencyInfo.curyInfoID, Equal<AR.Standalone.ARRegisterAlias.curyInfoID>>,
				LeftJoin<CM.CurrencyInfo2,
					On<CM.CurrencyInfo2.curyInfoID, Equal<Current<ARPayment.curyInfoID>>>,
				LeftJoin<ARTran,
					On<ARTran.tranType, Equal<ARTranPostBal.sourceDocType>,
					And<ARTran.refNbr, Equal<ARTranPostBal.sourceRefNbr>,
					And<ARTran.lineNbr, Equal<ARTranPostBal.lineNbr>>>>,
				LeftJoin<ARAdjust2, On<ARAdjust2.noteID, Equal<ARTranPostBal.refNoteID>>>>>>>>,
				Where<ARTranPostBal.docType, Equal<Current<ARPayment.docType>>,
					And<ARTranPostBal.refNbr, Equal<Current<ARPayment.refNbr>>,
					And<ARTranPostBal.type, NotEqual<ARTranPost.type.origin>,
					And<ARTranPostBal.type, NotEqual<ARTranPost.type.rgol>,
					And<ARTranPostBal.type, NotEqual<ARTranPost.type.retainageReverse>,
					And<ARTranPostBal.type, NotEqual<ARTranPost.type.retainage>>>>>>>,
				OrderBy<Asc<ARTranPostBal.iD>>>
				ARPost;

		#endregion
		#region Action
		public PXCancel<ARPayment> Cancel;

		public PXAction<ARPayment> ViewInvoiceDetails;
		[PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXButton]
		public virtual IEnumerable viewInvoiceDetails(PXAdapter adapter)
		{
			if (ARPost.Current != null)
			{
				SPInvoiceDetailsMaint graph = PXGraph.CreateInstance<SPInvoiceDetailsMaint>();
				graph.Clear();
				graph.CurrentDocument.Current = PXSelect<ARInvoice,
						Where<ARInvoice.refNbr, Equal<Required<ARInvoice.refNbr>>, And<ARInvoice.docType, Equal<Required<ARInvoice.docType>>>>>
						.Select(Base, ARPost.Current.SourceRefNbr, ARPost.Current.SourceDocType);
				PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
			}
			return Base.CurrentDocument.Select();
		}

		public PXAction<ARPayment> ViewInvoices;
		[PXUIField(DisplayName = "Invoices", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXButton(Tooltip = "Sum of total payments applied against this invoice")]
		public virtual IEnumerable viewInvoices(PXAdapter adapter)
		{
			return Base.CurrentDocument.Select();
		}

		private void _(Events.RowSelected<ARPayment> e)
		{
			PXUIFieldAttribute.SetReadOnly<ARPayment.curyDocDisc>(e.Cache, e.Row);
			PXUIFieldAttribute.SetDisplayName<ARPayment.curyDocDisc>(e.Cache, "Early Payment Discount");
			PXUIFieldAttribute.SetReadOnly<ARPayment.docDesc>(e.Cache, e.Row);
			PXUIFieldAttribute.SetEnabled<ARPayment.docType>(e.Cache, e.Row, false);
			PXUIFieldAttribute.SetReadOnly<ARPayment.cashAccountID>(e.Cache, e.Row);
			PXUIFieldAttribute.SetDisplayName<ARPayment.cashAccountID>(e.Cache, "Payment Method");
		}

		#endregion

		#region CacheAttached

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Payment Ref. Nbr.")]
		public void _(Events.CacheAttached<ARPayment.refNbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "External Ref. Nbr.")]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
		public void _(Events.CacheAttached<ARPayment.extRefNbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
		public void _(Events.CacheAttached<ARPayment.curyID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Payment Date")]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
		public void _(Events.CacheAttached<ARPayment.adjDate> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Payment Total")]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
		public void _(Events.CacheAttached<ARPayment.curyOrigDocAmt> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Ref. Number")]
		public void _(Events.CacheAttached<ARTranPostBal.sourceRefNbr> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Cust. Ref. Number")]
		public void _(Events.CacheAttached<AR.Standalone.ARRegisterAlias.customerID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Outstanding Amount")]
		public void _(Events.CacheAttached<ARTranPostBal.curyBalanceAmt> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Discount Amount")]
		public void _(Events.CacheAttached<ARTranPostBal.curyPPDAmt> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Discount Date")]
		public void _(Events.CacheAttached<ARInvoice.discDate> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Amount Applied")]
		public void _(Events.CacheAttached<ARTranPostBal.curyAmt> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.IsReadOnly), true)]
		[PXCustomizeBaseAttribute(typeof(PXUIFieldAttribute), nameof(PXUIFieldAttribute.DisplayName), "Total of Payments")]
		public void _(Events.CacheAttached<ARInvoice.curyPaymentTotal> e) { }
		#endregion
	}
#nullable restore
}
