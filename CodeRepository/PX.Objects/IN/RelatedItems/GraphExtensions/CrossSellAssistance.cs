using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.IN.RelatedItems.DAC;

namespace PX.Objects.IN.RelatedItems.GraphExtensions
{
	public class CrossSellAssistance<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
	{
		[PXCopyPasteHiddenFields]
		public SelectFrom<INRelatedInventoryUserFeedback>
			.Where<INRelatedInventoryUserFeedback.inventoryID.IsEqual<@P.AsInt>
				.And<INRelatedInventoryUserFeedback.relatedInventoryID.IsEqual<@P.AsInt>>>
			.View Feedback;

		public bool SkipFeedback { get; set; }

		protected virtual void _(Events.FieldUpdated<INRelatedInventory, INRelatedInventory.acceptedMLSuggestion> e)
		{
			if (e.Row == null) return;

			if ((bool?)e.NewValue != null && (bool?)e.NewValue != e.Row.IsActive)
			{
				Base.Caches<INRelatedInventory>().SetValueExt<INRelatedInventory.isActive>(e.Row, e.NewValue);
			}
		}

		protected virtual void _(Events.RowUpdated<INRelatedInventory> e)
		{
			if (!SkipFeedback && e.Row.CreatedByPossibleRelatedItem == true && e.Row.Relation == InventoryRelation.CrossSell &&
				e.OldRow.AcceptedMLSuggestion != e.Row.AcceptedMLSuggestion)
			{
				INRelatedInventoryUserFeedback existingFeedback = Feedback.Select(e.Row.InventoryID, e.Row.RelatedInventoryID);

				if (e.Row.AcceptedMLSuggestion == true)
				{
					if (existingFeedback == null)
					{
						Feedback.Insert(new INRelatedInventoryUserFeedback()
						{
							InventoryID = e.Row.InventoryID,
							RelatedInventoryID = e.Row.RelatedInventoryID,
							IsCrossSell = true
						});
					}
					else
					{
						existingFeedback.IsCrossSell = true;
						Feedback.Update(existingFeedback);
					}
				}
				else if (existingFeedback != null)
				{
					Feedback.Delete(existingFeedback);
				}
			}
		}

		protected virtual void _(Events.RowDeleted<INRelatedInventory> e)
		{
			if (!SkipFeedback && e.Row.CreatedByPossibleRelatedItem == true && e.Row.Relation == InventoryRelation.CrossSell)
			{
				INRelatedInventoryUserFeedback existingFeedback = Feedback.Select(e.Row.InventoryID, e.Row.RelatedInventoryID);

				if (existingFeedback == null)
				{
					Feedback.Insert(new INRelatedInventoryUserFeedback()
					{
						InventoryID = e.Row.InventoryID,
						RelatedInventoryID = e.Row.RelatedInventoryID,
						IsCrossSell = false
					});
				}
				else
				{
					existingFeedback.IsCrossSell = false;
					Feedback.Update(existingFeedback);
				}
			}
		}
	}
}
