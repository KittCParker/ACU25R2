using System;
using System.Collections.Generic;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.IN;
using PX.Objects.AM.Attributes;
using System.Linq;
using PX.Objects.AM.CacheExtensions;

namespace PX.Objects.AM
{
	/// <summary>
	/// Reusable business object for processing multi-level bom logic
	/// </summary>
	public abstract class MultiLevelBomProcessBase<TGraph, TPrimary> :
		PXGraphExtension<TGraph>
		where TGraph : PXGraph
		where TPrimary : class, IBqlTable, new()
	{
		public virtual MultiLevelBomProcessFilter GetDefaultFilter => new MultiLevelBomProcessFilter
		{
			IsSingleLevel = false,
			EffectiveDate = Base?.Accessinfo?.BusinessDate ?? Common.Dates.Today,
			ExcludedBomStatuses = new List<string> { AMBomStatus.Archived }
		};

		public virtual MultiLevelBomResult MakeMultiLevelBomResultFromResult(PXResult<AMBomItem> result, bool isDefault)
			=> new MultiLevelBomResult(0, PXResult.Unwrap<AMBomItem>(result), PXResult.Unwrap<InventoryItem>(result), PXResult.Unwrap<INItemSite>(result))
			{
				IsDefaultBOM = isDefault
			};

		public virtual MultiLevelBomResults GetMultiLevelBomResults(MultiLevelBomProcessFilter filter)
		{
#if DEBUG
            var sw = System.Diagnostics.Stopwatch.StartNew();
#endif
			var boms = new List<AMBomItem>();
			var results = new MultiLevelBomResults();
			foreach (PXResult<AMBomItem> result in GetBomResultset(filter))
			{
				var bomItem = result.GetItem<AMBomItem>();
				var bomDefaults = PXResult.Unwrap<AMBomItemBomDefaults>(result);
				var isDefualt = IsDefaultBOM(bomItem, bomDefaults, PXResult.Unwrap<AMBomItemActiveAggregate>(result)?.RevisionID);
				var bomResult = MakeMultiLevelBomResultFromResult(result, isDefualt);
				if (filter.IncludeItemCost)
				{
					bomResult.ItemCost = PXResult.Unwrap<INItemCost>(result);
				}

				var existingBom = results.Find(bomItem);
				if (existingBom != null
					|| (filter?.IgnoreReplenishmentSettings != true && !IsManufacturedItem(filter, bomDefaults)))
				{
					continue;
				}

				results.Add(bomResult);

				if (filter.IsSingleLevel) { continue; }
				if (filter.IsMaterialWhereUsed)
				{
					boms.Add(bomItem);
					continue;
				}

				results = DrillDown(bomItem, 1, null, filter, results);
			}

			if (filter.IsMaterialWhereUsed && boms.Count > 0)
			{
				results = DrillUp(boms, 1, filter, results);
			}
#if DEBUG
            sw.Stop();
            AMDebug.TraceWriteLine("Multi Level Process Time: {0}", PXTraceHelper.CreateTimespanMessage(sw.Elapsed));
#endif
			return results;
		}

		public virtual MultiLevelBomResults DrillDown(IBomRevision bomRevision, int level, AMBomItem[] drillDownBoms, MultiLevelBomProcessFilter filter, MultiLevelBomResults currentBomResults)
		{
			var bomResults = new MultiLevelBomResults();
			bomResults.AddRange(currentBomResults);
			if (level >= LowLevel.MaxLowLevel)
			{
				PXTrace.WriteWarning(Messages.GetLocal(Messages.MaxLevelsReached));
				return bomResults;
			}

			var bomResultExisting = bomResults.Find(bomRevision);
			if (level > 1 && bomResultExisting != null)
			{
				var isLowerLevel = bomResultExisting.Level >= level;
				if (isLowerLevel && !bomResultExisting.IsMultiSubassembly)
				{
					bomResultExisting.IsMultiSubassembly = true;
				}

				// Not increasing level so no need to process again
				// or Avoids query again to AMBomMatlDrillDown
				if (isLowerLevel ||
					(bomResultExisting.Level < level && bomResultExisting.IsMultiSubassembly && !bomResultExisting.HasChildKeys))
				{
					return bomResults;
				}
			}

			var bomRevs = new AMBomItem[LowLevel.MaxLowLevel];
			if (drillDownBoms != null)
			{
				Array.Copy(drillDownBoms, bomRevs, LowLevel.MaxLowLevel);
			}

			var levelBomList = new List<AMBomItem>();

			foreach (PXResult<AMBomMatlDrillDown> result in GetSubassemblyMaterialResultset(bomRevision, filter))
			{
				var bomItem = PXResult.Unwrap<AMBomItem>(result);
				var bomInventoryItem = PXResult.Unwrap<InventoryItem>(result);
				var bomMatl = PXResult.Unwrap<AMBomMatlDrillDown>(result);
				var bomDefaults = PXResult.Unwrap<AMBomItemBomDefaults>(result);
				var inItemSite = filter.IncludeSubAssemblyItemSite == true ? PXResult.Unwrap<INItemSite>(result) : null;
				if (string.IsNullOrWhiteSpace(bomItem?.BOMID) || string.IsNullOrWhiteSpace(bomMatl.BOMID))
				{
					continue;
				}

				if((filter.DefaultBomsOnly && !bomDefaults.IsDefaultBOM.GetValueOrDefault()) || !IsMaterialEffective(filter, bomMatl))
				{
					continue;
				}

				var isRecursive = ContainsBom(bomRevs, bomItem);
				if (isRecursive)
				{
					var recursiveMessage = GetRecursiveMessage(bomRevs, bomItem, bomInventoryItem);
					if(recursiveMessage == null)
					{
						continue;
					}

					PXTrace.WriteWarning(recursiveMessage);

					var bomResultRecursive = bomResults.Find(bomItem);
					if (bomResultRecursive != null)
					{
						if (level <= bomResultRecursive.Level && bomResultRecursive.IsRecursive == true)
						{
							continue;
						}

						bomResultRecursive.IsMultiSubassembly = true;
						bomResultRecursive.Level = level;
						bomResultRecursive.RecursiveDetail = bomRevs;
						bomResultRecursive.RecursiveMessages = recursiveMessage;
						continue;
					}

					bomResults.Add(new MultiLevelBomResult(level, bomItem, bomInventoryItem, inItemSite)
					{
						IsDefaultBOM = bomDefaults?.IsDefaultBOM == true,
						IsPurchasedBOM = !IsManufacturedItem(filter, bomDefaults),
						RecursiveDetail = bomRevs
					});

					continue;
				}

				var isMfgItem = IsManufacturedItem(filter, bomDefaults);
				if(!isMfgItem && filter?.IgnoreReplenishmentSettings != true)
				{
					continue;
				}

				levelBomList.Add(bomItem);
				if (bomResultExisting != null)
				{
					bomResultExisting.AddChildKey(bomItem);
				}

				var bomResult = bomResults.Find(bomItem);
				var isExistingResult = bomResult != null;
				if (isExistingResult)
				{
					if (level <= bomResult.Level)
					{
						continue;
					}

					bomResult.IsMultiSubassembly = true;
					bomResult.Level = level;
					continue;
				}

				bomResults.Add(new MultiLevelBomResult(level, bomItem, bomInventoryItem, inItemSite)
				{
					IsDefaultBOM = bomDefaults?.IsDefaultBOM == true,
					IsPurchasedBOM = !isMfgItem
				});
			}

#if DEBUG
			var cntr = 0;
#endif
			foreach (var bomItem in levelBomList)
			{
#if DEBUG
				var nxtLevel = level + 1;
				AMDebug.TraceWriteLine($"[{nxtLevel}-{++cntr}] DrillDown({bomItem.BOMID}, {bomItem.RevisionID}, {nxtLevel}, bomResults count: {bomResults?.Count})   [From {bomRevision?.BOMID}:{bomRevision?.RevisionID}]".PadLeft(3 * level, '-'));
#endif
				if (level.BetweenInclusive(1, LowLevel.MaxLowLevel))
				{
					bomRevs[level - 1] = bomItem;
				}
				bomResults = DrillDown(bomItem, level + 1, bomRevs, filter, bomResults);
			}

			return bomResults;
		}

		/// <summary>
		/// Material where used drill up.
		/// </summary>
		public virtual MultiLevelBomResults DrillUp(List<AMBomItem> materialBOMs, int level, MultiLevelBomProcessFilter filter, MultiLevelBomResults currentBomResults)
		{
			var bomResults = new MultiLevelBomResults();
			bomResults.AddRange(currentBomResults);
			if (level >= LowLevel.MaxLowLevel)
			{
				PXTrace.WriteWarning(Messages.GetLocal(Messages.MaxLevelsReached));
				return bomResults;
			}

			var materialInventoryIDs = new HashSet<int>();
			foreach (var matlBomItem in materialBOMs)
			{
				materialInventoryIDs.Add(matlBomItem.InventoryID.GetValueOrDefault());
			}

			if (materialInventoryIDs.Count == 0) { return currentBomResults; }

			var levelBomList = new List<AMBomItem>();
			foreach (PXResult<AMBomItem> result in GetBomResultsetByMaterial(materialInventoryIDs.ToList(), filter))
			{
				var bomItem = result.GetItem<AMBomItem>();
				var bomInventoryItem = result.GetItem<InventoryItem>();
				var bomMatl = result.GetItem<AMBomMatlDrillDown>();
				var bomDefaults = result.GetItem<AMBomItemBomDefaults>();
				if (string.IsNullOrWhiteSpace(bomItem?.BOMID) || string.IsNullOrWhiteSpace(bomMatl.BOMID) || (filter.DefaultBomsOnly && !bomDefaults.IsDefaultBOM.GetValueOrDefault()))
				{
					continue;
				}

				var isMfgItem = IsManufacturedItem(filter, bomDefaults);
				if (!isMfgItem && filter?.IgnoreReplenishmentSettings != true)
				{
					continue;
				}

				var bomResult = bomResults.Find(bomItem);
				var isExistingResult = bomResult != null;
				if (isExistingResult)
				{
					if (level <= bomResult.Level)
					{
						continue;
					}

					bomResult.IsMultiSubassembly = true;
					bomResult.Level = level;
					continue;
				}

				levelBomList.Add(bomItem);
				bomResults.Add(new MultiLevelBomResult(level, bomItem, bomInventoryItem, result.GetItem<INItemSite>())
				{
					IsDefaultBOM = bomDefaults?.IsDefaultBOM == true,
					IsPurchasedBOM = !isMfgItem
				});
			}

			if (levelBomList.Count == 0)
			{
				return bomResults;
			}

			return DrillUp(levelBomList, level + 1, filter, bomResults);
		}

		public virtual bool IsMaterialEffective(MultiLevelBomProcessFilter filter, AMBomMatlDrillDown matlOper)
		{
			return IsMaterialEffective(filter, matlOper?.EffDate, matlOper?.ExpDate);
		}

		public virtual bool IsMaterialEffective(MultiLevelBomProcessFilter filter, DateTime? effDate, DateTime? expDate)
		{
			return filter?.EffectiveDate == null ||
				(effDate == null && expDate == null) ||
				effDate.LessThanOrEqualTo(filter.EffectiveDate)
					|| expDate.GreaterThan(filter.EffectiveDate);
		}

		public virtual string GetReplenishmentSource(MultiLevelBomProcessFilter filter, InventoryItem item, int? siteID)
        {
			return GetReplenishmentSource(filter, item, INItemSite.PK.Find(Base, item?.InventoryID, siteID));
        }

		public virtual string GetReplenishmentSource(MultiLevelBomProcessFilter filter, InventoryItem invItem, INItemSite inItemSite)
		{
			var ignoreSource = filter?.IgnoreReplenishmentSettings == true;
			var inSiteExtension = inItemSite == null ? null : PXCache<INItemSite>.GetExtension<INItemSiteExt>(inItemSite);
			var itemExtension = invItem == null ? null : PXCache<InventoryItem>.GetExtension<InventoryItemExt>(invItem);
			return GetReplenishmentSource(ignoreSource, itemExtension?.AMBOMID, invItem?.ReplenishmentSource, inSiteExtension?.AMBOMID, inItemSite?.ReplenishmentSource);
		}

		public virtual string GetReplenishmentSource(bool ignoreReplenishmentSettings, string itemBomID, string itemReplenishmentSource, string itemSiteBomID, string itemSiteReplenishmentSource)
		{
			var hasBom = !string.IsNullOrWhiteSpace(itemSiteBomID ?? itemBomID);
			if(hasBom && ignoreReplenishmentSettings)
			{
				return INReplenishmentSource.Manufactured;
			}

			var repSource = (itemSiteReplenishmentSource ?? itemReplenishmentSource) ?? INReplenishmentSource.None;
			return !hasBom && repSource == INReplenishmentSource.Manufactured ? INReplenishmentSource.Purchased : repSource;
		}

		public virtual string GetRecursiveMessage(AMBomItem[] bomLevels, IBomRevision recursiveBom, InventoryItem inventoryItem)
		{
			if (bomLevels == null || bomLevels.Length == 0 || recursiveBom?.BOMID == null)
			{
				return null;
			}

			var sb = new System.Text.StringBuilder();
			var lastLevel = -1;
			for (var i = 0; i < bomLevels.Length; i++)
			{
				var bom = bomLevels[i];
				if (bom?.BOMID == null)
				{
					continue;
				}

				lastLevel = i + 1;
				var inventoryCD = InventoryItem.PK.Find(Base, bom.InventoryID)?.InventoryCD ?? string.Empty;
				sb.Append($"[{i + 1}] {bom.BOMID}:{bom.RevisionID} {inventoryCD?.Trim()} -> ");
			}

			if (lastLevel != -1)
			{
				var inventoryCD = inventoryItem?.InventoryCD ?? string.Empty;
				sb.Append($"[{lastLevel+1}] {recursiveBom.BOMID}:{recursiveBom.RevisionID} {inventoryCD.Trim()}");
			}

			return Messages.GetLocal(Messages.RecursiveBomFound, recursiveBom.BOMID, recursiveBom.RevisionID, sb.ToString());
		}

		private static bool ContainsBom(IBomRevision[] bomRevisions, IBomRevision bomRevision)
		{
			return bomRevisions != null && bomRevision?.BOMID != null &&
					Array.Find(bomRevisions, b => b?.BOMID == bomRevision.BOMID && b?.RevisionID == bomRevision.RevisionID) != null;
		}

		public virtual bool IsManufacturedItem(MultiLevelBomProcessFilter filter, AMBomItemBomDefaults bomItemDefaults)
		{
			return IsManufacturedItem(filter?.IgnoreReplenishmentSettings == true, bomItemDefaults?.ItemBOMID, bomItemDefaults?.ItemReplenishmentSource, bomItemDefaults?.ItemSiteBOMID, bomItemDefaults?.ItemSiteReplenishmentSource);
		}

		public virtual bool IsManufacturedItem(bool ignoreReplenishmentSettings, string itemBomID, string itemReplenishmentSource, string itemSiteBomID, string itemSiteReplenishmentSource)
		{
			return GetReplenishmentSource(ignoreReplenishmentSettings, itemBomID, itemReplenishmentSource, itemSiteBomID, itemSiteReplenishmentSource) == INReplenishmentSource.Manufactured;
		}

		public virtual Tuple<PXSelectBase<AMBomMatlDrillDown>, List<object>> GetSubassemblyMaterialCommand(IBomRevision bomRevision, MultiLevelBomProcessFilter filter)
		{
			var parameters = new List<object>();
			var matlCommand = GetSubassemblyMaterialCommandBase();

			parameters.Add(bomRevision?.BOMID);
			parameters.Add(bomRevision?.RevisionID);

			if (filter?.EffectiveDate != null)
			{
				matlCommand.WhereAnd<Where<AMBomItem.effStartDate, IsNull,
				Or<AMBomItem.effStartDate, LessEqual<Required<AMBomItem.effStartDate>>,
				And<Where<AMBomItem.effEndDate, IsNull,
				Or<AMBomItem.effEndDate, GreaterEqual<Required<AMBomItem.effEndDate>>>>>>>>();
				parameters.Add(filter.EffectiveDate);
				parameters.Add(filter.EffectiveDate);
			}

			if (filter?.ExcludedBomStatuses != null)
			{
				foreach (var excludeStatus in filter.ExcludedBomStatuses)
				{
					matlCommand.WhereAnd<Where<AMBomItem.status, NotEqual<Required<AMBomItem.status>>>>();
					parameters.Add(excludeStatus);
				}
			}

			if (filter?.IncludeSubAssemblyItemSite == true)
			{
				matlCommand.Join<LeftJoin<INItemSite, On<AMBomItem.inventoryID, Equal<INItemSite.inventoryID>,
					And<INItemSite.siteID, Equal<AMBomItem.siteID>>>>>();
			}

			return new Tuple<PXSelectBase<AMBomMatlDrillDown>, List<object>>(matlCommand, parameters);
		}

		public virtual PXSelectBase<AMBomMatlDrillDown> GetSubassemblyMaterialCommandBase()
		{
			return new PXSelectJoin<
				AMBomMatlDrillDown,
				InnerJoin<AMBomItem,
					On<AMBomMatlDrillDown.inventoryID, Equal<AMBomItem.inventoryID>>,
				LeftJoin<AMBomItemActiveAggregate,
					On<AMBomItem.bOMID, Equal<AMBomItemActiveAggregate.bOMID>>,
				InnerJoin<InventoryItem,
					On<AMBomItem.inventoryID, Equal<InventoryItem.inventoryID>>,
				LeftJoin<AMBomItemBomDefaults,
					On<AMBomItem.bOMID, Equal<AMBomItemBomDefaults.bOMID>,
					And<AMBomItem.revisionID, Equal<AMBomItemBomDefaults.revisionID>>>>>>>,
				Where<AMBomMatlDrillDown.bOMID, Equal<Required<AMBomMatlDrillDown.bOMID>>,
					And<AMBomMatlDrillDown.revisionID, Equal<Required<AMBomMatlDrillDown.revisionID>>>>,
				OrderBy<
					Asc<AMBomMatlDrillDown.operationCD,
					Asc<AMBomMatlDrillDown.sortOrder,
					Asc<AMBomMatlDrillDown.lineID>>>>
						>(Base);
		}

		public virtual PXResultset<AMBomMatlDrillDown> GetSubassemblyMaterialResultset(IBomRevision bomRevision, MultiLevelBomProcessFilter filter)
		{
			var resultCommand = GetSubassemblyMaterialCommand(bomRevision, filter);
			using (new PXFieldScope(resultCommand.Item1.View, GetSubassemblyMaterialQueryFieldScope(filter)))
			{
				return resultCommand.Item1.Select(resultCommand.Item2?.ToArray());
			}
		}

		public virtual IEnumerable<Type> GetSubassemblyMaterialQueryFieldScope(MultiLevelBomProcessFilter filter)
		{
			yield return typeof(AMBomMatlDrillDown);
			yield return typeof(AMBomItem);
			yield return typeof(AMBomItemActiveAggregate);
			yield return typeof(AMBomItemBomDefaults);

			yield return typeof(InventoryItem.inventoryID);
			yield return typeof(InventoryItem.inventoryCD);
			yield return typeof(InventoryItem.descr);
			yield return typeof(InventoryItem.valMethod);
			yield return typeof(InventoryItem.itemClassID);
			yield return typeof(InventoryItem.replenishmentSource);
			yield return typeof(InventoryItem.itemType);
			yield return typeof(InventoryItemExt.aMBOMID);
			yield return typeof(InventoryItemExt.aMMinOrdQty);
			yield return typeof(InventoryItemExt.aMMaxOrdQty);
			yield return typeof(InventoryItemExt.aMLotSize);
			yield return typeof(InventoryItemExt.aMQtyRoundUp);

			if (filter?.IncludeSubAssemblyItemSite == true)
			{
				yield return typeof(INItemSite.inventoryID);
				yield return typeof(INItemSite.siteID);
				yield return typeof(INItemSite.replenishmentSource);
				yield return typeof(INItemSite.pendingStdCost);
				yield return typeof(INItemSite.stdCost);
				yield return typeof(INItemSite.tranUnitCost);
				yield return typeof(INItemSite.lastCost);
				if (filter?.IncludeItemCost == true)
				{
					yield return typeof(INItemSite.avgCost);
					yield return typeof(INItemSite.minCost);
					yield return typeof(INItemSite.maxCost);
				}
				yield return typeof(INItemSiteExt.aMMinOrdQty);
				yield return typeof(INItemSiteExt.aMMaxOrdQty);
				yield return typeof(INItemSiteExt.aMLotSize);
				yield return typeof(INItemSiteExt.aMBOMID);
			}
		}

		public virtual IEnumerable<Type> GetBomQueryFieldScope(MultiLevelBomProcessFilter filter)
		{
			yield return typeof(AMBomItem);
			yield return typeof(AMBomItemActiveAggregate);
			yield return typeof(AMBomItemBomDefaults);

			yield return typeof(InventoryItem.inventoryID);
			yield return typeof(InventoryItem.inventoryCD);
			yield return typeof(InventoryItem.descr);
			yield return typeof(InventoryItem.valMethod);
			yield return typeof(InventoryItem.itemClassID);
			yield return typeof(InventoryItem.replenishmentSource);
			yield return typeof(InventoryItem.itemType);
			yield return typeof(InventoryItemExt.aMBOMID);
			yield return typeof(InventoryItemExt.aMMinOrdQty);
			yield return typeof(InventoryItemExt.aMMaxOrdQty);
			yield return typeof(InventoryItemExt.aMLotSize);
			yield return typeof(InventoryItemExt.aMQtyRoundUp);

			yield return typeof(INItemSite.inventoryID);
			yield return typeof(INItemSite.siteID);
			yield return typeof(INItemSite.replenishmentSource);
			yield return typeof(INItemSite.pendingStdCost);
			yield return typeof(INItemSite.stdCost);
			yield return typeof(INItemSite.tranUnitCost);
			yield return typeof(INItemSite.lastCost);
			if (filter.IncludeItemCost)
			{
				yield return typeof(INItemSite.avgCost);
				yield return typeof(INItemSite.minCost);
				yield return typeof(INItemSite.maxCost); 
			}
			yield return typeof(INItemSiteExt.aMMinOrdQty);
			yield return typeof(INItemSiteExt.aMMaxOrdQty);
			yield return typeof(INItemSiteExt.aMLotSize);
			yield return typeof(INItemSiteExt.aMBOMID);

			yield return typeof(AMBomMatlDrillDown);
			if (filter.IncludeItemCost)
			{
				yield return typeof(INItemCost);
			}
		}

		public virtual PXResultset<AMBomItem> GetBomResultset(MultiLevelBomProcessFilter filter)
		{
			var resultCommand = GetBomResultCommand(filter);
			using (new PXReadBranchRestrictedScope())
			using (new PXFieldScope(resultCommand.Item1.View, GetBomQueryFieldScope(filter)))
			{
				return resultCommand.Item1.Select(resultCommand.Item2?.ToArray());
			}
		}

		public virtual PXResultset<AMBomItem> GetBomResultsetByMaterial(List<int> materialInventoryIDs, MultiLevelBomProcessFilter filter)
		{
			var adjustedFilter = new MultiLevelBomProcessFilter
			{
				IsSingleLevel = false,
				EffectiveDate = filter.EffectiveDate,
				ExcludedBomStatuses = filter.ExcludedBomStatuses
			};
			var resultCommand = GetBomResultCommand(adjustedFilter);
			if (materialInventoryIDs != null || materialInventoryIDs.Count() > 0)
			{
				resultCommand.Item2.AddRange(JoinAMBomMatlDrillDown(resultCommand.Item1, materialInventoryIDs, filter.EffectiveDate));
			}

			using (new PXFieldScope(resultCommand.Item1.View, GetBomQueryFieldScope(adjustedFilter)))
			{
				return resultCommand.Item1.Select(resultCommand.Item2?.ToArray());
			}
		}

		public virtual PXSelectBase<AMBomItem> GetBomResultCommandBase()
		{
			return new PXSelectJoin<AMBomItem,
				LeftJoin<AMBomItemActiveAggregate,
					On<AMBomItem.bOMID, Equal<AMBomItemActiveAggregate.bOMID>>,
				LeftJoin<AMBomItemBomDefaults,
					On<AMBomItem.bOMID, Equal<AMBomItemBomDefaults.bOMID>,
						And<AMBomItem.revisionID, Equal<AMBomItemBomDefaults.revisionID>>>,
				InnerJoin<InventoryItem,
					On<AMBomItem.inventoryID, Equal<InventoryItem.inventoryID>>,
				LeftJoin<INItemSite, On<AMBomItem.inventoryID, Equal<INItemSite.inventoryID>,
					And<INItemSite.siteID, Equal<AMBomItem.siteID>>>>>>>>(Base);
		}

		protected virtual List<object> JoinAMBomMatlDrillDown(PXSelectBase<AMBomItem> bomCommand, List<int> materialInventoryIDs, DateTime? effectiveDate)
		{
			var parameters = new List<object>();
			bomCommand.Join<InnerJoin<AMBomMatlDrillDown,
							On<AMBomItem.bOMID, Equal<AMBomMatlDrillDown.bOMID>,
							   And<AMBomItem.revisionID, Equal<AMBomMatlDrillDown.revisionID>>>>>();
			bomCommand.WhereAnd<Where2<
					Where<AMBomMatlDrillDown.effDate, IsNull,
						Or<AMBomMatlDrillDown.effDate, LessEqual<Required<AMBomMatlDrillDown.effDate>>>>,
					And<Where<AMBomMatlDrillDown.expDate, IsNull,
						Or<AMBomMatlDrillDown.expDate, GreaterEqual<Required<AMBomMatlDrillDown.effDate>>>>>>>();
			parameters.Add(effectiveDate);
			parameters.Add(effectiveDate);

			bomCommand.WhereAnd<Where<AMBomMatlDrillDown.inventoryID, In<Required<AMBomMatlDrillDown.inventoryID>>>>();
			parameters.Add(materialInventoryIDs.ToArray());

			return parameters;
		}

		public virtual Tuple<PXSelectBase<AMBomItem>, List<object>> GetBomResultCommand(MultiLevelBomProcessFilter filter)
		{
			var bomCommand = GetBomResultCommandBase();
			var parameters = new List<object>();
			if(filter == null)
			{
				return new Tuple<PXSelectBase<AMBomItem>, List<object>>(bomCommand, parameters);
			}

			if (filter.IncludeItemCost)
			{
				bomCommand.Join<LeftJoin<INItemCost, On<INItemCost.inventoryID, Equal<InventoryItem.inventoryID>,
									And<INItemCost.curyID, Equal<Current<AccessInfo.baseCuryID>>>>>>();
			}

			if (filter.IsMaterialWhereUsed)
			{
				parameters.AddRange(JoinAMBomMatlDrillDown(bomCommand, new List<int> { filter.MaterialInventoryID.GetValueOrDefault() }, filter.EffectiveDate));
			}

			var isByBom = false;
			if (!string.IsNullOrWhiteSpace(filter.BOMID))
            {
                bomCommand.WhereAnd<Where<AMBomItem.bOMID, Equal<Required<AMBomItem.bOMID>>>>();
				parameters.Add(filter.BOMID);
				isByBom = true;
            }

			var isByRevision = false;
            if (isByBom && !string.IsNullOrWhiteSpace(filter.RevisionID))
            {
                bomCommand.WhereAnd<Where<AMBomItem.revisionID, Equal<Required<AMBomItem.revisionID>>>>();
				parameters.Add(filter.RevisionID);
				isByRevision = true;
            }

			if (!isByRevision && filter.EffectiveDate != null)
			{
				bomCommand.WhereAnd<Where<AMBomItem.effStartDate, IsNull,
				Or<AMBomItem.effStartDate, LessEqual<Required<AMBomItem.effStartDate>>,
				And<Where<AMBomItem.effEndDate, IsNull,
				Or<AMBomItem.effEndDate, GreaterEqual<Required<AMBomItem.effEndDate>>>>>>>>();
				parameters.Add(filter.EffectiveDate);
				parameters.Add(filter.EffectiveDate);
			}

			if (!isByRevision && filter.ExcludedBomStatuses != null)
			{
				foreach (var excludeStatus in filter.ExcludedBomStatuses)
				{
					bomCommand.WhereAnd<Where<AMBomItem.status, NotEqual<Required<AMBomItem.status>>>>();
					parameters.Add(excludeStatus);
				}
			}

			if(isByBom)
			{
				return new Tuple<PXSelectBase<AMBomItem>, List<object>>(bomCommand, parameters);
			}

			if (filter.ItemClassID != null)
            {
                bomCommand.WhereAnd<Where<InventoryItem.itemClassID, Equal<Required<InventoryItem.itemClassID>>>>();
				parameters.Add(filter.ItemClassID);
            }

            if (PXAccess.FeatureInstalled<CS.FeaturesSet.warehouse>() && filter.SiteID != null)
            {
                bomCommand.WhereAnd<Where<AMBomItem.siteID, Equal<Required<AMBomItem.siteID>>>>();
				parameters.Add(filter.SiteID);
            }

            if (filter.InventoryID != null)
            {
                bomCommand.WhereAnd<Where<AMBomItem.inventoryID, Equal<Required<AMBomItem.inventoryID>>>>();
				parameters.Add(filter.InventoryID);
            }

            if (PXAccess.FeatureInstalled<CS.FeaturesSet.subItem>() && filter.SubItemID != null)
            {
                bomCommand.WhereAnd<Where<AMBomItem.subItemID, Equal<Required<AMBomItem.subItemID>>>>();
				parameters.Add(filter.SubItemID);
            }

			return new Tuple<PXSelectBase<AMBomItem>, List<object>>(bomCommand, parameters);
		}

		public virtual bool IsDefaultBOM(AMBomItem bomItem, AMBomItemBomDefaults bomDefault, string defaultActiveRev)
		{
			return IsMatchingRevision(bomItem, defaultActiveRev) && bomDefault?.IsDefaultBOM == true;
		}

		public virtual bool IsMatchingRevision(AMBomItem bomItem, string defaultActiveRev)
		{
			return !string.IsNullOrWhiteSpace(defaultActiveRev) && bomItem?.RevisionID != null && bomItem.RevisionID.Equals(defaultActiveRev);
		}

		public virtual PXResultset<AMBomMatl> GetBomMaterial(AMBomItem bomItem)
		{
			return GetBomMaterial(bomItem?.BOMID, bomItem?.RevisionID);
		}

		public virtual PXResultset<AMBomMatl> GetBomMaterial(string bomID, string revisionID)
		{
			return SelectFrom<AMBomMatl>
				.InnerJoin<AMBomOper>
					.On<AMBomMatl.bOMID.IsEqual<AMBomOper.bOMID>
						.And<AMBomMatl.revisionID.IsEqual<AMBomOper.revisionID>
						.And<AMBomMatl.operationID.IsEqual<AMBomOper.operationID>>>>
				.InnerJoin<InventoryItem>
					.On<AMBomMatl.inventoryID.IsEqual<InventoryItem.inventoryID>>
				.Where<AMBomMatl.bOMID.IsEqual<@AMP.AsUnicodeString>
					.And<AMBomMatl.revisionID.IsEqual<@AMP.AsUnicodeString>>
					>.View.Select(Base, bomID, revisionID);
		}

		public virtual decimal? GetItemUnitCost(InventoryItem inventoryItem, INItemSite itemSite, int? siteid, bool usePending)
		{
			decimal? unitCost = null;
			if (inventoryItem?.ValMethod == null)
			{
				return unitCost;
			}

			// [1.1] Get the InItemSite Record
			itemSite = itemSite ?? InventoryHelper.CacheQueryINItemSite(Base.Caches[typeof(INItemSite)], inventoryItem.InventoryID, siteid);
			if (inventoryItem.ValMethod == INValMethod.Standard)
			{
				unitCost = GetItemStandardCost(inventoryItem, itemSite, usePending);
				if (unitCost != null)
				{
					return unitCost;
				}
			}

			unitCost = GetItemUnitCost(itemSite);
			if (unitCost != null)
			{
				return unitCost;
			}

			// [1.2] Get the item cost Record (same lookup order as bom/prod matl unit cost default)
			INItemCost itemCost = INItemCost.PK.Find(Base, inventoryItem.InventoryID, Base.Accessinfo.BaseCuryID);

			unitCost = GetItemUnitCost(itemCost);
			if (unitCost != null)
			{
				return unitCost;
			}

			// [2] Get the Default site for the Inventory Item
			itemSite = PXSelect<INItemSite,
				Where<INItemSite.inventoryID, Equal<Required<INItemSite.inventoryID>>,
					And<INItemSite.isDefault, Equal<True>>>>.Select(Base, inventoryItem.InventoryID);

			unitCost = GetItemUnitCost(itemSite);
			if (unitCost != null)
			{
				return unitCost;
			}

			// [3] Get the first found site for the Inventory Item
			itemSite = PXSelect<INItemSite,
				Where<INItemSite.inventoryID, Equal<Required<INItemSite.inventoryID>>
				>>.Select(Base, inventoryItem.InventoryID);

			unitCost = GetItemUnitCost(itemSite);
			return unitCost ?? 0m;
		}

		public virtual decimal? GetItemStandardCost(InventoryItem inventoryItem, INItemSite itemSite, bool usePending)
		{
			var itemCurySettings = InventoryItemCurySettings.PK.Find(Base, inventoryItem.InventoryID, Base.Accessinfo.BaseCuryID);
			return GetItemStandardCost(itemCurySettings, itemSite, usePending);
		}

		public virtual decimal? GetItemStandardCost(InventoryItemCurySettings itemCurySettings, INItemSite itemSite, bool usePending)
		{
			if (itemSite != null && itemSite.StdCostOverride == true)
			{
				return usePending ? itemSite.PendingStdCost : itemSite.StdCost;
			}

			if (itemCurySettings != null)
			{
				return usePending ? itemCurySettings.PendingStdCost : itemCurySettings.StdCost;
			}
			return 0m;
		}

		public virtual decimal? GetItemUnitCost(INItemSite inItemSite)
        {
            if (inItemSite != null && (inItemSite.TranUnitCost != null || inItemSite.LastCost != null))
            {
                if ((inItemSite.TranUnitCost ?? 0) == 0 && (inItemSite.LastCost ?? 0) != 0)
                {
                    return inItemSite.LastCost;
                }

                return inItemSite.TranUnitCost;
            }

            return null;
        }

        public virtual decimal? GetItemUnitCost(INItemCost inItemCost)
        {
            if (inItemCost != null && (inItemCost.TranUnitCost != null || inItemCost.LastCost != null))
            {
                if ((inItemCost.TranUnitCost ?? 0) == 0 && (inItemCost.LastCost ?? 0) != 0)
                {
                    return inItemCost.LastCost;
                }

                return inItemCost.TranUnitCost ?? 0;
            }

            return null;
        }
	}


