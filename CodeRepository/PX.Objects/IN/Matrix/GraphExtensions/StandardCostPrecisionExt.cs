using PX.Objects.CM;
using PX.Objects.IN.GraphExtensions;
using PX.Objects.IN.Matrix.Graphs;

namespace PX.Objects.IN.Matrix.GraphExtensions
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class StandardCostPrecisionExt : StandardCostPrecisionExtBase<TemplateInventoryItemMaint, InventoryItemCurySettings, InventoryItemCurySettings.inventoryID, InventoryItemCurySettings.stdCost, InventoryItemCurySettings.pendingStdCost>
	{
		protected override Currency GetBaseCurrency(InventoryItemCurySettings settings) => CurrencyCollection.GetCurrency(Base.Accessinfo.BaseCuryID);
	}
}
