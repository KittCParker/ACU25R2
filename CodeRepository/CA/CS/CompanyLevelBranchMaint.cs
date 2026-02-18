using PX.Data;
using PX.Objects.CS;
using static PX.Objects.CS.BranchMaint;

namespace PX.Objects.Localizations.CA
{
	public class CompanyLevelBranchMaint : BranchMaintExt
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();


		public virtual void _(Events.RowSelected<BranchBAccount> e)
		{
			if (LocalizationServiceExtensions.LocalizationEnabled<FeaturesSet.canadianLocalization>(this.Base))
			{
				Taxes.Cache.AllowSelect = Organization.Current != null && Organization.Current.FileTaxesByBranches.Value;
			}
		}
	}
}
