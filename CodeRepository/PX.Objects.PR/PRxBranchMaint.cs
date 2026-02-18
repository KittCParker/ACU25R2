using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.GL.DAC;
using static PX.Objects.CS.BranchMaint;

namespace PX.Objects.PR
{
	public class PRxBranchMaint : PXGraphExtension<BranchMaint>
	{
		public SelectFrom<PRTaxReportingAccount>.Where<PRTaxReportingAccount.bAccountID.IsEqual<BranchBAccount.bAccountID.FromCurrent>>.View TaxReportingAccount;

		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.payrollCAN>() || PXAccess.FeatureInstalled<FeaturesSet.canadianLocalization>();
		}

		protected virtual void BranchBAccount_RowSelected(PXCache cache, PXRowSelectedEventArgs e)
		{
			BranchBAccount branchBAccount = e.Row as BranchBAccount;
			Organization org = Organization.PK.Find(Base, branchBAccount.OrganizationID);
				TaxReportingAccount.Cache.AllowSelect = org != null && org.FileTaxesByBranches == true;
		}
	}
}
