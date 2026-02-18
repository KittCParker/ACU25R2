using PX.Data;
using PX.Objects.AP;
using PX.Objects.CS;

using APQuickCheck = PX.Objects.AP.Standalone.APQuickCheck;

namespace PX.Objects.PM.TaxZoneExtension
{
	public class APQuickCheckEntryTaxZoneExtension : PXGraphExtension<APQuickCheckEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>()
			&& new ProjectSettingsManager().CalculateProjectSpecificTaxes;

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Default<APQuickCheck.projectID>))]
		protected virtual void _(Events.CacheAttached<APQuickCheck.taxZoneID> _) {}

		protected virtual void _(Events.FieldDefaulting<APQuickCheck, APQuickCheck.taxZoneID> e)
		{
			var check = e.Row;
			if (check == null)
				return;

			var project = PMProject.PK.Find(Base, check.ProjectID);
			if (!string.IsNullOrEmpty(project?.CostTaxZoneID))
				e.NewValue = project.CostTaxZoneID;
		}
	}
}
