using System;

using PX.Data;
using PX.Objects.CS;
using PX.Objects.PO;

namespace PX.Objects.PM.TaxZoneExtension
{
	public class POOrderEntryExt : PXGraphExtension<POOrderEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>()
			&& new ProjectSettingsManager().CalculateProjectSpecificTaxes;

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXFormula(typeof(Default<POOrder.projectID>))]
		protected virtual void _(Events.CacheAttached<POOrder.taxZoneID> _) {}

		/// Overrides <seealso cref="POOrderEntry.GetDefaultTaxZone(POOrder)"/>
		[PXOverride]
		public string GetDefaultTaxZone(POOrder row,
			Func<POOrder, string> base_GetDefaultTaxZone)
		{
			var project = PMProject.PK.Find(Base, row?.ProjectID);
			return !string.IsNullOrEmpty(project?.CostTaxZoneID)
				? project.CostTaxZoneID
				: base_GetDefaultTaxZone(row);
		}

		/// Overrides <seealso cref="POOrderEntry.AddPOLine(POOrderEntry.POLineS, bool)"/>
		[PXOverride]
		public void AddPOLine(POOrderEntry.POLineS aLine, bool blanked,
			Action<POOrderEntry.POLineS, bool> base_AddPOLine)
		{
			base_AddPOLine(aLine, blanked);

			if (Base.Document.Current != null)
			{
				Base.Document.Cache.SetDefaultExt<POOrder.taxZoneID>(Base.Document.Current);
			}
		}
	}
}
