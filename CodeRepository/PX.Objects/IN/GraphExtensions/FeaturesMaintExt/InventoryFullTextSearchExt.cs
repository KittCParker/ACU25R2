using CommonServiceLocator;
using PX.Common;
using PX.Data;
using PX.Data.Services;
using PX.Objects.CS;
using PX.Objects.IN.DAC;
using System.Linq;

namespace PX.Objects.IN.GraphExtensions.FeaturesMaintExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class InventoryFullTextSearchExt : PXGraphExtension<FeaturesMaint>
	{
		protected virtual void _(Events.FieldVerifying<FeaturesSet, FeaturesSet.inventoryFullTextSearch> e)
		{
			if (e.Row.DistributionModule != true ||
				e.OldValue == e.NewValue || (bool)e.NewValue != true || e.ExternalCall != true) return;

			var isFTSAvailable = IsFTSAvailable();
			e.NewValue = isFTSAvailable;
			if(!isFTSAvailable)
				throw new PXSetPropertyException(e.Row, Messages.FullTextSearchIsDisabled);

			CheckFTSUsageInOtherTenants(e.Cache, e.Row, out var newValue);
			e.NewValue = newValue;

			if (newValue)
			{
				PXUIFieldAttribute.SetWarning<FeaturesSet.inventoryFullTextSearch>(e.Cache, e.Row, Messages.FullTextSearchIndexShouldBeRebuiltToUseFeature);
			}
		}

		protected virtual void _(Events.RowSelected<FeaturesSet> e)
		{
			PXUIFieldAttribute.SetVisible<FeaturesSet.inventoryFullTextSearch>(e.Cache, e.Row, IsSqlDialectAllowedForFTS());

			if (e?.Row == null || e.Row.InventoryFullTextSearch != true) return;

			if (!IsFTSAvailable())
			{
				PXUIFieldAttribute.SetWarning<FeaturesSet.inventoryFullTextSearch>(e.Cache, e.Row, Messages.FullTextSearchIsDisabled);
			}
		}

		protected virtual bool IsSqlDialectAllowedForFTS()
		{
			return InventoryFullTextSearchHelper.IsSqlDialectAllowedForFTS();
		}

		protected virtual bool IsFTSAvailable()
		{
			return InventoryFullTextSearchHelper.IsFTSAvailable();
		}

		private void CheckFTSUsageInOtherTenants(PXCache cache, FeaturesSet featuresSet, out bool newValue)
		{
			newValue = true;
			int companyID = PX.Data.Update.PXInstanceHelper.CurrentCompany;

			ICompanyService companyService = ServiceLocator.Current.GetInstance<ICompanyService>();

			var otherCompaniesWithFeatureEnabled = companyService.GetOtherCompanyNamesWithEnabledFeature(companyID, nameof(FeaturesSet.InventoryFullTextSearch));
			var otherCompaniesWithExistingIndex = companyService.GetOtherCompanyNamesHavingAnyData(companyID, nameof(InventorySearchIndex));

			if (otherCompaniesWithFeatureEnabled.Any() || otherCompaniesWithExistingIndex.Any())
			{
				var allCompanies = otherCompaniesWithFeatureEnabled.Concat(otherCompaniesWithExistingIndex).Distinct();
				var message = string.Format(Messages.FullTextSearchIsUsedByOtherTenants, string.Join(", ", allCompanies));
				if (Base.Features.View.Ask(message, MessageButtons.YesNo) != WebDialogResult.Yes)
				{
					newValue = false;
				}
			}
		}
	}
}
