using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.IN.GraphExtensions.INUpdateMCAssignmentExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class InventoryLinkFilterExt : InventoryLinkFilterExtensionBase<INUpdateMCAssignment, UpdateMCAssignmentSettings, UpdateMCAssignmentSettings.inventoryID>
	{
		// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
		public class descr : AttachedInventoryDescription<descr> { }

		[PXMergeAttributes(Method = MergeMethod.Replace)]
		[AnyInventory(typeof(
			SelectFrom<InventoryItem>
			.Where<
				Match<AccessInfo.userName.FromCurrent>
				.And<InventoryItem.stkItem.IsEqual<True>>
				.And<
					UpdateMCAssignmentSettings.itemClassID.FromCurrent.IsNull
					.Or<InventoryItem.itemClassID.IsEqual<UpdateMCAssignmentSettings.itemClassID.FromCurrent>>>>
			.SearchFor<InventoryItem.inventoryID>),
			typeof(InventoryItem.inventoryCD), typeof(InventoryItem.descr), IsKey = true)]
		protected override void _(Events.CacheAttached<InventoryLinkFilter.inventoryID> e)
		{
		}

		protected virtual void _(Events.RowUpdated<UpdateMCAssignmentSettings> e)
		{
			if (e.Row.InventoryID != null && !e.Cache.ObjectsEqual<UpdateMCAssignmentSettings.inventoryID>(e.OldRow, e.Row))
			{
				SelectedItems.Cache.Clear();
				SelectedItems.Cache.ClearQueryCache();
			}

			if(!e.Cache.ObjectsEqual<UpdateMCAssignmentSettings.itemClassID>(e.OldRow, e.Row) && !IsInventoryIDValid(e.Row))
			{
				e.Cache.SetValueExt<UpdateMCAssignmentSettings.inventoryID>(e.Row, null);
				SelectedItems.Cache.Clear();
				SelectedItems.Cache.ClearQueryCache();
			}
		}

		protected virtual bool IsInventoryIDValid(UpdateMCAssignmentSettings row)
		{
			// when a single value is selected InventoryID isn't null
			if (row.InventoryID != null)
			{
				return IsValidValue<UpdateMCAssignmentSettings.inventoryID>(row, row.InventoryID);
			}

			// otherwise there could be several selected values in list or an empty list
			var inventories = GetSelectedEntities(row).ToArray();

			foreach(var item in inventories)
			{
				if (!IsValidValue<UpdateMCAssignmentSettings.inventoryID>(row, item)) return false;
			}

			return true;
		}

		protected virtual bool IsValidValue<TField>(object row, int? value)
			where TField : IBqlField
		{
			var table = BqlCommand.GetItemType<TField>();
			var cache = Base.Caches[table];
			try
			{
				object newValue = value;
				cache.RaiseFieldVerifying<TField>(row, ref newValue);
				return true;
			}
			catch
			{
				return false;
			}
		}

		/// Overrides <seealso cref="INUpdateMCAssignment.AppendFilter(BqlCommand, IList{object}, UpdateMCAssignmentSettings)"/>
		[PXOverride]
		public BqlCommand AppendFilter(BqlCommand cmd, IList<object> parameters, UpdateMCAssignmentSettings filter,
			Func<BqlCommand, IList<object>, UpdateMCAssignmentSettings, BqlCommand> base_AppendFilter)
		{
			cmd = base_AppendFilter(cmd, parameters, filter);

			var inventories = GetSelectedEntities(filter).ToArray();
			if (inventories.Length > 0)
			{
				cmd = cmd.WhereAnd<Where<UpdateMCAssignmentResult.inventoryID.IsIn<@P.AsInt>>>();
				parameters.Add(inventories);
			}

			return cmd;
		}
	}
}