	public sealed class MultiLevelBomResults : Dictionary<string, MultiLevelBomResult>
	{
		public bool IsWhereUsedResults { get; set; }

		public IEnumerable<MultiLevelBomResult> OrderByLevel()
			=> IsWhereUsedResults ? Values.OrderBy(r => r.Level) : Values.OrderByDescending(r => r.Level);

		public void Add(MultiLevelBomResult bomResult)
		{
			this[bomResult.Key] = bomResult;
		}

		public bool AddIfHigherLevel(MultiLevelBomResult bomResult)
		{
			var existing = Find(bomResult);
			if (existing == null || existing.Level < bomResult.Level)
			{
				this[bomResult.Key] = bomResult;
				return true;
			}
			return false;
		}

		public void AddRange(MultiLevelBomResults results)
		{
			if (results == null) { return; }
			foreach (var result in results.Values)
			{
				Add(result);
			}
		}

		public MultiLevelBomResult Find(MultiLevelBomResult bomResult)
			=> Find(bomResult.Key);

		public MultiLevelBomResult Find(IBomRevision bomItem)
			=> Find(MultiLevelBomResult.CreateKey(bomItem));

		public MultiLevelBomResult Find(string key)
			=> TryGetValue(key, out var bomResult) ? bomResult : null;
	}

