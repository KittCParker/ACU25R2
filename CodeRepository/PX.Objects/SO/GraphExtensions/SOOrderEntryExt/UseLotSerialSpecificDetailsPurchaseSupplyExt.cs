using System;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;

namespace PX.Objects.SO.GraphExtensions.SOOrderEntryExt
{
	[PXProtectedAccess(typeof(SOOrderLineSplittingExtension))]
	public abstract class UseLotSerialSpecificDetailsPurchaseSupplyExt : PXGraphExtension<PurchaseSupplyBaseExt, SOOrderLineSplittingExtension, SOOrderEntry>
	{
		public static bool IsActive() => PurchaseSupplyBaseExt.IsActive() && PXAccess.FeatureInstalled<FeaturesSet.lotSerialAttributes>();

		/// Overrides <seealso cref="PurchaseSupplyBaseExt.IsPOCreateEnabled(SOLine)"/>
		[PXOverride]
		public bool IsPOCreateEnabled(SOLine row,
			Func<SOLine, bool> base_IsPOCreateEnabled)
		{
			if (!base_IsPOCreateEnabled(row)
				// if columns are hidden by PurchaseSupplyBaseExt
				|| !(Base.soordertype.Current.RequireShipping == true || Base.soordertype.Current.Behavior == SOBehavior.BL))
			{
				return false;
			}

			INLotSerClass lotSerClass = ReadInventoryItem(row.InventoryID);
			return lotSerClass?.UseLotSerSpecificDetails != true;
		}

		/// Uses <seealso cref="IN.GraphExtensions.LineSplittingExtension{TGraph, TPrimary, TLine, TSplit}.ReadInventoryItem(int?)"/>
		[PXProtectedAccess]
		protected abstract PXResult<InventoryItem, INLotSerClass> ReadInventoryItem(int? inventoryID);
	}
}
