using PX.Data;
using PX.Objects.CS;
using System;

namespace PX.Objects.IN.GraphExtensions
{
	public abstract class StandardCostPrecisionExtBase<TGraph, TSettings, TSettingsInventoryID, TStdCost, TPendingStdCost> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
		where TSettings : class, IBqlTable, new()
		where TSettingsInventoryID : class, IBqlField
		where TStdCost : class, IBqlField
		where TPendingStdCost: class, IBqlField
	{
		protected virtual void _(Events.RowSelected<TSettings> e)
		{
			var inventoryID = (int?)e.Cache.GetValue<TSettingsInventoryID>(e.Row);
			var inventory = InventoryItem.PK.Find(Base, inventoryID);

			if (inventory == null || inventory.ValMethod != INValMethod.Standard) return;

			var commonSetup = (CommonSetup)PXSelect<CommonSetup>.Select(Base);
			var baseCurrency = GetBaseCurrency(e.Row);

			if (commonSetup == null || baseCurrency == null || commonSetup.DecPlPrcCst <= baseCurrency.DecimalPlaces) return;

			SetStandardCostExceedsBaseCurrencyPrecisionWarningIfNeeded<TStdCost>(e.Cache, e.Row, inventory, baseCurrency.DecimalPlaces ?? 0);
			SetStandardCostExceedsBaseCurrencyPrecisionWarningIfNeeded<TPendingStdCost>(e.Cache, e.Row, inventory, baseCurrency.DecimalPlaces ?? 0);
		}

		private void SetStandardCostExceedsBaseCurrencyPrecisionWarningIfNeeded<TField>(PXCache cache, TSettings row, InventoryItem inventory, int decimalPlaces)
			where TField: class, IBqlField
		{
			var warning = new PXSetPropertyException(row, Messages.StandardCostExceedsBaseCurrencyPrecision, PXErrorLevel.Warning, inventory.InventoryCD);

			var stdCost = (decimal?)cache.GetValue<TField>(row) ?? decimal.Zero;

			if (Math.Round(stdCost, decimalPlaces) != stdCost)
			{
				cache.RaiseExceptionHandling<TField>(row, stdCost, warning);
			}
			else
			{
				var error = PXUIFieldAttribute.GetError(cache, row, typeof(TField).Name);
				if (error == string.Format(PXMessages.LocalizeNoPrefix(Messages.StandardCostExceedsBaseCurrencyPrecision), inventory.InventoryCD))
				{
					cache.RaiseExceptionHandling<TField>(row, stdCost, null);
				}
			}
		}

		protected abstract CM.Currency GetBaseCurrency(TSettings settings);
	}
}
