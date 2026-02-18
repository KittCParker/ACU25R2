using System;
using PX.Data;
using PX.Objects.PM;

namespace PX.Objects.CN.Mobile.EP.Descriptor.Attributes
{
    public class MobileProjectCostCodeAttribute : CostCodeAttribute
    {
		public MobileProjectCostCodeAttribute(
			Type task,
			string budgetType,
			Type projectField = null,
			Type inventoryField = null,
			bool useNewDefaulting = false)
		  : base(null, task, budgetType, null, false, useNewDefaulting)
		{
			this.ProjectField = projectField;
			this.InventoryField = inventoryField;
			_Attributes[_Attributes.Count - 1] = new MobileProjectCostCodeDimensionSelectorAttribute(task, budgetType);
            _SelAttrIndex = _Attributes.Count - 1;
        }

		public override void CacheAttached(PXCache sender)
		{
			base.CacheAttached(sender);
		}
	}
}
