using PX.Common;
using PX.Data;
using PX.Objects.CS;
using System;
using System.Linq;

namespace PX.Objects.IN.GraphExtensions.DimensionMaintExt
{
	public class InventoryFullTextSearchExt : PXGraphExtension<DimensionMaint>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();

		private const string InventorySegmentedKeyID = "INVENTORY";

		protected virtual void _(Events.RowSelected<Dimension> e)
		{
			if (e == null || !string.Equals(e.Row.DimensionID, InventorySegmentedKeyID, StringComparison.OrdinalIgnoreCase))
				return;

			if (Base.Detail.Cache.Inserted.Any_()
				|| Base.Detail.Cache.Deleted.Any_()
				|| Base.Detail.Cache.Updated.RowCast<Segment>().Any(x => !Base.Detail.Cache.ObjectsEqual<Segment.length, Segment.editMask, Segment.caseConvert, Segment.separator>(x, Base.Detail.Cache.GetOriginal(x))))
			{
				if (string.IsNullOrEmpty(PXUIFieldAttribute.GetError<Dimension.dimensionID>(e.Cache, e.Row)))
				{
					PXUIFieldAttribute.SetWarning<Dimension.dimensionID>(e.Cache, e.Row, Messages.FullTextSearchIndexShouldBeRebuilt);
				}
			}
			else
			{
				if (string.Equals(PXUIFieldAttribute.GetError<Dimension.dimensionID>(e.Cache, e.Row), PXLocalizer.Localize(Messages.FullTextSearchIndexShouldBeRebuilt), StringComparison.OrdinalIgnoreCase))
				{
					PXUIFieldAttribute.SetWarning<Dimension.dimensionID>(e.Cache, e.Row, null);
				}
			}
		}
	}
}
