using System;
using System.Collections.Generic;
using System.Linq;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.IN;
using PX.Objects.IN.GraphExtensions;

namespace PX.Objects.SO.GraphExtensions.ManageSalesAllocationsExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class InventoryLinkFilterExt : InventoryLinkFilterExtensionBase<ManageSalesAllocations, SalesAllocationsFilter, SalesAllocationsFilter.inventoryID>
	{
		// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
		public class descr : AttachedInventoryDescription<descr> { }

		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[StockItem(IsKey = true)]
		[PXRestrictor(typeof(Where<InventoryItem.itemStatus, NotEqual<InventoryItemStatus.noSales>>),
			IN.Messages.InventoryItemIsInStatus, typeof(InventoryItem.itemStatus), ShowWarning = true)]
		protected override void _(Events.CacheAttached<InventoryLinkFilter.inventoryID> e) { }

		protected virtual void _(Events.RowUpdated<SalesAllocationsFilter> e)
		{
			if (!e.Cache.ObjectsEqual<SalesAllocationsFilter.inventoryID>(e.Row, e.OldRow))
			{
				SelectedItems.Cache.Clear();
				SelectedItems.Cache.ClearQueryCache();
			}
		}

		/// Overrides <seealso cref="ManageSalesAllocations.CreateBaseQuery(SalesAllocationsFilter, List{object})"/>
		[PXOverride]
		public PXSelectBase<SalesAllocation> CreateBaseQuery(SalesAllocationsFilter filter, List<object> parameters,
			Func<SalesAllocationsFilter, List<object>, PXSelectBase<SalesAllocation>> base_CreateBaseQuery)
		{
			var query = base_CreateBaseQuery(filter, parameters);

			var inventories = GetSelectedEntities(filter).ToArray();
			if (inventories.Length > 0)
			{
				query.WhereAnd<Where<SalesAllocation.inventoryID.IsIn<@P.AsInt>>>();
				parameters.Add(inventories);
			}

			return query;
		}
	}
}