	/// <summary>
	/// Result of reusable multi level bom process
	/// </summary>
	[Serializable]
	[System.Diagnostics.DebuggerDisplay("{DebuggerDisplay,nq}")]
	public class MultiLevelBomResult
	{
		internal string DebuggerDisplay => $"{Key}-{Level}";

		public int InventoryID  { get; private set; }
		public int Level { get; set; }
		public bool IsDefaultBOM { get; set; }
		public bool IsRecursive => RecursiveDetail != null && RecursiveDetail.Length > 0;
		public AMBomItem[] RecursiveDetail { get; set; }
		public string RecursiveMessages { get; set; }
		public bool IsPurchasedBOM { get; set; }
		public AMBomItem BomItem { get; private set; }
		public InventoryItem InventoryItem { get; private set; }
		public INItemCost ItemCost { get; set; }
		public INItemSite ItemSite { get; private set; }
		public List<INItemSite> ItemSites { get; set; }
		public string Key { get; private set; }
		public List<string> ChildKeys { get; private set; }
		public bool HasChildKeys => ChildKeys != null && ChildKeys.Count > 0;
		public bool IsMultiSubassembly { get; set; }
		/// <summary>
		/// During PXProcessing, to report errors, the original Index needs to be used (this value).
		/// </summary>
		public int ProcessIndex { get; set; }

