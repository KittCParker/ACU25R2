using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.CS.DAC;
using PX.Objects.GL.DAC;

namespace PX.Objects.PR
{
	public class PRxOrganizationMaint : PXGraphExtension<OrganizationMaint>
	{
		public SelectFrom<PRTaxReportingAccount>.Where<PRTaxReportingAccount.bAccountID.IsEqual<OrganizationBAccount.bAccountID.FromCurrent>>.View TaxReportingAccount;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.payrollCAN>() || PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
		}

		protected virtual void OrganizationBAccount_RowSelected(PXCache cache, PXRowSelectedEventArgs e)
		{
			OrganizationBAccount orgBAccount = e.Row as OrganizationBAccount;
			Organization org = SelectFrom<Organization>.Where<Organization.bAccountID.IsEqual<P.AsInt>>.View.Select(Base, orgBAccount.BAccountID);
			TaxReportingAccount.Cache.AllowSelect = org != null && org.FileTaxesByBranches == false;
		}
	}
}
