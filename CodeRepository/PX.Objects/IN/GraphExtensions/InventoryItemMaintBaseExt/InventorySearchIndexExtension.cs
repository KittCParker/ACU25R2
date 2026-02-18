using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.Common.Extensions;
using PX.Objects.IN.DAC;
using System;
using System.Linq;
using System.Text;

namespace PX.Objects.IN.GraphExtensions.InventoryItemMaintBaseExt
{
	public class InventorySearchIndexExtension : PXGraphExtension<InventoryItemMaintBase>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.inventoryFullTextSearch>();

		/// Overrides <seealso cref="PXGraph.PerformPersist(PXGraph.IPersistPerformer)"/>
		[PXOverride]
		public void PerformPersist(PXGraph.IPersistPerformer persister,
			Action<PXGraph.IPersistPerformer> base_PerformPersist)
		{
			base_PerformPersist(persister);

			var inventoryCache = Base.Caches<InventoryItem>();
			var indexCache = Base.Caches<InventorySearchIndex>();
			var inactiveStatuses = new[] { InventoryItemStatus.Inactive, InventoryItemStatus.MarkedForDeletion };

			var updatedInventoryItems = inventoryCache.Cached.RowCast<InventoryItem>()
				.Where(item =>
				{
					var status = inventoryCache.GetStatus(item);
					return item.IsTemplate == false
						&& (status == PXEntryStatus.Inserted || status == PXEntryStatus.Updated)
						&& item.ItemStatus.IsNotIn(inactiveStatuses);
				})
				.ToList();

			foreach (var item in updatedInventoryItems)
			{
				var searchIndex = BuildSearchIndex(inventoryCache, item);
				InventorySearchIndex index =
					SelectFrom<InventorySearchIndex>
						.Where<
							InventorySearchIndex.inventoryID.IsEqual<Data.BQL.@P.AsInt>
							.And<InventorySearchIndex.contentIDDesc.IsEqual<Data.BQL.@P.AsString>>
							.And<InventorySearchIndex.contentAlternateID.IsEqual<Data.BQL.@P.AsString>>>
						.View
						.SelectSingleBound(Base, null, searchIndex.InventoryID, searchIndex.ContentIDDesc, searchIndex.ContentAlternateID);
				if (index == null)
				{
					if (!Update(searchIndex))
					{
						Insert(searchIndex);
					}
				}
			}

			var deletedInventoryItems = inventoryCache.Cached.RowCast<InventoryItem>()
				.Where(item =>
				{
					var status = inventoryCache.GetStatus(item);
					return item.IsTemplate == false
						&& (status == PXEntryStatus.Deleted || item.ItemStatus.IsIn(inactiveStatuses));
				})
				.ToList();
			foreach (var item in deletedInventoryItems)
			{
				InventorySearchIndex index = SelectFrom<InventorySearchIndex>
						.Where<InventorySearchIndex.inventoryID.IsEqual<Data.BQL.@P.AsInt>>
						.View
						.SelectSingleBound(Base, null, item.InventoryID);
				if (index != null)
				{
					Delete(index);
				}
			}
		}

		protected virtual InventorySearchIndex BuildSearchIndex(PXCache sender, InventoryItem row)
		{
			var contentIDDesc = BuildContentIDDescr(row);
			var index = new InventorySearchIndex
			{
				IndexID = Guid.NewGuid(),
				InventoryID = row.InventoryID,
				ContentIDDesc = contentIDDesc,
				ContentAlternateID = BuildContentAlternateID(sender, row, contentIDDesc)
			};

			return index;
		}

		[PXInternalUseOnly]
		public virtual string BuildContentIDDescr(InventoryItem row)
		{
			var sb = new StringBuilder();

			var inventoryCD = row.InventoryCD.Trim();
			var formattedInventoryCD = Base.Item.Cache.GetFormatedMaskField<InventoryItem.inventoryCD>(row).Trim();

			string inventoryCDSegments = string.Empty;
			if (Base.Item.Cache.GetStateExt<InventoryItem.inventoryCD>(row) is PXStringState state)
			{
				inventoryCDSegments = string.Join(" ", Mask.GetSegments(state?.InputMask ?? string.Empty, row.InventoryCD, ' '));
			}

			sb.Append(inventoryCD);
			if (!string.Equals(inventoryCD, formattedInventoryCD))
			{
				sb.Append(" ");
				sb.Append(formattedInventoryCD);
			}
			if (!string.Equals(inventoryCD, inventoryCDSegments))
			{
				sb.Append(" ");
				sb.Append(inventoryCDSegments);
			}

			sb.Append(" ");
			sb.Append(row.Descr.IsNullOrWhiteSpace() == false ? row.Descr?.Trim() : "");

			return sb.ToString().Trim();
		}

		protected virtual string BuildContentAlternateID(PXCache sender, InventoryItem row, string contentIDDesc)
		{
			var sb = new StringBuilder();

			sb.Append(contentIDDesc);

			var alternateIDs = SelectFrom<INItemXRef>
				.Where<INItemXRef.FK.InventoryItem.SameAsCurrent>
				.View
				.Select(sender.Graph, row)
				.RowCast<INItemXRef>().Select(x => x.AlternateID);

			if (alternateIDs?.Any() == true)
			{
				sb.Append(" ");
				sb.Append(string.Join(" ", alternateIDs));
			}

			return sb.ToString().Trim();
		}

		[PXInternalUseOnly]
		protected virtual bool Insert(InventorySearchIndex record)
		{
			return PXDatabase.Insert(typeof(InventorySearchIndex),
									  new PXDataFieldAssign(typeof(InventorySearchIndex.inventoryID).Name, PXDbType.Int, record.InventoryID),
									  new PXDataFieldAssign(typeof(InventorySearchIndex.indexID).Name, PXDbType.UniqueIdentifier, record.IndexID),
									  new PXDataFieldAssign(typeof(InventorySearchIndex.contentIDDesc).Name, PXDbType.NText, record.ContentIDDesc),
									  new PXDataFieldAssign(typeof(InventorySearchIndex.contentAlternateID).Name, PXDbType.NText, record.ContentAlternateID));
		}

		[PXInternalUseOnly]
		public virtual bool Update(InventorySearchIndex record)
		{
			return PXDatabase.Update(typeof(InventorySearchIndex),
									  new PXDataFieldRestrict(typeof(InventorySearchIndex.inventoryID).Name, PXDbType.Int, record.InventoryID),
									  new PXDataFieldAssign(typeof(InventorySearchIndex.contentIDDesc).Name, PXDbType.NText, record.ContentIDDesc),
									  new PXDataFieldAssign(typeof(InventorySearchIndex.contentAlternateID).Name, PXDbType.NText, record.ContentAlternateID));
		}

		[PXInternalUseOnly]
		protected virtual bool Delete(InventorySearchIndex record)
		{
			return PXDatabase.Delete(typeof(InventorySearchIndex),
									  new PXDataFieldRestrict(typeof(InventorySearchIndex.inventoryID).Name, PXDbType.Int, record.InventoryID));
		}
	}
}
