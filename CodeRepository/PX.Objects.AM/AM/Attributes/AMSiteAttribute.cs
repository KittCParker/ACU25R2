using PX.Data;
using PX.Objects.IN;

namespace PX.Objects.AM.Attributes
{
	public class AMSiteAttribute : SiteAttribute
	{
		public AMSiteAttribute()
		{
			if (PXAccess.FeatureInstalled<CS.FeaturesSet.multipleBaseCurrencies>())
			{
				var restrictor = new PX.Objects.IN.Attributes.RestrictorWithParametersAttribute(typeof(Where<INSite.baseCuryID, Equal<Current<AccessInfo.baseCuryID>>>),
				Messages.BranchBaseCurrencyDifference,
				typeof(INSite.branchID), typeof(Current<AccessInfo.branchID>));
				_Attributes.Add(restrictor);
			}
		}
	}
}
