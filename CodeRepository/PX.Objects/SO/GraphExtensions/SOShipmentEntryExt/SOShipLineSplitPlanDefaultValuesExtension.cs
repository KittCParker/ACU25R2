using System;
using PX.Data;
using PX.Objects.IN;

namespace PX.Objects.SO.GraphExtensions.SOShipmentEntryExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class SOShipLineSplitPlanDefaultValuesExtension : PXGraphExtension<SOShipmentEntry>
	{
		public virtual Guid? GetOrigDocumentNoteID(SOShipLine parent)
		{
			throw new PXNotSupportedException();
		}

		public virtual INItemPlan UpdateINItemPlanFromLineSourceSplit(INItemPlan planRow, SOShipLine parent)
		{
			throw new PXNotSupportedException();
		}
	}
}
