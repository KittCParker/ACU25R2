using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CR;
using PX.Objects.GL.DAC;

namespace PX.Objects.PR
{
	public static class TaxSettingHelper
	{
		public static string GetTaxRegistrationIDByBranchID(PXGraph graph, int? branchID)
		{
			PXAccess.MasterCollection.Branch branch = PXAccess.GetBranch(branchID);

			return SelectFrom<BAccountR>
				.Where<BAccountR.bAccountID.IsEqual<P.AsInt>>.View.Select(graph, branch.BAccountID).TopFirst.TaxRegistrationID;
		}

		public static int? GetOrganizationBAccountID(PXCache sender, int? employeeBAccountID)
		{
			PREmployee currentEmployee = PREmployee.PK.Find(sender.Graph, employeeBAccountID);
			PXAccess.MasterCollection.Branch branch = PXAccess.GetBranchByBAccountID(currentEmployee.ParentBAccountID);

			Organization organization = Organization.PK.Find(sender.Graph, branch?.Organization.OrganizationID);

			return organization?.BAccountID;
		}

		public static int? GetBranchBAccountID(PXCache sender, int? employeeBAccountID)
		{
			PREmployee currentEmployee = PREmployee.PK.Find(sender.Graph, employeeBAccountID);
			PXAccess.MasterCollection.Branch branch = PXAccess.GetBranchByBAccountID(currentEmployee.ParentBAccountID);

			return branch?.BAccountID;
		}

		public static bool IsNotDefinedAtEmployeeLevel(bool? isEmployeeSpecific, string settingLevel)
		{
			return isEmployeeSpecific != true && settingLevel != SettingLevel.Employee;
		}

		public static int? GetEntityID(PXCache organizationCache, PXCache bAccountCache, string settingLevel, int? bAccountID)
		{
			if (bAccountID == null)
			{
				return null;
			}

			if (settingLevel == SettingLevel.Company)
			{
				return organizationCache != null ? TaxSettingHelper.GetOrganizationBAccountID(organizationCache, bAccountID) : null;
			}
			else if (settingLevel == SettingLevel.Branch)
			{
				return bAccountCache != null ? TaxSettingHelper.GetBranchBAccountID(bAccountCache, bAccountID) : null;
			}
			else if (settingLevel == SettingLevel.Employee)
			{
				return bAccountID;
			}

			return null;
		}
	}
}
