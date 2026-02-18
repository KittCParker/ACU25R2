using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.CS;
using PX.Objects.IN;
using System;

namespace PX.Objects.IN.Standalone
{
	// Acuminator disable once PX1007 NoXmlCommentForPublicEntityOrDacProperty Standalone DAC
	[System.SerializableAttribute()]
	[PXPrimaryGraph(typeof(UnitOfMeasureMaint))]
	[PXHidden]
	[PXBreakInheritance]
	public partial class INUnit : IN.INUnit
	{
		#region Keys
		public new class PK : PrimaryKeyOf<INUnit>.By<recordID>
		{
			public static INUnit Find(PXGraph graph, long? recordID, PKFindOptions options = PKFindOptions.None) => FindBy(graph, recordID, options);
		}
		public static new class UK
		{
			public class ByGlobal : PrimaryKeyOf<INUnit>.By<unitType, fromUnit, toUnit>
			{
				public static INUnit Find(PXGraph graph, string fromUnit, string toUnit) => FindBy(graph, INUnitType.Global, fromUnit, toUnit);

				internal static INUnit FindDirty(PXGraph graph, string fromUnit, string toUnit)
				{
					return PXSelect<INUnit,
						Where<INUnit.unitType, Equal<INUnitType.global>,
							And<INUnit.fromUnit, Equal<Required<INUnit.fromUnit>>,
							And<INUnit.toUnit, Equal<Required<INUnit.toUnit>>>>>>.SelectWindowed(graph, 0, 1, fromUnit, toUnit);
				}
			}
			public class ByInventory : PrimaryKeyOf<INUnit>.By<unitType, inventoryID, fromUnit>
			{
				public static INUnit Find(PXGraph graph, int? inventoryID, string fromUnit) => FindBy(graph, INUnitType.InventoryItem, inventoryID, fromUnit);

				public static INUnit FindDirty(PXGraph graph, int? inventoryID, string fromUnit)
				{
					return PXSelect<INUnit,
						Where<INUnit.unitType, Equal<INUnitType.inventoryItem>,
							And<INUnit.inventoryID, Equal<Required<INUnit.inventoryID>>,
							And<INUnit.fromUnit, Equal<Required<INUnit.fromUnit>>>>>>.Select(graph, inventoryID, fromUnit);
				}
			}
			public class ByItemClass : PrimaryKeyOf<INUnit>.By<unitType, itemClassID, fromUnit>
			{
				public static INUnit Find(PXGraph graph, int? itemClassID, string fromUnit) => FindBy(graph, INUnitType.ItemClass, itemClassID, fromUnit);

				internal static INUnit FindDirty(PXGraph graph, int? itemClassID, string fromUnit)
				{
					return PXSelect<INUnit,
						Where<INUnit.unitType, Equal<INUnitType.itemClass>,
							And<INUnit.itemClassID, Equal<Required<INUnit.itemClassID>>,
							And<INUnit.fromUnit, Equal<Required<INUnit.fromUnit>>>>>>.SelectWindowed(graph, 0, 1, itemClassID, fromUnit);
				}
			}
		}

		public static new class FK
		{
			public class ItemClass : INItemClass.PK.ForeignKeyOf<INUnit>.By<itemClassID> { }
			public class InventoryItem : IN.InventoryItem.PK.ForeignKeyOf<INUnit>.By<inventoryID> { }
		}
		#endregion
	}
}
