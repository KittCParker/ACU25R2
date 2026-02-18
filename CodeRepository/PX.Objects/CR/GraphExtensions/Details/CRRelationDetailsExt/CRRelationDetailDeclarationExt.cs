using PX.Data;
using PX.Objects.AP;
using PX.Objects.AR;
using PX.Objects.EP;
using PX.Objects.PO;
using PX.Objects.SO;

namespace PX.Objects.CR.Extensions
{
	/// <summary>
	/// Relations details mapping
	/// </summary>
	public abstract class CRRelationDetailDeclarationExt<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph, new()
	{
		#region CRRelationDetail Declaration

		[CRRelationDetail(
			statusField: typeof(APInvoice.status),
			descriptionField: typeof(APInvoice.docDesc),
			ownerField: typeof(APInvoice.employeeID),
			documentDateField: typeof(APInvoice.docDate))]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		protected virtual void _(Events.CacheAttached<APInvoice.refNbr> e) { }

		[CRRelationDetail(
			statusField: typeof(ARInvoice.status),
			descriptionField: typeof(ARInvoice.docDesc),
			ownerField: typeof(ARInvoice.ownerID),
			documentDateField: typeof(ARInvoice.docDate))]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		protected virtual void _(Events.CacheAttached<ARInvoice.refNbr> e) { }

		[CRRelationDetail(
			statusField: typeof(BAccount.status),
			descriptionField: null,
			ownerField: typeof(BAccount.ownerID),
			documentDateField: null)]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		protected virtual void _(Events.CacheAttached<BAccount.bAccountID> e) { }

		[CRRelationDetail(
			statusField: typeof(CRCampaign.status),
			descriptionField: typeof(CRCampaign.description),
			ownerField: typeof(CRCampaign.ownerID),
			documentDateField: typeof(CRCampaign.startDate))]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		protected virtual void _(Events.CacheAttached<CRCampaign.campaignID> e) { }

		[CRRelationDetail(
			statusField: typeof(CRCase.status),
			descriptionField: typeof(CRCase.subject),
			ownerField: typeof(CRCase.ownerID),
			documentDateField: typeof(CRCase.createdDateTime))]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		protected virtual void _(Events.CacheAttached<CRCase.caseCD> e) { }

		[CRRelationDetail(
			statusField: typeof(Contact.status),
			descriptionField: null,
			ownerField: typeof(Contact.ownerID),
			documentDateField: null)]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		protected virtual void _(Events.CacheAttached<Contact.contactID> e) { }

		[CRRelationDetail(
			statusField: typeof(Customer.status),
			descriptionField: null,
			ownerField: typeof(Customer.ownerID),
			documentDateField: null)]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		protected virtual void _(Events.CacheAttached<Customer.bAccountID> e) { }

		[CRRelationDetail(
			statusField: typeof(CREmployee.vStatus),
			descriptionField: null,
			ownerField: null,
			documentDateField: null)]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		protected virtual void _(Events.CacheAttached<CREmployee.bAccountID> e) { }

		[CRRelationDetail(
			statusField: typeof(EPExpenseClaimDetails.status),
			descriptionField: null,
			ownerField: null,
			documentDateField: typeof(EPExpenseClaimDetails.expenseDate))]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		protected virtual void _(Events.CacheAttached<EPExpenseClaimDetails.claimDetailCD> e) { }

		[CRRelationDetail(
			statusField: typeof(CRLead.status),
			descriptionField: null,
			ownerField: typeof(CRLead.ownerID),
			documentDateField: null)]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		protected virtual void _(Events.CacheAttached<CRLead.contactID> e) { }

		[CRRelationDetail(
			statusField: typeof(CROpportunity.status),
			descriptionField: typeof(CROpportunity.subject),
			ownerField: typeof(CROpportunity.ownerID),
			documentDateField: null)]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		protected virtual void _(Events.CacheAttached<CROpportunity.opportunityID> e) { }

		[CRRelationDetail(
			statusField: typeof(POOrder.status),
			descriptionField: typeof(POOrder.orderDesc),
			ownerField: typeof(POOrder.ownerID),
			documentDateField: typeof(POOrder.orderDate))]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		protected virtual void _(Events.CacheAttached<POOrder.orderNbr> e) { }

		[CRRelationDetail(
			statusField: typeof(SOOrder.status),
			descriptionField: typeof(SOOrder.orderDesc),
			ownerField: typeof(SOOrder.ownerID),
			documentDateField: typeof(SOOrder.orderDate))]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		protected virtual void _(Events.CacheAttached<SOOrder.orderNbr> e) { }

		[CRRelationDetail(
			statusField: typeof(CRQuote.status),
			descriptionField: typeof(CRQuote.subject),
			ownerField: typeof(CRQuote.ownerID),
			documentDateField: typeof(CRQuote.documentDate))]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		protected virtual void _(Events.CacheAttached<CRQuote.quoteID> e) { }

		[CRRelationDetail(
			statusField: typeof(Vendor.vStatus),
			descriptionField: null,
			ownerField: typeof(Vendor.ownerID),
			documentDateField: null)]
		[PXMergeAttributes(Method = MergeMethod.Append)]
		protected virtual void _(Events.CacheAttached<Vendor.bAccountID> e) { }

		#endregion
	}
}
