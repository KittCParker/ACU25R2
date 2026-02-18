using PX.Common;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PM;
using System;

namespace PX.Objects.AM
{
	public class MatlWizard1Ext : PXGraphExtension<MatlWizard1>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		/// Overrides <seealso cref="MatlWizard1.GetMaterialBaseQtyAvail(AMProdMatl, int?)"/>
		[PXOverride]
		public decimal GetMaterialBaseQtyAvail(AMProdMatl amprodmatl, int? costCenterID,
			Func<AMProdMatl, int?, decimal> base_GetMaterialBaseQtyAvail)
		{
			if (costCenterID == null)
				return base_GetMaterialBaseQtyAvail(amprodmatl, costCenterID);

			var inventoryItem = InventoryItem.PK.Find(Base, amprodmatl.InventoryID);
			var projectAccountingMode = PMProject.PK.Find(Base, amprodmatl.ProjectID)?.AccountingMode;

			if (projectAccountingMode.IsIn(ProjectAccountingModes.Valuated, ProjectAccountingModes.ProjectSpecific)
				&& inventoryItem?.DefaultInventorySourceForProjects == InventorySourceType.FreeStock)
			{
				return base_GetMaterialBaseQtyAvail(amprodmatl, null);
			}

			return base_GetMaterialBaseQtyAvail(amprodmatl, costCenterID);
		}
	}
}
