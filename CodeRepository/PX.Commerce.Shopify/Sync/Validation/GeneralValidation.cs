using PX.Commerce.Core;
using PX.Data;
using PX.Objects.CS;

namespace PX.Commerce.Shopify
{
	public class GeneralValidator : BCBaseValidator, ISettingsValidator, IExternValidator
	{
		public int Priority { get { return int.MaxValue; } }

		/// <inheritdoc/>
		public virtual void Validate(IProcessor processor)
		{
			if (processor.Operation.ConnectorType != ShopifyConstants.ShopifyConnector) return;

			string connectorName = ShopifyConstants.ShopifyName;
			if (PXAccess.FeatureInstalled<FeaturesSet.subItem>() == true)
				throw new PXException(BCMessages.FeatureNotSupported, PXMessages.LocalizeNoPrefix(BCCaptions.InventorySubitems), connectorName);
			if (PXAccess.FeatureInstalled<FeaturesSet.financialStandard>() == false)
				throw new PXException(BCMessages.FeatureRequired, PXMessages.LocalizeNoPrefix(BCCaptions.StandardFinancials), connectorName);
			if (PXAccess.FeatureInstalled<FeaturesSet.accountLocations>() == false)
				throw new PXException(BCMessages.FeatureRequired, PXMessages.LocalizeNoPrefix(BCCaptions.BusinessAccountsLocation), connectorName);
			if (PXAccess.FeatureInstalled<FeaturesSet.distributionModule>() == false)
				throw new PXException(BCMessages.FeatureRequired, PXMessages.LocalizeNoPrefix(BCCaptions.Distribution), connectorName);
		}

		/// <inheritdoc/>
		public virtual void Validate(IProcessor processor, IExternEntity entity)
		{
			RunAttributesValidation(processor, entity);
		}
	}
}
