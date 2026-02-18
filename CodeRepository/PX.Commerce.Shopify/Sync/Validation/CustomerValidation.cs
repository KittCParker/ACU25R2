using System;
using PX.Commerce.Core;
using PX.Commerce.Objects;
using PX.Commerce.Shopify.API.GraphQL;
using PX.Data;
using PX.Objects.AR;
using PX.Objects.CS;

namespace PX.Commerce.Shopify
{
	public class CustomerValidator : BCBaseValidator, ISettingsValidator, IExternValidator
	{
		public int Priority { get { return 0; } }

		public virtual void Validate(IProcessor iproc)
		{
			Validate<SPCustomerProcessor>(iproc, (processor) =>
			{
				BCBinding binding = processor.GetBinding();
				BCBindingExt storeExt = processor.GetBindingExt<BCBindingExt>();
				if (storeExt.CustomerNumberingID == null && BCDimensionMaskAttribute.GetAutoNumbering(CustomerRawAttribute.DimensionName) == null)
					throw new PXException(ShopifyMessages.NoCustomerNumbering);

				//Validate  length of segmented key and Number sequence matches
				BCDimensionMaskAttribute.VerifyNumberSequenceLength(storeExt.CustomerNumberingID, storeExt.CustomerTemplate, CustomerRawAttribute.DimensionName, binding.BranchID, processor.Accessinfo.BusinessDate);


				if (storeExt.CustomerClassID == null)
				{
					ARSetup arSetup = PXSelect<ARSetup>.Select(processor);
					if (arSetup.DfltCustomerClassID == null)
						throw new PXException(ShopifyMessages.NoCustomerClass);
				}

			});
			Validate<SPLocationProcessor>(iproc, (processor) =>
			{
				BCBinding binding = processor.GetBinding();
				BCBindingExt storeExt = processor.GetBindingExt<BCBindingExt>();
				if (storeExt.CustomerNumberingID == null && BCDimensionMaskAttribute.GetAutoNumbering(CustomerRawAttribute.DimensionName) == null)
					throw new PXException(ShopifyMessages.NoCustomerNumbering);
				if (storeExt.LocationNumberingID == null && BCDimensionMaskAttribute.GetAutoNumbering(LocationActiveAttribute.DimensionName) == null)
					throw new PXException(ShopifyMessages.NoLocationNumbering);

				//Validate  length of segmented key and Number sequence matches
				BCDimensionMaskAttribute.VerifyNumberSequenceLength(storeExt.LocationNumberingID, storeExt.LocationTemplate, LocationActiveAttribute.DimensionName, binding.BranchID, processor.Accessinfo.BusinessDate);


			});
		}

		public virtual void Validate(IProcessor iproc, IExternEntity ientity)
		{
			Validate<SPCustomerProcessor, CustomerDataGQL>(iproc, ientity, (processor, entity) =>
			{
				if(String.IsNullOrWhiteSpace(entity.Email) && String.IsNullOrWhiteSpace(entity.Phone))
					throw new PXException(ShopifyMessages.NoRequiredField, PXMessages.LocalizeNoPrefix(BCAPICaptions.EmailOrPhone), PXMessages.LocalizeNoPrefix(BCAPICaptions.Customer));
			});
		}
	}
}
