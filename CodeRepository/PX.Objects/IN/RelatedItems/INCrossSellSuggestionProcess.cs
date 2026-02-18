using PX.Data;
using PX.Data.BQL;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN.RelatedItems.DAC.Projections;
using PX.Objects.IN.RelatedItems.DAC.Unbound;
using System;

namespace PX.Objects.IN.RelatedItems
{
	[TableAndChartDashboardType]
	public class INCrossSellSuggestionProcess : PXGraph<INCrossSellSuggestionProcess>
	{
		#region Members

		public PXCancel<INCrossSellSuggestionProcessFilter> Cancel;
		public PXFilter<INCrossSellSuggestionProcessFilter> Filter;

		[PXFilterable]
		public PXFilteredProcessing<INCrossSellSuggestionProcessResult, INCrossSellSuggestionProcessFilter,
			Where<
				Brackets<INCrossSellSuggestionProcessFilter.originalItemClassID.FromCurrent.NoDefault.IsNull
					.Or<INCrossSellSuggestionProcessFilter.originalItemClassID.FromCurrent.IsEqual<INCrossSellSuggestionProcessResult.originalItemClassID>>>
				.And<INCrossSellSuggestionProcessFilter.originalInventoryID.FromCurrent.NoDefault.IsNull
					.Or<INCrossSellSuggestionProcessFilter.originalInventoryID.FromCurrent.IsEqual<INCrossSellSuggestionProcessResult.originalInventoryID>>>
				.And<INCrossSellSuggestionProcessFilter.crossSellInventoryID.FromCurrent.NoDefault.IsNull
					.Or<INCrossSellSuggestionProcessFilter.crossSellInventoryID.FromCurrent.IsEqual<INCrossSellSuggestionProcessResult.crossSellInventoryID>>>>,
			OrderBy<Asc<INCrossSellSuggestionProcessResult.originalInventoryID, Desc<INCrossSellSuggestionProcessResult.mLScorePercent>>>> MLCrossSellSuggestions;

		#endregion

		#region Events
		public virtual void _(Events.RowSelected<INCrossSellSuggestionProcessFilter> e)
		{
			if (e.Row == null) return;

			var filter = e.Row;

			// PXFilteredProcessing sets Enabled = false for all fields except Selected, so we have to do it manually
			var updateEnabled = filter.Action == INCrossSellSuggestionProcessFilter.action.ApproveCrossSellSuggestion;
			PXUIFieldAttribute.SetEnabled<INCrossSellSuggestionProcessResult.uom>(MLCrossSellSuggestions.Cache, null, updateEnabled);
			PXUIFieldAttribute.SetEnabled<INCrossSellSuggestionProcessResult.qty>(MLCrossSellSuggestions.Cache, null, updateEnabled);
			PXUIFieldAttribute.SetEnabled<INCrossSellSuggestionProcessResult.effectiveDate>(MLCrossSellSuggestions.Cache, null, updateEnabled);
			PXUIFieldAttribute.SetEnabled<INCrossSellSuggestionProcessResult.expirationDate>(MLCrossSellSuggestions.Cache, null, updateEnabled);

			MLCrossSellSuggestions.SetProcessDelegate<INCrossSellSuggestionProcess>((graph, item) => graph.ProcessCrossSellMLSuggestions(item, filter.Action));
		}

		protected virtual void ProcessCrossSellMLSuggestions(INCrossSellSuggestionProcessResult item, string action)
		{
			switch (action)
			{
				case INCrossSellSuggestionProcessFilter.action.ApproveCrossSellSuggestion:
					{
						ApproveCrossSellSuggestion(item);
						break;
					}
				case INCrossSellSuggestionProcessFilter.action.DeleteCrossSellSuggestion:
					{
						DeleteCrossSellSuggestion(item);
						break;
					}
				default:
					throw new NotImplementedException();
			}
		}

		public virtual void _(Events.FieldUpdated<INCrossSellSuggestionProcessFilter.originalItemClassID> e)
		{
			if (e.Row == null && e.NewValue == e.OldValue) return;

			e.Cache.SetValueExt<INCrossSellSuggestionProcessFilter.originalInventoryID>(e.Row, null);
		}
		#endregion

		protected virtual void ApproveCrossSellSuggestion(INCrossSellSuggestionProcessResult item)
		{
			var originalItem = InventoryItem.PK.Find(this, item.OriginalInventoryID);

			InventoryItemMaintBase itemEntry = originalItem.StkItem == true
				? PXGraph.CreateInstance<InventoryItemMaint>()
				: PXGraph.CreateInstance<NonStockItemMaint>();
			var relatedItemsExt = itemEntry.FindImplementation<RelatedItemsTab<InventoryItemMaintBase>>();

			itemEntry.Item.Current = itemEntry.Item.Search<InventoryItem.inventoryID>(item.OriginalInventoryID);

			INRelatedInventory relatedInventory = relatedItemsExt.RelatedItems.Search<INRelatedInventory.inventoryID, INRelatedInventory.lineID>(item.OriginalInventoryID, item.LineID);
			relatedItemsExt.RelatedItems.Current = relatedInventory;

			relatedInventory.UOM = item.UOM;
			relatedInventory.Qty = item.Qty;
			relatedInventory.AcceptedMLSuggestion = true;

			relatedItemsExt.RelatedItems.Update(relatedInventory);

			relatedInventory.EffectiveDate = item.EffectiveDate;
			relatedInventory.ExpirationDate = item.ExpirationDate;

			relatedItemsExt.RelatedItems.Update(relatedInventory);

			itemEntry.Save.Press();
		}

		protected virtual void DeleteCrossSellSuggestion(INCrossSellSuggestionProcessResult item)
		{
			var originalItem = InventoryItem.PK.Find(this, item.OriginalInventoryID);

			InventoryItemMaintBase itemEntry = originalItem.StkItem == true
				? PXGraph.CreateInstance<InventoryItemMaint>()
				: PXGraph.CreateInstance<NonStockItemMaint>();
			var relatedItemsExt = itemEntry.FindImplementation<RelatedItemsTab<InventoryItemMaintBase>>();

			itemEntry.Item.Current = itemEntry.Item.Search<InventoryItem.inventoryID>(item.OriginalInventoryID);

			INRelatedInventory relatedInventory = relatedItemsExt.RelatedItems.Search<INRelatedInventory.inventoryID, INRelatedInventory.lineID>(item.OriginalInventoryID, item.LineID);
			relatedItemsExt.RelatedItems.Current = relatedInventory;

			relatedItemsExt.RelatedItems.Delete(relatedInventory);

			itemEntry.Save.Press();
		}
	}
}
