using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.IN.DAC;
using PX.Objects.IN.GraphExtensions.InventoryItemMaintBaseExt;
using PX.Objects.SM;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace PX.Objects.IN.GraphExtensions.FullTextIndexRebuildExt
{
	public class InventorySearchIndexExt : PXGraphExtension<FullTextIndexRebuildProc>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();

		/// Overrides <seealso cref="FullTextIndexRebuildProc.BuildIndex(FullTextIndexRebuildProc.RecordType)"/>
		[PXOverride]
		public void BuildIndex(FullTextIndexRebuildProc.RecordType item,
			Action<FullTextIndexRebuildProc.RecordType> base_BuildIndex)
		{
			if (!string.Equals(item.Entity, typeof(InventoryItem).FullName, StringComparison.OrdinalIgnoreCase))
			{
				base_BuildIndex(item);
			}
			else
			{
				// when a user chooses to rebuild an index for InventoryItem we should rebuild both SearchIndex and InventorySearchIndex(FTS index)
				RebuildInventoryItemFullTextSearchIndex(item);
				base_BuildIndex(item);
			}
		}

		const string Separator = " ";
		class separator : Data.BQL.BqlString.Constant<separator> { public separator() : base(Separator) { } }

		protected virtual void RebuildInventoryItemFullTextSearchIndex(FullTextIndexRebuildProc.RecordType item)
		{
			Debug.Print("Start processing {0}", nameof(InventorySearchIndex));
			Stopwatch sw = new Stopwatch();

			Base.Caches.Clear();
			Base.Clear(PXClearOption.ClearAll);

			PXProcessing<FullTextIndexRebuildProc.RecordType>.SetCurrentItem(item);

			List<object> resultset;
			var itemView = new SelectFrom<InventoryItem>
				.LeftJoin<InventorySearchIndex>
					.On<InventoryItem.inventoryID.IsEqual<InventorySearchIndex.inventoryID>>
				.LeftJoin<INItemXRef>.On<InventoryItem.inventoryID.IsEqual<INItemXRef.inventoryID>>
				.Where<
					InventoryItem.isTemplate.IsEqual<False>
					.And<InventoryItem.itemStatus.IsNotIn<
						InventoryItemStatus.inactive,
						InventoryItemStatus.markedForDeletion>>>
				.AggregateTo<
					GroupBy<InventoryItem.inventoryID>,
					GroupBy<InventorySearchIndex.contentIDDesc>,
					GroupBy<InventorySearchIndex.contentAlternateID>,
					AggConcat<INItemXRef.alternateID, separator>
					>
				.OrderBy<InventoryItem.inventoryID.Asc>
				.View.ReadOnly(Base).View;

			var fieldList = new List<Type>
			{
				typeof(InventoryItem.inventoryID),
				typeof(InventoryItem.inventoryCD),
				typeof(InventoryItem.descr),
				typeof(InventoryItem.noteID),
				typeof(InventorySearchIndex.inventoryID),
				typeof(InventorySearchIndex.contentIDDesc),
				typeof(InventorySearchIndex.contentAlternateID),
				typeof(INItemXRef.inventoryID),
				typeof(INItemXRef.alternateID)
			};
			sw.Start();

			const int batchSize = 50000;
			int startRow = 0;
			var inventorySearchIndexHelper = PXGraph.CreateInstance<InventoryItemMaint>().GetExtension<InventorySearchIndexExtension>();

			do
			{
				using (new PXFieldScope(itemView, fieldList))
				{
					resultset = itemView.SelectWindowed(currents: null, parameters: null, sortcolumns: null, descendings: null, startRow, batchSize);
				}

				sw.Stop();
				Debug.Print("{0} GetResultset in {1} sec. Total records={2}", item.DisplayName, sw.Elapsed.TotalSeconds, resultset.Count);
				sw.Reset();
				sw.Start();

				startRow += batchSize;

				int totalcount = resultset.Count;
				int processedCounter = 0;

				try
				{
					Dictionary<Guid, InventorySearchIndex> insertDict = new Dictionary<Guid, InventorySearchIndex>(resultset.Count);

					foreach (PXResult res in resultset)
					{
						processedCounter++;

						InventoryItem inventory = (InventoryItem)res[typeof(InventoryItem)];
						InventorySearchIndex existingSearchIndex = (InventorySearchIndex)res[typeof(InventorySearchIndex)];
						INItemXRef crossRef = (INItemXRef)res[typeof(INItemXRef)];

						var contentIDDesc = inventorySearchIndexHelper.BuildContentIDDescr(inventory);
						InventorySearchIndex newIndex = new InventorySearchIndex
						{
							IndexID = Guid.NewGuid(),
							InventoryID = inventory.InventoryID,
							ContentIDDesc = contentIDDesc,
							ContentAlternateID = string.IsNullOrWhiteSpace(crossRef.AlternateID)
								? contentIDDesc
								: string.Concat(contentIDDesc, " ", crossRef.AlternateID).Trim()
						};

						if (newIndex == null || string.IsNullOrWhiteSpace(newIndex.ContentIDDesc)) continue;

						if (existingSearchIndex.InventoryID == null)
						{
							if (!insertDict.ContainsKey(inventory.NoteID.Value))
							{
								insertDict.Add(inventory.NoteID.Value, newIndex);
							}
						}
						else if (newIndex.ContentIDDesc != existingSearchIndex.ContentIDDesc || newIndex.ContentAlternateID != existingSearchIndex.ContentAlternateID)
						{
							inventorySearchIndexHelper.Update(newIndex);
						}
					}

					sw.Stop();
					Debug.Print("{0} Content building in {1} sec. Records processed = {2}. Searchable={3}", item.DisplayName, sw.Elapsed.TotalSeconds, totalcount, processedCounter);
					sw.Reset();
					sw.Start();
					PXBulkInsert<InventorySearchIndex>.Insert(Base, insertDict.Values);
					sw.Stop();
					Debug.Print("{0} BulkInsert in {1} sec.", item.DisplayName, sw.Elapsed.TotalSeconds);
				}
				catch (Exception ex)
				{
					string msg = string.Format(CA.Messages.OutOfProcessed, processedCounter, totalcount, processedCounter, ex.Message);
					throw new Exception(msg, ex);
				}
			} while (resultset.Count > 0);
		}
	}
}
