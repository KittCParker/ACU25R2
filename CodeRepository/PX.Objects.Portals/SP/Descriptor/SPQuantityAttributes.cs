using System;
using PX.Data;
using PX.Objects.IN;

namespace PX.Objects.Portals
{
	internal class SPQuantityAttributeHelper
	{
		internal static int GetQuantityPrecision(bool weightItem, bool useDecimals) => (weightItem || useDecimals) ? CommonSetupDecPl.Qty : 0;

		internal static int GetPrecision(PXCache sender, object row, Type weightItemField, Type? useDecimalsField = null)
		{
			var item = row;
			if (item == null) return CommonSetupDecPl.Qty;

			PXCache itemCache = sender.Graph.Caches[weightItemField.DeclaringType];

			if (sender != itemCache)
			{
				var searchItem = itemCache.CreateInstance();

				foreach (var keyName in itemCache.Keys)
				{
					var keyValue = sender.GetValue(item, keyName);
					itemCache.SetValue(searchItem, keyName, keyValue);
				}
				item = itemCache.Locate(searchItem);

				if (item == null)
				{
					var inventoryID = sender.GetValue(row, nameof(InventoryItem.inventoryID)) as int?;
					item = InventoryItem.PK.Find(sender.Graph, inventoryID);
				}
			}

			var weightItem = (bool?)itemCache.GetValue(item, weightItemField.Name) ?? true;
			var useDecimals = useDecimalsField != null && ((bool?)itemCache.GetValue(item, useDecimalsField.Name) ?? true);
			return GetQuantityPrecision(weightItem, useDecimals);
		}
	}

	public class SPDBQuantityAttribute : PXDBQuantityAttribute
	{
		#region State
		protected Type _WeightItemField;
		protected Type? _UseDecimalsField;
		#endregion

		#region Ctor
		public SPDBQuantityAttribute(Type weightItemField, Type useDecimalsField)
		{
			_WeightItemField = weightItemField;
			_UseDecimalsField = useDecimalsField;
		}
		public SPDBQuantityAttribute(Type weightItemField, Type keyField, Type resultField)
			: base(keyField, resultField)
		{
			_WeightItemField = weightItemField;
		}
		#endregion

		#region Implementation
		public override void FieldSelecting(PXCache sender, PXFieldSelectingEventArgs e)
		{
			_Precision = SPQuantityAttributeHelper.GetPrecision(sender, e.Row, _WeightItemField, _UseDecimalsField);
			e.IsAltered = true;
			base.FieldSelecting(sender, e);
		}
		#endregion
	}


	public class SPQuantityAttribute : PXQuantityAttribute
	{
		#region State
		protected Type _WeightItemField;
		#endregion

		#region Ctor
		public SPQuantityAttribute(Type weightItemField)
		{
			_WeightItemField = weightItemField;
		}
		#endregion

		#region Implementation

		public override void FieldSelecting(PXCache sender, PXFieldSelectingEventArgs e)
		{
			_Precision = SPQuantityAttributeHelper.GetPrecision(sender, e.Row, _WeightItemField);
			e.IsAltered = true;
			base.FieldSelecting(sender, e);
		}
		#endregion
	}
}
