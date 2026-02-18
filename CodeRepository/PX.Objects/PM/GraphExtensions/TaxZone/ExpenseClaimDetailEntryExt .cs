using PX.Data;
using PX.Objects.CS;
using PX.Objects.EP;
using System;

namespace PX.Objects.PM.TaxZoneExtension
{
	public class ExpenseClaimDetailEntryExt : PXGraphExtension<ExpenseClaimDetailEntry>
	{
		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Default<EPExpenseClaimDetails.contractID>))]
		protected virtual void EPExpenseClaimDetails_TaxZoneID_CacheAttached(PXCache cache)
		{
		}

		public static bool IsActive()
		{
			if (!PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>())
				return false;

			ProjectSettingsManager settings = new ProjectSettingsManager();
			return settings.CalculateProjectSpecificTaxes;
		}

		/// Overrides <seealso cref="ExpenseClaimDetailEntry.GetDefaultTaxZone(EPExpenseClaimDetails)"/>
		[PXOverride]
		public string GetDefaultTaxZone(EPExpenseClaimDetails row,
			Func<EPExpenseClaimDetails, string> base_GetDefaultTaxZone)
		{
			PMProject project = PMProject.PK.Find(Base, row?.ContractID);
			if (project != null && !string.IsNullOrEmpty(project.CostTaxZoneID))
			{
				return project.CostTaxZoneID;
			}
			else
			{
				return base_GetDefaultTaxZone(row);
			}
		}
	}
}
