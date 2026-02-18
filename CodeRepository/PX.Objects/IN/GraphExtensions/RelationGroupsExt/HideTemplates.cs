using PX.Data;
using PX.SM;
using System;

namespace PX.Objects.IN.GraphExtensions.RelationGroupsExt
{
	public class HideTemplates : PXGraphExtension<RelationGroups>
	{
		/// Overrides <seealso cref="RelationGroups.CanBeRestricted(Type, object)"/>
		[PXOverride]
		public bool CanBeRestricted(Type entityType, object instance,
			Func<Type, object, bool> base_CanBeRestricted)
		{
			if (base_CanBeRestricted(entityType, instance) == false) return false;

			if (entityType == typeof(InventoryItem))
			{
				InventoryItem item = instance as InventoryItem;
				if (item != null)
				{
					return item.IsTemplate == false;
				}
			}

			return true;
		}
	}
}
