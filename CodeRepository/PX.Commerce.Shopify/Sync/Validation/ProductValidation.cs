using PX.Commerce.Core;
using PX.Commerce.Objects;
using PX.Data;
using PX.Objects.CS;

namespace PX.Commerce.Shopify
{
	public class ProductValidator : BCBaseValidator, ISettingsValidator
	{
		public int Priority { get { return 0; } }

		public virtual void Validate(IProcessor iproc)
		{
			Validate<SPTemplateItemProcessor>(iproc, (processor) =>
			{
				if (PXAccess.FeatureInstalled<FeaturesSet.matrixItem>() == false)
					throw new PXException(BCMessages.MatrixFeatureRequired);

				if (processor.GetEntity().Direction == BCSyncDirectionAttribute.Export)
					return;

				if (processor.GetBindingExt<BCBindingExt>().InventoryNumberingID is null)
					throw new PXException(ShopifyMessages.PINoInventoryNumbering);
			});

			Validate<SPStockItemProcessor>(iproc, (processor) =>
			{
				if (processor.GetEntity().Direction == BCSyncDirectionAttribute.Export)
					return;

				if (processor.GetBindingExt<BCBindingExt>().StockItemClassID is null)
					throw new PXException(ShopifyMessages.PINoStockItemClass);
			});

			Validate<SPNonStockItemProcessor>(iproc, (processor) =>
			{
				if (processor.GetEntity().Direction == BCSyncDirectionAttribute.Export)
					return;

				if (processor.GetBindingExt<BCBindingExt>().NonStockItemClassID is null)
					throw new PXException(ShopifyMessages.PINoNonStockItemClass);
			});
		}
	}
}
