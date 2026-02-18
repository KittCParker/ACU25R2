using PX.Commerce.BigCommerce.API.WebDAV;
using PX.Commerce.Core;
using PX.Commerce.Objects;
using PX.Data;
using PX.Objects.CS;

namespace PX.Commerce.BigCommerce
{
	public class ProductValidator : BCBaseValidator, ISettingsValidator
	{
		public int Priority { get { return 0; } }

		public virtual void Validate(IProcessor iproc)
		{
			Validate<BCImageProcessor>(iproc, (processor) =>
			{
				BCBindingBigCommerce binding = processor.GetBindingExt<BCBindingBigCommerce>();
				BCWebDavClient webDavClient = BCConnector.GetWebDavClient(binding);
				var folder = webDavClient.GetFolder();
				if (folder == null) throw new PXException(BigCommerceMessages.TestConnectionFolderNotFound);
			});

			Validate<BCTemplateItemProcessor>(iproc, (processor) =>
			{
				if (PXAccess.FeatureInstalled<FeaturesSet.matrixItem>() == false)
					throw new PXException(BCMessages.MatrixFeatureRequired);

				if (processor.GetEntity().Direction == BCSyncDirectionAttribute.Export)
					return;

				if (processor.GetBindingExt<BCBindingExt>().InventoryNumberingID is null)
					throw new PXException(BigCommerceMessages.PINoInventoryNumbering);
			});

			Validate<BCStockItemProcessor>(iproc, (processor) =>
			{
				if (processor.GetEntity().Direction == BCSyncDirectionAttribute.Export)
					return;

				if (processor.GetBindingExt<BCBindingExt>().StockItemClassID is null)
					throw new PXException(BigCommerceMessages.NoStockItemClass);
			});

			Validate<BCNonStockItemProcessor>(iproc, (processor) =>
			{
				if (processor.GetEntity().Direction == BCSyncDirectionAttribute.Export)
					return;

				if (processor.GetBindingExt<BCBindingExt>().NonStockItemClassID is null)
					throw new PXException(BigCommerceMessages.NoNonStockItemClass);
			});
		}
	}
}
