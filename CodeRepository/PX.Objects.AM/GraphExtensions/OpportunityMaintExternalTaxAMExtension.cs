using System;
using PX.Data;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.TX;
using PX.Objects.IN;
using PX.Objects.GL;
using PX.CS.Contracts.Interfaces;

namespace PX.Objects.AM.GraphExtensions
{
	[PXProtectedAccess(typeof(OpportunityMaintExternalTax))]
	public abstract class OpportunityMaintExternalTaxAMExtension : PXGraphExtension<OpportunityMaintExternalTax, OpportunityMaint.SalesTax, OpportunityMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.manufacturingEstimating>() && PXAccess.FeatureInstalled<FeaturesSet.avalaraTax>();
		}

		/// Uses <seealso cref="OpportunityMaintExternalTax.GetFromAddress(CROpportunity)"/>
		[PXProtectedAccess] protected abstract IAddressLocation GetFromAddress(CROpportunity opportunity);

		/// Uses <seealso cref="OpportunityMaintExternalTax.GetToAddress(CROpportunity)"/>
		[PXProtectedAccess] protected abstract IAddressLocation GetToAddress(CROpportunity opportunity);

		public delegate TaxProvider.GetTaxRequest BuildGetTaxRequestDelegate(CROpportunity order);
		/// Overrides <seealso cref="OpportunityMaintExternalTax.BuildGetTaxRequest(CROpportunity)"/>
		[PXOverride]
		public TaxProvider.GetTaxRequest BuildGetTaxRequest(CROpportunity order,
			BuildGetTaxRequestDelegate base_BuildGetTaxRequest)
		{
			if (order == null)
				throw new PXArgumentException(nameof(order));

			TaxProvider.GetTaxRequest request = new TaxProvider.GetTaxRequest();
			request = base_BuildGetTaxRequest(order);

			IAddressLocation addressFrom = GetFromAddress(order);
			IAddressLocation addressTo = GetToAddress(order);

			var sel = PXSelectJoin<AMEstimateReference,
				InnerJoin<AMEstimateItem, On<AMEstimateReference.estimateID, Equal<AMEstimateItem.estimateID>,
				And<AMEstimateReference.revisionID, Equal<AMEstimateItem.revisionID>>>,
				InnerJoin<TaxCategory ,On<AMEstimateReference.taxCategoryID,Equal<TaxCategory.taxCategoryID>,
					And<TaxCategory.taxCatFlag,Equal<True>>>,
				LeftJoin<InventoryItem, On<InventoryItem.inventoryCD, Equal<AMEstimateItem.inventoryCD>>,
				LeftJoin<Account, On<Account.accountID, Equal<InventoryItem.salesAcctID>>>>>>,
				Where<AMEstimateReference.opportunityID, Equal<Required<AMEstimateReference.opportunityID>>>>
				.Select(Base, order.OpportunityID);

			foreach (PXResult<AMEstimateReference, AMEstimateItem, TaxCategory, InventoryItem, Account> res in sel)
			{
				AMEstimateItem estimateItem = (AMEstimateItem)res;
				AMEstimateReference tran = (AMEstimateReference)res;
				InventoryItem item = (InventoryItem)res;
				Account salesAccount = (Account)res;

				var line = new TaxProvider.TaxCartItem();
				line.Index = tran.TaxLineNbr ?? 0;
				line.UnitPrice = tran.CuryUnitPrice.GetValueOrDefault();
				line.Amount = tran.CuryExtPrice.GetValueOrDefault();
				line.Description = estimateItem.ItemDesc;
				line.DestinationAddress = AddressConverter.ConvertTaxAddress(addressTo);
				line.OriginAddress = AddressConverter.ConvertTaxAddress(addressFrom);
				line.ItemCode = item.InventoryCD;
				line.Quantity = Math.Abs(estimateItem.OrderQty.GetValueOrDefault());
				line.UOM = estimateItem.UOM;
				line.Discounted = false;
				line.RevAcct = salesAccount.AccountCD;
				line.TaxCode = tran.TaxCategoryID;
				if (!string.IsNullOrEmpty(item.HSTariffCode))
				{
					line.CommodityCode = new PX.TaxProvider.CommodityCode(item.CommodityCodeType, item.HSTariffCode);
				}
				request.CartItems.Add(line);
			}
			return request;
		}
	}
}
