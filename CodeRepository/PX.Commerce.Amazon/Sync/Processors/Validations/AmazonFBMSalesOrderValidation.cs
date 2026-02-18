using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.SO;

namespace PX.Commerce.Amazon
{
	public class AmazonFBMSalesOrderValidator : BCBaseValidator, ISettingsValidator, ILocalValidator
	{
		public int Priority { get { return 0; } }

		public virtual void Validate(IProcessor iproc)
		{
			Validate<AmazonFBMSalesOrderProcessor>(iproc, (processor) =>
			{
				BCEntity entity = processor.GetEntity();
				BCBinding store = processor.GetBinding();
				BCBindingExt storeExt = processor.GetBindingExt<BCBindingExt>();

				//Branch
				if (store.BranchID == null)
					throw new PXException(AmazonMessages.NoBranch);

				ARSetup arSettype = PXSelect<ARSetup>.Select(processor);
				if (arSettype?.MigrationMode == true)
					throw new PXException(BCMessages.MigrationModeOnSO);
			});
		}

		public void Validate(IProcessor iproc, ILocalEntity ilocal)
		{
			Validate<AmazonFBMSalesOrderProcessor, SalesOrder>(iproc, ilocal, (processor, entity) =>
			{
				BCBinding store = processor.GetBinding();
				BCBindingExt storeExt = processor.GetBindingExt<BCBindingExt>();
				BCBindingAmazon bindingAmazon = processor.GetBindingExt<BCBindingAmazon>();
				if (storeExt.PostDiscounts == BCPostDiscountAttribute.DocumentDiscount && entity.DiscountDetails?.Count > 0 && PXAccess.FeatureInstalled<FeaturesSet.customerDiscounts>() == false)
					throw new PXException(BCMessages.DocumentDiscountSOMsg);

				if (string.IsNullOrEmpty(bindingAmazon.SellerFulfilledOrderType))
                    throw new PXException(AmazonMessages.CannotProcessBecauseofSellerFulfilledOrderTypeIsEmpty);

                var orderType = SOOrderType.PK.Find(processor, bindingAmazon.SellerFulfilledOrderType);
				if (orderType?.GetExtension<SOOrderTypeExt>().EncryptAndPseudonymizePII != true)
					throw new PXException(AmazonMessages.PIIDisabled, orderType?.OrderType);
			});
		}
	}
}
