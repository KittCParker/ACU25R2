using PX.Objects.CM;

namespace PX.Objects.IN.GraphExtensions.InventoryItemMaintExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class StandardCostPrecisionExt : StandardCostPrecisionExtBase<InventoryItemMaint, InventoryItemCurySettings, InventoryItemCurySettings.inventoryID, InventoryItemCurySettings.stdCost, InventoryItemCurySettings.pendingStdCost>
	{
		protected override Currency GetBaseCurrency(InventoryItemCurySettings settings) => CurrencyCollection.GetCurrency(Base.Accessinfo.BaseCuryID);
	}
}
