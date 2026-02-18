using System.Collections;

using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.DependencyInjection;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.Portals.SP.DAC;
using PX.Objects.Portals.SP.Extensions;
using static PX.Data.PXAccess;

namespace PX.Objects.Portals
{
	#nullable disable
	public class SPPaymentsMaint : PXGraph<SPPaymentsMaint>, IGraphWithInitialization
	{
		public virtual void Initialize()
		{
			foreach (string action in Actions.Keys)
			{
				Actions[action].SetVisible(false);
			}
		}
	}

	public class SPPaymentsMaintExt : SPBaseExt<SPPaymentsMaint, ARPayment>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
		}

		#region Select

		[PXCopyPasteHiddenView]
		public SelectFrom<SPARPayment>
				.InnerJoin<BAccount>.On<BAccount.bAccountID.IsEqual<SPARPayment.customerID>>
				.LeftJoin<CustomerPaymentMethod>.On<CustomerPaymentMethod.pMInstanceID.IsEqual<SPARPayment.pMInstanceID>>
			.Where<SPARPayment.customerID.IsInSequence<Restriction.PortalCustomers>
				.And<SPARPayment.docType.IsNotIn<ARPaymentType.refund, ARPaymentType.cashSale, ARPaymentType.cashReturn>>>
			.OrderBy<SPARPayment.docDate.Desc>
			.View Payments;

		#endregion

		#region Action
		public PXAction<SPARPayment> ViewDetails;
		[PXUIField(DisplayName = "View Payment", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Visible = false)]
		[PXButton]
		public virtual IEnumerable viewDetails(PXAdapter adapter)
		{
			var graph = PXGraph.CreateInstance<SPPaymentDetailsMaint>();
			graph.Clear();
			var current = new SelectFrom<ARPayment>
				.Where<ARPayment.docType.IsEqual<SPARPayment.docType.FromCurrent>
					.And<ARPayment.refNbr.IsEqual<SPARPayment.refNbr.FromCurrent>>>
				.View(Base).SelectSingle();
			graph.CurrentDocument.Current = current;
			PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.InlineWindow);
			return adapter.Get();
		}
		#endregion

		#region CacheAttached
		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[CuryText(typeof(SPARPayment.curyID))]
		public void _(Events.CacheAttached<SPARPayment.curyOrigDocAmt> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[CuryText(typeof(SPARPayment.curyID))]
		[PXUIField(DisplayName = "Unapplied Balance")]
		public void _(Events.CacheAttached<SPARPayment.curyUnappliedBal> e) { }

		[PXMergeAttributes(Method = MergeMethod.Merge)]
		[CuryText(typeof(SPARPayment.curyID))]
		[PXUIField(DisplayName = "Cash Discount Taken")]
		public void _(Events.CacheAttached<SPARPayment.curyDiscTaken> e) { }

		#endregion
	}
#nullable restore
}
