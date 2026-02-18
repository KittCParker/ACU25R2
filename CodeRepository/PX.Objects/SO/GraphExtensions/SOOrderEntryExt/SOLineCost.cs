using System;
using System.Linq;
using PX.Common;
using PX.Data;
using PX.Objects.CM;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;

namespace PX.Objects.SO.GraphExtensions.SOOrderEntryExt
{
	[PXProtectedAccess]
	public abstract class SOLineCost : PXGraphExtension<SOOrderEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.distributionModule>();

		private NonStockKitSpecHelper _kitSpecHelper;
		/// <summary>
		/// Gets <see cref="NonStockKitSpecHelper"/> object used to handle non-stock kits.
		/// </summary>
		protected NonStockKitSpecHelper KitSpecHelper => _kitSpecHelper ??= new(Base);

		#region Protected Access
		/// Uses <seealso cref="SOOrderEntry.IsCuryUnitCostEnabled(SOLine, SOOrder)"/>
		[PXProtectedAccess]
		protected abstract bool IsCuryUnitCostEnabled(SOLine line, SOOrder order);
		#endregion

		/// <summary>
		/// Returns cost of base UOM of specified item considering cost settings and order date for non-stock items.
		/// </summary>
		/// <param name="inventoryID">Inventory item ID.</param>
		private decimal? GetBaseUomUnitCost(SOLine soline, int? inventoryID)
		{
			if (inventoryID == null)
			{
				return null;
			}

			InventoryItem initem = InventoryItem.PK.Find(Base, inventoryID);
			Branch branch = Branch.PK.Find(Base, soline.BranchID);

			decimal? baseUomUnitCost = null;
			if (initem != null && initem.StkItem != true && Base.Document.Current != null)
			{
				var itemCurySettings = InventoryItemCurySettings.PK.Find(Base, inventoryID, branch?.BaseCuryID);

				if (itemCurySettings?.StdCostDate <= Base.Document.Current.OrderDate)
					baseUomUnitCost = itemCurySettings?.StdCost ?? 0m;
				else
					baseUomUnitCost = itemCurySettings?.LastStdCost ?? 0m;
			}

			if (baseUomUnitCost == null)
			{
				INItemSite itemSite = PXSelect<INItemSite,
					Where<INItemSite.inventoryID, Equal<Required<InventoryItem.inventoryID>>,
						And<INItemSite.siteID, Equal<Current<SOLine.siteID>>>>>
					.SelectSingleBound(Base, new[] { soline }, inventoryID);

				if (itemSite?.TranUnitCost != null)
					baseUomUnitCost = itemSite.TranUnitCost;
				else
				{
					INItemCost itemCost = INItemCost.PK.Find(Base, inventoryID, branch?.BaseCuryID);
					baseUomUnitCost = itemCost?.TranUnitCost;
				}
			}

			return baseUomUnitCost;
		}

		protected virtual void _(Events.FieldDefaulting<SOLine, SOLine.unitCost> e)
		{
			var soline = e.Row;

			if (string.IsNullOrEmpty(soline?.UOM))
			{
				e.NewValue = 0m;
				return;
			}

			decimal? baseUomUnitCost;

			if (PXAccess.FeatureInstalled<FeaturesSet.kitAssemblies>()
				// do not request kit details for NSKitStandardCostOnly.
				&& Base.sosetup.Current != null && Base.sosetup.Current.SalesProfitabilityForNSKits != SalesProfitabilityNSKitMethod.NSKitStandardCostOnly
				&& InventoryItem.PK.Find(Base, soline.InventoryID).With(i => i.StkItem == false && i.KitItem == true))
			{
				baseUomUnitCost = 0m;

				// kitInventoryID -> compInventory -> qty
				var nonStockKitSpec = KitSpecHelper.GetNonStockKitSpec(soline.InventoryID.Value).ToDictionary();
				foreach (var spec in nonStockKitSpec)
				{
					baseUomUnitCost += GetBaseUomUnitCost(soline, spec.Key) * spec.Value;
				}

				if (Base.sosetup.Current.SalesProfitabilityForNSKits == SalesProfitabilityNSKitMethod.NSKitStandardAndStockComponentsCost)
				{
					baseUomUnitCost += GetBaseUomUnitCost(soline, soline.InventoryID);
				}
			}
			else
			{
				baseUomUnitCost = GetBaseUomUnitCost(soline, soline.InventoryID);
			}

			if (baseUomUnitCost == null)
			{
				e.NewValue = 0m;
			}
			else
			{
				decimal? lineUomUnitCost = INUnitAttribute.ConvertToBase<SOLine.inventoryID>(e.Cache, soline, soline.UOM, baseUomUnitCost.Value, INPrecision.UNITCOST);
				e.NewValue = lineUomUnitCost;
				e.Cancel = true;
			}
		}

		private bool _isUnitCostCorrection;
		private bool _isCuryUnitCostCorrection;
		private bool _isCostsRecalculationScope;

		protected virtual void _(Events.FieldUpdated<SOLine, SOLine.unitCost> e)
		{
			if (_isCuryUnitCostCorrection)
				return;

			decimal baseValue = (decimal?)e.NewValue ?? 0m;

			PXDBCurrencyAttribute.CuryConvCury<SOLine.curyInfoID>(e.Cache, e.Row, baseValue, out decimal curyValue, CommonSetupDecPl.PrcCst);
			if (e.Row.CuryUnitCost != curyValue)
			{
				try
				{
					_isUnitCostCorrection = true;
					e.Cache.SetValueExt<SOLine.curyUnitCost>(e.Row, curyValue);
				}
				finally
				{
					_isUnitCostCorrection = false;
				}
			}
		}

		protected virtual void _(Events.FieldUpdated<SOLine, SOLine.curyUnitCost> e)
		{
			if (_isUnitCostCorrection
				|| e.ExternalCall == false && !_isCostsRecalculationScope)
				return;

			decimal curyValue = (decimal?)e.NewValue ?? 0m;

			PXDBCurrencyAttribute.CuryConvBase<SOLine.curyInfoID>(e.Cache, e.Row, curyValue, out decimal baseValue, CommonSetupDecPl.PrcCst);
			if (e.Row.UnitCost != baseValue)
			{
				try
				{
					_isCuryUnitCostCorrection = true;
					e.Cache.SetValueExt<SOLine.unitCost>(e.Row, baseValue);
				}
				finally
				{
					_isCuryUnitCostCorrection = false;
				}
			}
		}

		protected virtual void _(Events.FieldUpdated<SOLine, SOLine.extCost> e)
		{
			decimal baseValue = (decimal?)e.NewValue ?? 0m;

			PXDBCurrencyAttribute.CuryConvCury<SOLine.curyInfoID>(e.Cache, e.Row, baseValue, out decimal curyValue);
			if (e.Row.CuryExtCost != curyValue)
				e.Cache.SetValueExt<SOLine.curyExtCost>(e.Row, curyValue);
		}

		#region RecalculateCostsScope

		private class RecalculateCostsScope : IDisposable
		{
			private readonly SOLineCost _parent;
			private readonly bool _initMode;

			public RecalculateCostsScope(SOLineCost parent)
			{
				_parent = parent;
				_initMode = _parent._isCostsRecalculationScope;
				_parent._isCostsRecalculationScope = true;
			}

			void IDisposable.Dispose()
			{
				_parent._isCostsRecalculationScope = _initMode;
			}
		}

		/// <summary>
		/// Create a scope for recalculation of unit costs and extended costs
		/// </summary>
		public IDisposable CostsRecalculationScope() => new RecalculateCostsScope(this);

		#endregion
	}
}