		public MultiLevelBomResult(int level, AMBomItem bomItem, InventoryItem inventoryItem, INItemSite itemSite)
		{
			Level = level;
			BomItem = bomItem ?? throw new ArgumentNullException(nameof(bomItem));
			InventoryItem = inventoryItem ?? throw new ArgumentNullException(nameof(inventoryItem));
			ItemSite = itemSite;
			InventoryID = InventoryItem.InventoryID ?? 0;
			Key = CreateKey(bomItem);
		}

		public void AddChildKey(IBomRevision bomRevision)
		{
			if (bomRevision?.BOMID == null)
			{
				return;
		}

			if (ChildKeys == null)
			{
				ChildKeys = new List<string>();
			}

			ChildKeys.Add(CreateKey(bomRevision));
		}

		public static string CreateKey(IBomRevision bomRevision) => AsCombinedKey(bomRevision?.BOMID, bomRevision?.RevisionID);

		public static string AsCombinedKey(params object[] keys) => string.Join(":", keys);
	}

	/// <summary>
	/// Options used for running multi level bom process
	/// </summary>
	[Serializable]
	public class MultiLevelBomProcessFilter
	{
		public bool IsSingleLevel { get; set; }
		public bool IsMaterialWhereUsed => MaterialInventoryID != null;
		public virtual bool IgnoreReplenishmentSettings { get; set; }
		public virtual bool DefaultBomsOnly { get; set; }
		public virtual DateTime? EffectiveDate { get; set; }
		public virtual int? ItemClassID { get; set; }
		public virtual int? SiteID { get; set; }
		public virtual int? InventoryID { get; set; }
		public virtual int? MaterialInventoryID { get; set; }
		public virtual int? SubItemID { get; set; }
		public virtual string BOMID { get; set; }
		public virtual string RevisionID { get; set; }
		public virtual List<string> ExcludedBomStatuses { get; set; }
		public virtual bool IncludeItemCost { get; set; }
		public virtual bool IncludeSubAssemblyItemSite { get; set; }

		public MultiLevelBomProcessFilter()
		{
			ExcludedBomStatuses = new List<string>();
		}
	}
}
