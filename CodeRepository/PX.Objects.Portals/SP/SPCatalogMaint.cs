using System.Collections;
using System.Linq;
using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.Portals.SP.DAC;
using PX.Objects.Portals.SP.Extensions;

namespace PX.Objects.Portals;

#nullable disable
public class SPCatalogMaint : PXGraph<SPCatalogMaint>
{
	#region Selects
	[PXFilterable]
	public SelectFrom<SPInventoryItem>.OrderBy<SPInventoryItem.inventoryCD.Asc>.View FilteredItems;

	protected virtual IEnumerable filteredItems() => GetExtension<SPCatalogMaintExt>()?.FetchItems();
	#endregion

	public override object GetStateExt(string viewName, object data, string fieldName)
	{
		if (fieldName == nameof(SPInventoryItem.CategoryID))
		{
			var categories = PXSelectOrderBy<INCategory, OrderBy<Asc<INCategory.description>>>
				.Select(this)
				.FirstTableItems
				.ToArray();

			PXIntListAttribute.SetList<SPInventoryItem.categoryID>(
				FilteredItems.Cache,
				null,
				categories.Select(c => c.CategoryID.Value).ToArray(),
				categories.Select(c => c.Description).ToArray());
		}

		return base.GetStateExt(viewName, data, fieldName);
	}
}

public class SPCatalogMaintExt : SPInventoryItemExt<SPCatalogMaint, SPInventoryItem>
{
	public static bool IsActive()
	{
		return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
	}
}

#nullable restore

