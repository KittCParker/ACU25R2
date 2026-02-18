using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;
using System.Collections.Generic;

namespace PX.Objects.AM.GraphExtensions
{
	public class PreventEditINUnitIfExists<T, TInvID, TUom, TQty> : PreventEditOf<INUnit.unitMultDiv, INUnit.unitRate>
		.On<InventoryItemMaint>.IfExists<Select<T,
			Where<TInvID, Equal<Current<INUnit.inventoryID>>,
				And<Current<INUnit.fromUnit>, Equal<TUom>,
				And<TQty, NotEqual<decimal0>>>>>> where T : IBqlTable where TInvID : IBqlField where TUom : IBqlField where TQty : IBqlField
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>();

		protected override bool PreventOnRowDeleting => true;

		protected override string CreateEditPreventingReason(GetEditPreventingReasonArgs arg, object firstPreventingEntity, string fieldName, string currentTableName, string foreignTableName)
		{
			var entity = (T)firstPreventingEntity;
			var cache = Base.Caches[typeof(T)];
			var keys = cache.Keys;
			var keyValues = new List<string>();
			foreach (var key in keys)
				keyValues.Add(cache.GetValue(entity, key).ToString());

			return PXMessages.LocalizeFormat(IN.Messages.ConversionCantModifyPlanExists,
				EntityHelper.GetFriendlyEntityName(typeof(T)), string.Join(",", keyValues));
		}
	}
}
