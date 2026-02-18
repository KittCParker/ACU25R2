using System;
using System.Collections.Generic;
using System.Linq;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;

namespace PX.Objects.IN.GraphExtensions.INIntegrityCheckExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class InventoryLinkFilterExt : InventoryLinkFilterExtensionBase<INIntegrityCheck, INRecalculateInventoryFilter, INRecalculateInventoryFilter.inventoryID>
	{
		// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
		public class descr : AttachedInventoryDescription<descr> { }

		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[AnyInventory(typeof(
			SearchFor<InventoryItem.inventoryID>.
			Where<
				INRecalculateInventoryFilter.itemClassID.FromCurrent.IsNull.
				Or<InventoryItem.itemClassID.IsEqual<INRecalculateInventoryFilter.itemClassID.FromCurrent>>>),
			typeof(InventoryItem.inventoryCD), typeof(InventoryItem.descr), IsKey = true)]
		[PXRestrictor(
			typeof(Where<InventoryItem.itemStatus.IsNotEqual<InventoryItemStatus.inactive>>),
			Messages.InventoryItemIsInStatus, typeof(InventoryItem.itemStatus), ShowWarning = true)]
		protected override void _(Events.CacheAttached<InventoryLinkFilter.inventoryID> e) { }

		protected virtual void _(Events.RowUpdated<INRecalculateInventoryFilter> e)
		{
			if (e.Row.InventoryID != null && !e.Cache.ObjectsEqual<INRecalculateInventoryFilter.inventoryID>(e.OldRow, e.Row))
			{
				SelectedItems.Cache.Clear();
				SelectedItems.Cache.ClearQueryCache();
			}
		}

		protected virtual void _(Events.FieldUpdated<INRecalculateInventoryFilter, INRecalculateInventoryFilter.itemClassID> e)
		{
			if (!IsValidValue<INRecalculateInventoryFilter.inventoryID>(e.Row))
				e.Cache.SetValueExt<INRecalculateInventoryFilter.inventoryID>(e.Row, null);
		}

		protected virtual bool IsValidValue<TField>(object row)
			where TField : IBqlField
		{
			var table = BqlCommand.GetItemType<TField>();
			var cache = Base.Caches[table];
			var value = Base.Filter.Cache.GetValue<TField>(row);
			if (value == null)
				return true;

			try
			{
				cache.RaiseFieldVerifying<TField>(row, ref value);
				return true;
			}
			catch
			{
				return false;
			}
		}

		/// Overrides <seealso cref="INIntegrityCheck.AppendFilter(BqlCommand, IList{object}, INRecalculateInventoryFilter)"/>
		[PXOverride]
		public BqlCommand AppendFilter(BqlCommand cmd, IList<object> parameters, INRecalculateInventoryFilter filter,
			Func<BqlCommand, IList<object>, INRecalculateInventoryFilter, BqlCommand> base_AppendFilter)
		{
			cmd = base_AppendFilter(cmd, parameters, filter);

			var inventories = GetSelectedEntities(filter).ToArray();
			if (inventories.Length > 0)
			{
				cmd = cmd.WhereAnd<Where<InventoryItemCommon.inventoryID.IsIn<@P.AsInt>>>();
				parameters.Add(inventories);
			}

			return cmd;
		}
	}
}
