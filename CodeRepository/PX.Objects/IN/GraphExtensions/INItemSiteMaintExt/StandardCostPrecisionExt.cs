using PX.Objects.CM;

namespace PX.Objects.IN.GraphExtensions.INItemSiteMaintExt
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class StandardCostPrecisionExt : StandardCostPrecisionExtBase<INItemSiteMaint, INItemSite, INItemSite.inventoryID, INItemSite.stdCost, INItemSite.pendingStdCost>
	{
		protected override Currency GetBaseCurrency(INItemSite settings)
		{
			var inSite = INSite.PK.Find(Base, settings.SiteID);
			return CurrencyCollection.GetCurrency(inSite?.BaseCuryID);
		}
	}
}
