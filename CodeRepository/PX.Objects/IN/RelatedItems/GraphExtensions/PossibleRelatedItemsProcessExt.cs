using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.Common.Extensions;
using PX.Objects.IN.RelatedItems.DAC;
using System.Collections;
using System.Linq;
using PX.ML.CrossSales.DAC;
using System;
using PX.SM;
using PX.Objects.EP;
using PX.Objects.CS;

namespace PX.Objects.IN.RelatedItems.GraphExtensions
{
	public abstract class PossibleRelatedItemsProcessExt<TGraph> : PXGraphExtension<TGraph>
		where TGraph : PXGraph
	{
		[PXCopyPasteHiddenFields]
		public
			SelectFrom<MLPossibleRelatedInventory>
			.Where<MLPossibleRelatedInventory.status.IsEqual<MLPossibleRelatedInventory.status.@new>
				.And<MLPossibleRelatedInventory.processingID.IsEqual<@P.AsInt>>>
			.View.ReadOnly PossibleRelatedItems;

		[PXCopyPasteHiddenFields]
		public
			SelectFrom<INRelatedInventory>
			.View Suggestions;

		public override void Initialize()
		{
			base.Initialize();
			if (ShowUploadPossibleRelatedItemsButton())
				uploadPossibleRelatedItems.SetVisible(true);
		}


		private bool ShowUploadPossibleRelatedItemsButton()
		{
			return System.Web.Configuration.WebConfigurationManager.AppSettings["ShowUploadPossibleRelatedItemsButton"] == "1";
		}

		public PXAction<InventoryItem> uploadPossibleRelatedItems;
		[PXButton, PXUIField(MapEnableRights = PXCacheRights.Update, Visible = false)]
		protected virtual IEnumerable UploadPossibleRelatedItems(PXAdapter adapter)
		{
			if (int.TryParse(adapter.CommandArguments, out int uploadID))
			{
				Start(Base, uploadID);
			}
			else if (ShowUploadPossibleRelatedItemsButton())
			{
				Start(Base, 1);
			}
			else
			{
				throw new ArgumentException();
			}

			return adapter.Get();
		}

		public static void Start(PXGraph graph, int uploadID)
		{
			PXLongOperation.StartOperation(graph, () =>
			{
				var newGraph = PXGraph.CreateInstance<InventoryItemMaint>();

				var tabExt = newGraph.FindImplementation<CrossSellAssistance<InventoryItemMaintBase>>();
				if (tabExt == null)
					throw new PXInvalidOperationException();

				tabExt.SkipFeedback = true;

                var ext = newGraph.FindImplementation<PossibleRelatedItemsProcessExt<TGraph>>();
				if (ext == null)
					throw new PXInvalidOperationException();

				ext.Start(uploadID);
			});
		}

        protected virtual void Start(int uploadID)
		{
			MLCrossSalesProcessing crossSellSetup = MLCrossSalesProcessing.PK.Find(Base, uploadID);
			if (crossSellSetup == null)
				throw new Common.Exceptions.RowNotFoundException(Base.Caches<MLCrossSalesProcessing>(), uploadID);

			DeleteProcessed(crossSellSetup, uploadID);
			ProcessPossibleRelatedItems(crossSellSetup, uploadID);
			TruncateSuggestions(crossSellSetup, uploadID);
			SendNotification(crossSellSetup);
		}

		protected virtual void DeleteProcessed(MLCrossSalesProcessing crossSellSetup, int uploadID)
		{
			INSetup inSetup = new PXSetup<INSetup>(Base).Select();
			if (inSetup.LeaveOldCrossSellSuggestion != true)
			{
				// TODO: CrossSale: Use Delete top(chunkSize) while it returns records
				PXDatabase.Delete<MLPossibleRelatedInventory>(
					new PXDataFieldRestrict<MLPossibleRelatedInventory.status>(ML.CrossSales.Constants.MLCrossSellRelationStatus.Processed),
					new PXDataFieldRestrict<MLPossibleRelatedInventory.processingID>(PXDbType.Int, 4, uploadID, PXComp.NE));
			}
		}

		protected virtual void ProcessPossibleRelatedItems(MLCrossSalesProcessing crossSellSetup, int uploadID)
		{
			const int ChunkSize = 1000;

			for (; ; )
			{
				// Acuminator disable once PX1015 IncorrectNumberOfSelectParameters the number of required arguments is 1
				var possibleRelatedItems = PossibleRelatedItems.SelectWindowed(0, ChunkSize, uploadID);

				foreach (MLPossibleRelatedInventory possibleRelatedItem in possibleRelatedItems)
				{
					ProcessPossibleRelatedItem(crossSellSetup, possibleRelatedItem);
				}

				Base.Actions.PressSave();

				if (possibleRelatedItems.Count < ChunkSize)
					break;
			}
		}

		protected virtual void ProcessPossibleRelatedItem(MLCrossSalesProcessing crossSellSetup, MLPossibleRelatedInventory possibleRelatedItem)
		{
			var copy = PXCache<MLPossibleRelatedInventory>.CreateCopy(possibleRelatedItem);

			var item = InventoryItem.PK.Find(Base, possibleRelatedItem.InventoryID);
			if (item == null)
				throw new Common.Exceptions.RowNotFoundException(Base.Caches<InventoryItem>(), possibleRelatedItem.InventoryID);

			var relatedItem = InventoryItem.PK.Find(Base, possibleRelatedItem.RelatedInventoryID);
			if (relatedItem == null)
				throw new Common.Exceptions.RowNotFoundException(Base.Caches<InventoryItem>(), possibleRelatedItem.RelatedInventoryID);

			var itemIDs = item.IsTemplate == true ?
				GetItemIDsByTemplate(item.InventoryID) : item.InventoryID!.Value.SingleToArray();

			var relatedItemIDs = relatedItem.IsTemplate == true ?
				GetItemIDsByTemplate(relatedItem.InventoryID) : relatedItem.InventoryID!.Value.SingleToArray();

			foreach (var itemID in itemIDs)
			{
				foreach (var relatedItemID in relatedItemIDs)
				{
					copy.InventoryID = itemID;
					copy.RelatedInventoryID = relatedItemID;

					if (!ValidateItem(crossSellSetup, copy))
					{
						DeleteRelatedInventory(copy);
					}
					else
					{
						UpdateRelatedInventory(crossSellSetup, copy);
					}
				}
			}

			MarkPossibleRelatedItemProcessed(possibleRelatedItem);
		}

		protected virtual int[] GetItemIDsByTemplate(int? templateID)
		{
			return
				SelectFrom<InventoryItem>
				.Where<InventoryItem.templateItemID.IsEqual<P.AsInt>>
				.View.Select(Base, templateID)
				.RowCast<InventoryItem>().Select(r => r.InventoryID!.Value).ToArray();
		}

		protected virtual bool ValidateItem(MLCrossSalesProcessing crossSellSetup, MLPossibleRelatedInventory possibleRelatedItem)
		{
			if (possibleRelatedItem.Score < crossSellSetup.MinRelevanceScore)
				return false;

			var item = InventoryItem.PK.Find(Base, possibleRelatedItem.InventoryID);
			if (item == null)
				throw new Common.Exceptions.RowNotFoundException(Base.Caches<InventoryItem>(), possibleRelatedItem.InventoryID);

			var relatedItem = InventoryItem.PK.Find(Base, possibleRelatedItem.RelatedInventoryID);
			if (relatedItem == null)
				throw new Common.Exceptions.RowNotFoundException(Base.Caches<InventoryItem>(), possibleRelatedItem.RelatedInventoryID);

			if (item.ItemStatus?.IsIn(INItemStatus.Inactive, INItemStatus.ToDelete) == true ||
				relatedItem.ItemStatus?.IsIn(INItemStatus.Inactive, INItemStatus.ToDelete) == true)
			{
				return false;
			}

			if (item?.PriceOfSuggestedItems == PriceOfSuggestedItemsList.LowerPrice &&
				item.BasePrice < relatedItem?.BasePrice)
			{
				return false;
			}

			INRelatedInventoryUserFeedback feedback =
				SelectFrom<INRelatedInventoryUserFeedback>
				.Where<INRelatedInventoryUserFeedback.inventoryID.IsEqual<P.AsInt>
					.And<INRelatedInventoryUserFeedback.relatedInventoryID.IsEqual<P.AsInt>>
					.And<INRelatedInventoryUserFeedback.isCrossSell.IsEqual<False>>>
				.View.Select(Base, item.InventoryID, relatedItem.InventoryID);

			return feedback?.IsCrossSell != false;
		}

		protected virtual void DeleteRelatedInventory(MLPossibleRelatedInventory possibleRelatedItem)
		{
			var relatedItems =
				SelectFrom<INRelatedInventory>
				.Where<INRelatedInventory.inventoryID.IsEqual<MLPossibleRelatedInventory.inventoryID.FromCurrent>
					.And<INRelatedInventory.relatedInventoryID.IsEqual<MLPossibleRelatedInventory.relatedInventoryID.FromCurrent>>
					.And<INRelatedInventory.relation.IsEqual<InventoryRelation.crossSell>>
					.And<INRelatedInventory.createdByPossibleRelatedItem.IsEqual<True>>
					.And<INRelatedInventory.acceptedMLSuggestion.IsEqual<False>>>
				.View.SelectMultiBound(Base, new object[] { possibleRelatedItem })
				.RowCast<INRelatedInventory>();


			foreach (var relatedItem in relatedItems)
			{
				Suggestions.Delete(relatedItem);
			}
		}

		protected virtual void UpdateRelatedInventory(MLCrossSalesProcessing crossSellSetup, MLPossibleRelatedInventory possibleRelatedItem)
		{
			var relatedItems =
				SelectFrom<INRelatedInventory>
				.Where<INRelatedInventory.inventoryID.IsEqual<MLPossibleRelatedInventory.inventoryID.FromCurrent>
					.And<INRelatedInventory.relatedInventoryID.IsEqual<MLPossibleRelatedInventory.relatedInventoryID.FromCurrent>>>
				.View.SelectMultiBound(Base, new object[] { possibleRelatedItem })
				.RowCast<INRelatedInventory>()
				.ToArray();

			if (!relatedItems.Any())
			{
				var relatedItem = new INRelatedInventory()
				{
					InventoryID = possibleRelatedItem.InventoryID,
					RelatedInventoryID = possibleRelatedItem.RelatedInventoryID,
					Relation = InventoryRelation.CrossSell,
					MLScore = possibleRelatedItem.Score,
					Qty = 1m,
					CreatedByPossibleRelatedItem = true,
					IsActive = (crossSellSetup.AddRelationsAsActive == true),
					Rank = CalculateRank(possibleRelatedItem.Score),
				};

				Suggestions.Insert(relatedItem);
			}
			else
			{
				foreach (var relatedItem in relatedItems)
				{
					if (relatedItem.CreatedByPossibleRelatedItem == true
						&& (crossSellSetup.AddRelationsAsActive == true || relatedItem.AcceptedMLSuggestion != true))
					{
						// overwrite previously automatically calculated rank only if it wasn't changed by a user
						if (CalculateRank(relatedItem.MLScore) == relatedItem.Rank)
						{
							relatedItem.Rank = CalculateRank(possibleRelatedItem.Score);
						}

						relatedItem.MLScore = possibleRelatedItem.Score;
						Suggestions.Update(relatedItem);
					}
				}
			}
		}

		private int CalculateRank(decimal? mlScore)
		{
			var factor = 1000;
			int rank = mlScore == 1
				? 1
				: mlScore == null
					? factor
					: (int)(factor - mlScore * factor);
			return rank;
		}

		protected virtual void MarkPossibleRelatedItemProcessed(MLPossibleRelatedInventory possibleRelatedInventory)
		{
			possibleRelatedInventory.Status = ML.CrossSales.Constants.MLCrossSellRelationStatus.Processed;
			PossibleRelatedItems.Update(possibleRelatedInventory);
		}

		protected virtual void TruncateSuggestions(MLCrossSalesProcessing crossSellSetup, int uploadID)
		{
			// when AddRelationsAsActive is activated on SO Preferences we should delete all old suggestions regardless their status
			// otherwise we delete only not accepted
			var items =
				SelectFrom<INRelatedInventory>
				.Where<INRelatedInventory.relation.IsEqual<InventoryRelation.crossSell>
					.And<INRelatedInventory.createdByPossibleRelatedItem.IsEqual<True>>
					.And<
						P.AsBool.IsEqual<boolTrue>
						.Or<INRelatedInventory.acceptedMLSuggestion.IsEqual<False>>>>
				.OrderBy<INRelatedInventory.inventoryID.Asc, INRelatedInventory.mLScore.Desc, INRelatedInventory.relatedInventoryID.Asc>
				.View.Select(Base, crossSellSetup.AddRelationsAsActive);

			int? inventoryID = null;
			decimal? score = null;
			int? numberOfSuggestion = null;

			foreach (INRelatedInventory item in items)
			{
				var possibleRelatedInventory = GetPossibleRelatedInventory(uploadID, item.InventoryID, item.RelatedInventoryID);

				if (possibleRelatedInventory == null)
				{
					Suggestions.Delete(item);
					continue;
				}

				if (item.InventoryID != inventoryID)
				{
					inventoryID = item.InventoryID;
					score = item.MLScore;
					numberOfSuggestion = 1;
				}
				else if (numberOfSuggestion < crossSellSetup.MaxNumberOfSuggestions)
				{
					numberOfSuggestion++;
				}
				else if (crossSellSetup.MaxNumberOfSuggestions.IsNotIn(null, 0))
				{
					Suggestions.Delete(item);
				}
			}

			Base.Actions.PressSave();
		}

		private MLPossibleRelatedInventory GetPossibleRelatedInventory(int uploadID, int? inventoryID, int? relatedInventoryID)
		{
			var select = new
				SelectFrom<MLPossibleRelatedInventory>
				.Where<MLPossibleRelatedInventory.processingID.IsEqual<P.AsInt>
					.And<MLPossibleRelatedInventory.inventoryID.IsEqual<P.AsInt>>
					.And<MLPossibleRelatedInventory.relatedInventoryID.IsEqual<P.AsInt>>>
				.View(Base);

			MLPossibleRelatedInventory result = select.Select(uploadID, inventoryID, relatedInventoryID);

			if (result != null)
				return result;


			var item = InventoryItem.PK.Find(Base, inventoryID);
			if (item == null)
				throw new Common.Exceptions.RowNotFoundException(Base.Caches<InventoryItem>(), inventoryID);

			if (item.TemplateItemID != null)
			{
				result = select.Select(uploadID, item.TemplateItemID, relatedInventoryID);
				if (result != null)
					return result;
			}

			var relatedItem = InventoryItem.PK.Find(Base, relatedInventoryID);
			if (relatedItem == null)
				throw new Common.Exceptions.RowNotFoundException(Base.Caches<InventoryItem>(), relatedInventoryID);

			if (relatedItem.TemplateItemID != null)
			{
				result = select.Select(uploadID, inventoryID, relatedItem.TemplateItemID);
				if (result != null)
					return result;
			}

			if (item.TemplateItemID != null && relatedItem.TemplateItemID != null)
			{
				result = select.Select(uploadID, item.TemplateItemID, relatedItem.TemplateItemID);
				if (result != null)
					return result;
			}

			return null;
		}

		protected virtual void SendNotification(MLCrossSalesProcessing crossSalesProcessing)
		{
			MLCrossSalesSetup crossSalesSetup = new PXSetup<MLCrossSalesSetup>(Base).Select();
			if (crossSalesSetup.GeneratedSuggestionNotification != null)
			{
				var sender = CreateEmailNotification(crossSalesProcessing, crossSalesSetup);
				if (!sender.Send().Any())
					PXTrace.WriteError(Messages.EmailNotSent);
			}
		}

		protected virtual NotificationGenerator CreateEmailNotification(MLCrossSalesProcessing row, MLCrossSalesSetup mLCrossSalesSetup)
		{
			Notification notification = Notification.PK.Find(Base, mLCrossSalesSetup.GeneratedSuggestionNotification);

			if (notification == null)
				throw new Common.Exceptions.RowNotFoundException(
					Base.Caches<Notification>(), mLCrossSalesSetup.GeneratedSuggestionNotification);

			if (notification.NFrom == null)
				throw new PXException(Messages.SenderEmailNotSet, notification.Name);

			if (notification.NTo == null)
				throw new PXException(Messages.ReceiverEmailNotSet, notification.Name);

			PXCache setupCache = Base.Caches<MLCrossSalesSetup>();
			MLCrossSalesSetup mLCrossSalesSetupCopy = (MLCrossSalesSetup)setupCache.CreateCopy(mLCrossSalesSetup);

			return TemplateNotificationGenerator.Create(Base, mLCrossSalesSetupCopy, notification.NotificationID.Value);
		}
	}
}
