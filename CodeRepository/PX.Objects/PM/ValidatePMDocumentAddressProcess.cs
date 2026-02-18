using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CR;
using PX.Objects.CT;
using System;
using System.Collections;
using System.Collections.Generic;

namespace PX.Objects.PM
{
	public class ValidatePMDocumentAddressProcess : ValidateDocumentAddressGraph<ValidatePMDocumentAddressProcess>
	{
		#region Event Handlers
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[DocumentTypeField.List(DocumentTypeField.SetOfValues.PMRelatedDocumentTypes)]
		public virtual void _(Events.CacheAttached<ValidateDocumentAddressFilter.documentType> e) { }
		#endregion

		#region Method Overrides
		protected override IEnumerable GetAddressRecords(ValidateDocumentAddressFilter filter)
		{
			IEnumerable result = new List<UnvalidatedAddress>();
			string docTypeFilter = filter.DocumentType.Trim();

			if (docTypeFilter.Equals(DocumentTypeField.Projects))
			{
				result = AddPMProjectAddresses(filter);
			}
			else if (docTypeFilter.Equals(DocumentTypeField.ProjectsQuote))
			{
				result = AddPMQuoteAddresses(filter);
			}
			else if (docTypeFilter.Equals(DocumentTypeField.ProFormaInvoice))
			{
				result = AddProFormaInvoiceAddresses(filter);
			}

			return result;
		}
		#endregion

		#region Protected Methods
		protected virtual IEnumerable AddPMProjectAddresses(ValidateDocumentAddressFilter filter)
		{
			List<object> billAddresses = new List<object>();
			List<object> projectAddresses = new List<object>();
			object[] statusList = new String[] { ProjectStatus.Planned, ProjectStatus.Active };
			object[] parms = new object[] { (object)statusList };

			PXSelectBase<PMProject> billAddrCmd = new PXSelectJoin<PMProject,
				InnerJoin<PMAddress, On<PMProject.billAddressID, Equal<PMAddress.addressID>>>,
				Where<PMAddress.isDefaultBillAddress, Equal<False>,
				And<PMAddress.isValidated, Equal<False>,
				And<PMProject.status, In<Required<PMProject.status>>,
				And<PMProject.baseType, Equal<CTPRType.project>,
				And<PMProject.nonProject, Equal<False>>>>>>>(this);

			var projAddrCmd = new
				SelectFrom<PMProject>.
				InnerJoin<PMSiteAddress>.On<
					PMProject.siteAddressID.IsEqual<PMSiteAddress.addressID>>.
				Where<
					PMSiteAddress.isValidated.IsEqual<False>.
					And<PMSiteAddress.isDefaultBillAddress.IsEqual<False>>.
					And<PMProject.status.IsIn<@P.AsString>>.
					And<PMProject.baseType.IsEqual<CTPRType.project>>.
					And<PMProject.nonProject.IsEqual<False>>>.
				View(this);

			if (!string.IsNullOrEmpty(filter?.Country))
			{
				parms = new object[] { (object)statusList, filter.Country };
				billAddrCmd.WhereAnd<Where<PMAddress.countryID, Equal<Required<PMAddress.countryID>>>>();
				projAddrCmd.WhereAnd<Where<PMSiteAddress.countryID, Equal<Required<PMSiteAddress.countryID>>>>();
			}

			billAddresses = billAddrCmd.View.SelectMulti(parms);
			projectAddresses = projAddrCmd.View.SelectMulti(parms);

			foreach (PXResult<PMProject, PMAddress> item in billAddresses)
			{
				var pmProjectBillAddr = (PMAddress)item;
				var pmProject = (PMProject)item;

				UnvalidatedAddress address = ConvertToUnvalidatedAddress(pmProjectBillAddr, pmProject,
					documentNbr: pmProject.ContractCD,
					documentType: CR.MessagesNoPrefix.ProjectsDesc,
					status: new ProjectStatus.ListAttribute().ValueLabelDic[pmProject.Status]);

				yield return DocumentAddresses.Insert(address);
			}

			foreach (PXResult<PMProject, PMSiteAddress> item in projectAddresses)
			{
				var pmProjectAddr = (PMSiteAddress)item;
				var pmProject = (PMProject)item;

				UnvalidatedAddress address = ConvertToUnvalidatedAddress(pmProjectAddr, pmProject,
					documentNbr: pmProject.ContractCD,
					documentType: CR.MessagesNoPrefix.ProjectsDesc,
					status: new ProjectStatus.ListAttribute().ValueLabelDic[pmProject.Status]);

				yield return DocumentAddresses.Insert(address);
			}
		}

