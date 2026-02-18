#nullable enable

using System;

using PX.CS.Contracts.Interfaces;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP;
using PX.Objects.CS;
using PX.Objects.PO;

namespace PX.Objects.PM
{
	public class APInvoiceEntryProjectExternalTax : PXGraphExtension<APInvoiceEntryExternalTax, APInvoiceEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.avalaraTax>()
			&& PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>()
			&& new ProjectSettingsManager().CalculateProjectSpecificTaxes;

		/// Overrides <seealso cref="APInvoiceEntryExternalTax.GetToAddress(APInvoice)"/>
		[PXOverride]
		public IAddressLocation? GetToAddress(APInvoice? invoice,
			Func<APInvoice?, IAddressLocation?> base_GetToAddress)
			=> GetAddressFromProject(invoice?.ProjectID) ?? base_GetToAddress(invoice);

		/// Overrides <seealso cref="APInvoiceEntryExternalTax.GetToAddress(APInvoice, APTran)"/>
		[PXOverride]
		public IAddressLocation? GetToAddress(APInvoice? invoice, APTran? transaction,
			Func<APInvoice?, APTran?, IAddressLocation?> base_GetToAddress)
		{
			if (transaction == null)
				return base_GetToAddress(invoice, transaction);

			if (string.IsNullOrEmpty(transaction.POOrderType) || transaction.POOrderType == POOrderType.RegularSubcontract)
				return GetAddressFromProject(transaction.ProjectID) ?? base_GetToAddress(invoice, transaction);

			if (transaction.POOrderType != POOrderType.RegularOrder || string.IsNullOrEmpty(transaction.PONbr))
				return base_GetToAddress(invoice, transaction);

			POShipAddress address = SelectFrom<POShipAddress>
				.InnerJoin<POOrder>.On<POOrder.shipAddressID.IsEqual<POShipAddress.addressID>>
				.Where<POOrder.orderType.IsEqual<P.AsString>.And<POOrder.orderNbr.IsEqual<P.AsString>>>
				.View.ReadOnly.Select(Base, transaction.POOrderType, transaction.PONbr);
			return address ?? base_GetToAddress(invoice, transaction);
		}

		protected virtual PMAddress? GetAddressFromProject(int? projectID)
		{
			if (projectID == null || projectID == ProjectDefaultAttribute.NonProject())
				return null;

			PMAddress address = SelectFrom<PMAddress>
				.InnerJoin<PMProject>.On<PMProject.siteAddressID.IsEqual<PMAddress.addressID>>
				.Where<PMProject.contractID.IsEqual<P.AsInt>>
				.View.ReadOnly.Select(Base, projectID);
			return address;
		}
	}
}