		protected virtual IEnumerable AddPMQuoteAddresses(ValidateDocumentAddressFilter filter)
		{
			List<object> quoteAddresses = new List<object>();
			List<object> shipAddresses = new List<object>();
			object[] parms = new object[] { };

			PXSelectBase<PMQuote> defaultCmdQuoteAddr = new PXSelectJoin<PMQuote,
				InnerJoin<CRAddress, On<PMQuote.opportunityAddressID, Equal<CRAddress.addressID>>>,
				Where<CRAddress.isValidated, Equal<False>,
				And<PMQuote.quoteType, Equal<CRQuoteTypeAttribute.project>,
				And<Where<CRAddress.isDefaultAddress, Equal<False>,
				Or<PMQuote.bAccountID, IsNull, And<PMQuote.contactID, IsNull>>>>>>>(this);

			PXSelectBase<PMQuote> defaultCmdShipAddr = new PXSelectJoin<PMQuote,
				InnerJoin<CRShippingAddress, On<PMQuote.shipAddressID, Equal<CRShippingAddress.addressID>>>,
				Where<CRShippingAddress.isDefaultAddress, Equal<False>,
				And<CRShippingAddress.isValidated, Equal<False>,
				And<PMQuote.quoteType, Equal<CRQuoteTypeAttribute.project>>>>>(this);

			if (!string.IsNullOrEmpty(filter?.Country))
			{
				parms = new object[] { filter.Country };
				defaultCmdQuoteAddr.WhereAnd<Where<CRAddress.countryID, Equal<Required<CRAddress.countryID>>>>();
				defaultCmdShipAddr.WhereAnd<Where<CRShippingAddress.countryID, Equal<Required<CRShippingAddress.countryID>>>>();
			}

			quoteAddresses = defaultCmdQuoteAddr.View.SelectMulti(parms);
			shipAddresses = defaultCmdShipAddr.View.SelectMulti(parms);

			foreach (PXResult<PMQuote, CRAddress> item in quoteAddresses)
			{
				var pmQuoteAddress = (CRAddress)item;
				var pmQuote = (PMQuote)item;

				UnvalidatedAddress address = ConvertToUnvalidatedAddress(pmQuoteAddress, pmQuote,
					documentNbr: pmQuote.QuoteNbr,
					documentType: CR.MessagesNoPrefix.ProjectsQuoteDesc,
					status: new PMQuoteStatusAttribute().ValueLabelDic[pmQuote.Status]);

				yield return DocumentAddresses.Insert(address);
			}

			foreach (PXResult<PMQuote, CRShippingAddress> item in shipAddresses)
			{
				var pmShipAddr = (CRShippingAddress)item;
				var pmQuote = (PMQuote)item;

				UnvalidatedAddress address = ConvertToUnvalidatedAddress(pmShipAddr, pmQuote,
					documentNbr: pmQuote.QuoteNbr,
					documentType: CR.MessagesNoPrefix.ProjectsQuoteDesc,
					status: new PMQuoteStatusAttribute().ValueLabelDic[pmQuote.Status]);

				yield return DocumentAddresses.Insert(address);
			}
		}

		protected virtual IEnumerable AddProFormaInvoiceAddresses(ValidateDocumentAddressFilter filter)
		{
			object[] statusList = new string[] { ProformaStatus.OnHold, ProformaStatus.Open };

			var billAddressCmd = new
				SelectFrom<PMProforma>.
				InnerJoin<PMAddress>.On<
					PMProforma.billAddressID.IsEqual<PMAddress.addressID>>.
				Where<
					PMAddress.isValidated.IsEqual<False>.
					And<PMAddress.isDefaultBillAddress.IsEqual<False>>.
					And<PMProforma.status.IsIn<@P.AsString>>>.
				View(this);

			var shipAddressCmd = new
				SelectFrom<PMProforma>.
				InnerJoin<PMShippingAddress>.On<
					PMProforma.shipAddressID.IsEqual<PMShippingAddress.addressID>>.
				Where<
					PMShippingAddress.isValidated.IsEqual<False>.
					And<PMShippingAddress.isDefaultBillAddress.IsEqual<False>>.
					And<PMProforma.status.IsIn<@P.AsString>>>.
				View(this);

			object[] parms = new object[] { (object)statusList  };
			if (!string.IsNullOrEmpty(filter?.Country))
			{
				parms = new object[] { (object)statusList, filter.Country };
				billAddressCmd.WhereAnd<Where<PMAddress.countryID.IsEqual<@P.AsString>>>();
				shipAddressCmd.WhereAnd<Where<PMShippingAddress.countryID.IsEqual<@P.AsString>>>();
			}
			var billAddresses = billAddressCmd.View.SelectMulti(parms);
			var shippAddresses = shipAddressCmd.View.SelectMulti(parms);

			foreach(PXResult<PMProforma, PMAddress> item in billAddresses)
			{
				var proformaAddress = (PMAddress)item;
				var proforma = (PMProforma)item;
				UnvalidatedAddress address = ConvertToUnvalidatedAddress(proformaAddress, proforma,
					documentNbr: proforma.RefNbr,
					documentType: CR.MessagesNoPrefix.ProFormaInvoiceDesc,
					status: new ProformaStatus.ListAttribute().ValueLabelDic[proforma.Status] );

				yield return DocumentAddresses.Insert(address);
			}

			foreach (PXResult<PMProforma, PMShippingAddress> item in shippAddresses)
			{
				var proformaAddress = (PMShippingAddress)item;
				var proforma = (PMProforma)item;
				UnvalidatedAddress address = ConvertToUnvalidatedAddress(proformaAddress, proforma,
					documentNbr: proforma.RefNbr,
					documentType: CR.MessagesNoPrefix.ProFormaInvoiceDesc,
					status: new ProformaStatus.ListAttribute().ValueLabelDic[proforma.Status]);

				yield return DocumentAddresses.Insert(address);
			}
		}
		#endregion
	}
}
