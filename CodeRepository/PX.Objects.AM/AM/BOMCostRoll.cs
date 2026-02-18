using System;
using PX.Data;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using PX.Objects.AM.CacheExtensions;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.AM.Attributes;
using PX.Objects.Common;
using PX.Data.BQL.Fluent;
using PX.Data.BQL;
using PX.Common;

namespace PX.Objects.AM
{
	/// <summary>
	/// Processing graph for 'Process Cost Rollup Results' (AM508000) screen.
	/// Responsible for taking the results of <see cref="GenerateCostRollupProcess"/> and performing such actions as: Update Pending Costs, Update Material Costs, Archive, Update Pending Cost & Archive.
	/// </summary>
	public class BOMCostRoll : PXGraph<BOMCostRoll>
	{
		public PXCancel<RollupSettings> Cancel;

        public PXFilter<RollupSettings> Settings;

		[PXFilterable]
        [PXViewName(Messages.BOMCost)]
        public PXFilteredProcessingJoin<AMBomCost, RollupSettings,
            InnerJoin<AMBomItem, On<AMBomCost.bOMID, Equal<AMBomItem.bOMID>,
                And<AMBomCost.revisionID, Equal<AMBomItem.revisionID>>>>,
            Where<AMBomCost.userID.IsEqual<AccessInfo.userID.FromCurrent>
				.And<AMBomCost.curyID.IsEqual<AccessInfo.baseCuryID.FromCurrent>>
				.And<Brackets<AMBomCost.itemClassID.IsEqual<RollupSettings.itemClassID.FromCurrent>
						.Or<RollupSettings.itemClassID.FromCurrent.IsNull>>>
				.And<Brackets<AMBomCost.siteID.IsEqual<RollupSettings.siteID.FromCurrent>
						.Or<RollupSettings.siteID.FromCurrent.IsNull>>>
				.And<Brackets<AMBomCost.inventoryID.IsEqual<RollupSettings.inventoryID.FromCurrent>
						.Or<RollupSettings.inventoryID.FromCurrent.IsNull>>>
				.And<Brackets<AMBomCost.bOMID.IsEqual<RollupSettings.bOMID.FromCurrent>
						.Or<RollupSettings.bOMID.FromCurrent.IsNull>>>
				.And<Brackets<AMBomCost.revisionID.IsEqual<RollupSettings.revisionID.FromCurrent>
						.Or<RollupSettings.revisionID.FromCurrent.IsNull>>>
				.And<Brackets<RollupSettings.processAction.FromCurrent.IsEqual<CostRollProcessAction.undefined>
					.Or<Brackets<RollupSettings.processAction.FromCurrent.IsEqual<CostRollProcessAction.updateMaterialCosts>
						.And<AMBomCost.hasMaterialProcessed.IsEqual<False>>>>
					.Or<Brackets<RollupSettings.processAction.FromCurrent.IsEqual<CostRollProcessAction.archive>
						.And<AMBomCost.hasArchiveProcessed.IsEqual<False>>>>
					.Or<Brackets<RollupSettings.processAction.FromCurrent.IsIn<CostRollProcessAction.updatePendingCosts, CostRollProcessAction.updatePendingCostArchive>
						.And<AMBomCost.hasPendingProcessed.IsEqual<False>
						.And<AMBomCost.valMethod.IsEqual<INValMethod.standard>>>>>>>>,
			OrderBy<Asc<AMBomCost.bOMID, Asc<AMBomCost.revisionID>>>> BomCostRecs;

        [PXHidden]
        public PXSelect<InventoryItem> InvItemRecs;
		[PXHidden]
        public PXSelect<INItemSite> ItemSiteRecs;
        [PXHidden]
        public SelectFrom<InventoryItemCurySettings>.
			Where<InventoryItemCurySettings.inventoryID.IsEqual<InventoryItem.inventoryID.AsOptional>.
		And<InventoryItemCurySettings.curyID.IsEqual<AccessInfo.baseCuryID.AsOptional>>>.View ItemCurySettings;
		//Required to update InventoryItem
		public PXSetup<CommonSetup> CommonSetupView;

        //Required when updating InventoryItem and/or INItemSite
        public PXSetup<INSetup> INSetup;

        //Required to control Visibility of the Archive button
        public PXSetup<AMBSetup> AMBomSetup;
		[PXHidden]
        public PXSelect<AMBomCostHistory> BomCostHistoryRecs;

		public bool MBCEnabled => PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>();

		public BOMCostRoll()
        {
            BomCostRecs.AllowDelete = false;
            BomCostRecs.AllowInsert = false;
            PXUIFieldAttribute.SetEnabled(BomCostRecs.Cache, null, false);
            PXUIFieldAttribute.SetEnabled<AMBomCost.selected>(BomCostRecs.Cache, null, true);
			PXUIFieldAttribute.SetVisible<RollupSettings.siteID>(Settings.Cache, null, !MBCEnabled);

			var filter = Settings.Current;
			BomCostRecs.SetProcessDelegate(
				delegate (List<AMBomCost> list)
				{
					Process(list, filter);
				});

			#region Required for backward compatibly and Endpoint support
			var isApi = IsContractBasedAPI;
			start.SetEnabled(isApi);
			start.SetVisible(isApi);
			Archive.SetEnabled(isApi);
			Archive.SetVisible(isApi);
			updpnd.SetEnabled(isApi);
			updpnd.SetVisible(isApi);
			PXUIFieldAttribute.SetVisible<RollupSettings.effectiveDate>(Settings.Cache, null, isApi);
			PXUIFieldAttribute.SetVisible<RollupSettings.snglMlti>(Settings.Cache, null, isApi);
			PXUIFieldAttribute.SetVisible<RollupSettings.incMatScrp>(Settings.Cache, null, isApi);
			PXUIFieldAttribute.SetVisible<RollupSettings.incFixed>(Settings.Cache, null, isApi);
			PXUIFieldAttribute.SetVisible<RollupSettings.updateMaterial>(Settings.Cache, null, isApi);
			PXUIFieldAttribute.SetVisible<RollupSettings.usePending>(Settings.Cache, null, isApi);
			PXUIFieldAttribute.SetVisible<RollupSettings.ignoreMinMaxLotSizeValues>(Settings.Cache, null, isApi);
			#endregion
        }

		public override void InitCacheMapping(Dictionary<Type, Type> map)
		{
			base.InitCacheMapping(map);
			Caches.AddCacheMapping(typeof(AMBomItemActive), typeof(AMBomItemActive));
			Caches.AddCacheMapping(typeof(AMBomItem), typeof(AMBomItem));
		}

		#region CACHEATTACHED

		[PXInt]
        protected virtual void _(Events.CacheAttached<InventoryItem.parentItemClassID> e) { }

        [PXDBInt]
        [PXUIField(DisplayName = "Item Class", Visibility = PXUIVisibility.SelectorVisible)]
        protected virtual void _(Events.CacheAttached<InventoryItem.itemClassID> e) { }

		[PXDBInt]
		[PXUIField(DisplayName = "Default Receipt To")]
		protected virtual void _(Events.CacheAttached<INItemSite.dfltReceiptLocationID> e) { }

		[PXDBInt]
		[PXUIField(DisplayName = "Default Issue From")]
		protected virtual void _(Events.CacheAttached<INItemSite.dfltShipLocationID> e) { }

		[PXDBInt]
		[PXUIField(DisplayName = "Default Receipt To")]
		protected virtual void _(Events.CacheAttached<InventoryItemCurySettings.dfltReceiptLocationID> e) { }

		[PXDBInt]
		[PXUIField(DisplayName = "Default Warehouse")]
		protected virtual void _(Events.CacheAttached<InventoryItemCurySettings.dfltSiteID> e) { }

		[PXDBInt]
		[PXUIField(DisplayName = "Default Issue From")]
		protected virtual void _(Events.CacheAttached<InventoryItemCurySettings.dfltShipLocationID> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBTimeSpanLong]
		protected virtual void _(Events.CacheAttached<AMBomCostHistory.fixedLaborTime> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBTimeSpanLong]
		protected virtual void _(Events.CacheAttached<AMBomCostHistory.machineTime> e) { }

		[PXMergeAttributes(Method = MergeMethod.Append)]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBTimeSpanLong]
		protected virtual void _(Events.CacheAttached<AMBomCostHistory.variableLaborTime> e) { }

		#endregion

		#region ACTIONS

		/// <inheritdoc cref="bOMArchivedRedirect"/>
		public PXAction<RollupSettings> BOMArchivedRedirect;
		/// <summary>
		/// View Archived Rollups action. Redirect to <see cref="CostRollHistory"/>.
		/// </summary>
		[PXUIField(DisplayName = "View Archived Rollups")]
		[PXButton]
		protected virtual IEnumerable bOMArchivedRedirect(PXAdapter adapter)
		{
			PXRedirectHelper.TryRedirect(CreateInstance<CostRollHistory>(), PXRedirectHelper.WindowMode.New);
			return adapter.Get();
		}

		/// <inheritdoc cref="updateStandardCostRedirect"/>
		public PXAction<RollupSettings> UpdateStandardCostRedirect;
		/// <summary>
		/// Update Standard Cost action. Redirect to <see cref="INUpdateStdCost"/>.
		/// </summary>
		[PXUIField(DisplayName = "Update Standard Costs")]
		[PXButton]
		protected virtual IEnumerable updateStandardCostRedirect(PXAdapter adapter)
		{
			PXRedirectHelper.TryRedirect(CreateInstance<INUpdateStdCost>(), PXRedirectHelper.WindowMode.New);
			return adapter.Get();
		}

		/// <inheritdoc cref="previewStandardCostRedirect"/>
		public PXAction<RollupSettings> PreviewStandardCostRedirect;
		/// <summary>
		/// Preview Standard Cost Changes action. Redirect to report IN617500.
		/// </summary>
		[PXUIField(DisplayName = "Preview Standard Cost Changes")]
		[PXButton]
		protected virtual IEnumerable previewStandardCostRedirect(PXAdapter adapter)
		{
			throw new PXReportRequiredException(new Dictionary<string, string>(), "IN617500", PXBaseRedirectException.WindowMode.New, "Standard Cost Change Preview");
		}

		/// <inheritdoc cref="bOMGenerateCostRollRedirect"/>
		public PXAction<RollupSettings> BOMGenerateCostRollRedirect;
		/// <summary>
		/// Generate Cost Rollups action. Redirect to <see cref="GenerateCostRollupProcess"/>.
		/// </summary>
		[PXUIField(DisplayName = "Generate Cost Rollups")]
		[PXButton]
		protected virtual IEnumerable bOMGenerateCostRollRedirect(PXAdapter adapter)
		{
			PXRedirectHelper.TryRedirect(CreateInstance<GenerateCostRollupProcess>(), PXRedirectHelper.WindowMode.New);
			return adapter.Get();
		}

		/// <inheritdoc cref="Start"/>
        public PXAction<RollupSettings> start;
		/// <summary>
		/// Roll Costs action. Legacy action to support endpoints.
		/// </summary>
        [PXUIField(DisplayName = Messages.RollCosts)]
        [PXProcessButton]
        protected virtual IEnumerable Start(PXAdapter adapter)
        {
			var filter = this.Settings.Current;
			PXLongOperation.StartOperation(this, () => RollCostsRetry(filter));
            return adapter.Get();
        }

		/// <inheritdoc cref="archive"/>
        public PXAction<RollupSettings> Archive;
		/// <summary>
		/// Archive action. Legacy action to support endpoints.
		/// </summary>
        [PXUIField(DisplayName = "Archive")]
        [PXButton]
        protected IEnumerable archive(PXAdapter adapter)
        {
			var filter = PXCache<RollupSettings>.CreateCopy(Settings?.Current);
			filter.ProcessAction = CostRollProcessAction.Archive;
			var bomCosts = GetCurrentSelectedBomCosts();
			PXLongOperation.StartOperation(this, () => Process(bomCosts, filter));
			return adapter.Get();
        }

		/// <inheritdoc cref="UpdPnd"/>
        public PXAction<RollupSettings> updpnd;
		/// <summary>
		/// Update Pending action. Legacy action to support endpoints.
		/// </summary>
        [PXUIField(DisplayName = Messages.UpdatePending)]
        [PXProcessButton]
        protected virtual IEnumerable UpdPnd(PXAdapter adapter)
        {
			var filter = PXCache<RollupSettings>.CreateCopy(Settings?.Current);
			filter.ProcessAction = AMBomSetup.Current.AutoArchiveWhenUpdatePending == true
				? CostRollProcessAction.UpdatePendingCostArchive
				: CostRollProcessAction.UpdatePendingCosts;
			var bomCosts = GetCurrentSelectedBomCosts();
			PXLongOperation.StartOperation(this, () => Process(bomCosts, filter));
            return adapter.Get();
        }

		#endregion

		protected virtual void _(Events.RowSelected<RollupSettings> e)
		{
			var isValidProcess = (e.Row?.ProcessAction ?? CostRollProcessAction.Undefined) != CostRollProcessAction.Undefined;
			BomCostRecs.SetProcessAllEnabled(isValidProcess);
			BomCostRecs.SetProcessEnabled(isValidProcess);

			var processActions = GetProcessActionList();
			if (processActions != null)
			{
				PXStringListAttribute.SetList<RollupSettings.processAction>(e.Cache, e.Row, processActions.Keys.ToArray(), processActions.Values.ToArray());
			}

			PXUIFieldAttribute.SetVisible<RollupSettings.usePending>(Settings.Cache, null, e.Row?.ProcessAction == CostRollProcessAction.UpdateMaterialCosts || IsContractBasedAPI);
		}

		protected virtual void _(Events.RowSelecting<AMBomCost> e)
		{
			if (!IsContractBasedAPI) { return; }
			e.Row.Selected = true; // For backward compatibility with all endpoint versions.
		}

		protected virtual Dictionary<string, string> GetProcessActionList()
		{
			Dictionary<string, string> costRollActions = new CostRollProcessAction.ListAttribute().ValueLabelDic;
			var setup = AMBomSetup.Current;
			if (setup != null)
			{
				if (!setup.AllowArchiveWithoutUpdatePending.GetValueOrDefault() && costRollActions.ContainsKey(CostRollProcessAction.Archive))
				{
					costRollActions.Remove(CostRollProcessAction.Archive);
				}

				if (setup.AutoArchiveWhenUpdatePending.GetValueOrDefault() && costRollActions.ContainsKey(CostRollProcessAction.UpdatePendingCosts))
				{
					costRollActions.Remove(CostRollProcessAction.UpdatePendingCosts);
				}
				else if (costRollActions.ContainsKey(CostRollProcessAction.UpdatePendingCostArchive))
				{
					costRollActions.Remove(CostRollProcessAction.UpdatePendingCostArchive);
				}
			}

			return costRollActions;
		}

		public static void Process(List<AMBomCost> bomCosts, RollupSettings filter)
		{
			var costRollGraph = CreateInstance<BOMCostRoll>();
			costRollGraph.Settings.Current = filter;
			costRollGraph.ProcessAction(bomCosts, filter);
			costRollGraph.Actions.PressSave();
		}

		protected virtual void ProcessAction(List<AMBomCost> bomCosts, RollupSettings filter)
		{
			var action = filter?.ProcessAction ?? CostRollProcessAction.Undefined;
			if (filter?.ProcessAction == CostRollProcessAction.Undefined) { return; }

			switch (action)
			{
				case CostRollProcessAction.UpdatePendingCosts:
					UpdatePending(bomCosts);
					break;

				case CostRollProcessAction.UpdatePendingCostArchive:
					UpdatePending(bomCosts);
					ArchiveBomCostRecords(bomCosts);
					break;

				case CostRollProcessAction.Archive:
					ArchiveBomCostRecords(bomCosts);
					break;

				case CostRollProcessAction.UpdateMaterialCosts:
					UpdateMaterialCosts(bomCosts);
					break;
			}
		}

		/// <summary>
		/// Indicates if the process is running for multi level
		/// </summary>
		public virtual bool IsMultiLevel => Settings?.Current != null && Settings.Current.SnglMlti == RollupSettings.SelectOptSM.Multi;

        /// <summary>
        /// Perform cost roll with retry on PXExceptions
        /// </summary>
        /// <param name="filter"></param>
        public static void RollCostsRetry(RollupSettings filter)
        {
            var retryCnt = 1;
            while (true)
            {
                try
                {
                    RollCosts(filter);
                    break;
                }
				catch (PXOperationCompletedException)
				{
					throw;
				}
                catch (PXException pe)
                {
                    if (retryCnt-- < 0)
                    {
                        throw;
                    }

                    PXTrace.WriteError(pe);
                }
            }
        }

        public static void RollCosts(RollupSettings filter)
        {
            var costRollGraph = CreateInstance<BOMCostRoll>();
            costRollGraph.Settings.Current = filter;
            costRollGraph.RollCosts();
        }

		protected virtual void RollCosts() { RollCosts((List<AMBomItem>)null); }

		public virtual void RollCosts(List<AMBomItem> bomItems)
        {
            var isPersistMode = Settings?.Current?.IsPersistMode == true;
            if (isPersistMode)
            {
                DeleteUserCostRollData();
            }

            this.BomCostRecs.Cache.Clear();
#if DEBUG
			var sw = System.Diagnostics.Stopwatch.StartNew();
#endif
			var multiLevelData = GetMultiLevelData(Settings?.Current);
			var index = 0;
			if (bomItems != null)
			{
				foreach (var bomItem in bomItems)
				{
					var mlData = multiLevelData.Find(bomItem);
					if (mlData == null)
					{
						index++;
						continue;
					}
					mlData.ProcessIndex = index++;
				}
#if DEBUG
				AMDebug.TraceWriteLine("CostRoll - Set ProcessIndex: {0}", PXTraceHelper.CreateTimespanMessage(sw.Elapsed));
#endif
			}

			var processedAll = RollCosts(multiLevelData);
#if DEBUG
			sw.Stop();
			AMDebug.TraceWriteLine("CostRoll - Total Process Time: {0}", PXTraceHelper.CreateTimespanMessage(sw.Elapsed));
#endif
			var warningMsg = string.Empty;

            if (!processedAll || Settings?.Current?.FoundRecursiveBom == true)
            {
                warningMsg = Messages.GetLocal(Messages.InvalidValuesOnOneOrMoreBOMS);
            }

            if(string.IsNullOrWhiteSpace(warningMsg))
            {
                return;
            }

            if (IsImport || IsContractBasedAPI)
            {
                PXTrace.WriteWarning(warningMsg);
                return;
            }

            throw new PXOperationCompletedException(warningMsg);
        }

		protected virtual MultiLevelBomResults GetMultiLevelData(RollupSettings costRollSettings)
		{
			// override in extension
			return null;
		}

		protected virtual (PXSelectBase<INItemSite> cmd, List<object> cmdParams) StandardCostItemWarehouseQueryBase(List<AMBomCost> bomCosts)
		{
			var parms = new List<object>();
			var cmd = new PXSelectJoin<
					INItemSite,
					InnerJoin<AMBomCost,
						On<INItemSite.inventoryID, Equal<AMBomCost.inventoryID>>,
					InnerJoin<InventoryItemBom,
						On<AMBomCost.inventoryID, Equal<InventoryItemBom.inventoryID>>,
					LeftJoin<InventoryItemCurySettings, On<InventoryItemCurySettings.inventoryID, Equal<INItemSite.inventoryID>,
						And<InventoryItemCurySettings.curyID, Equal<Current<AccessInfo.baseCuryID>>>>>>>,
					Where<AMBomCost.userID, Equal<Current<AccessInfo.userID>>,
						And<AMBomCost.curyID, Equal<Current<AccessInfo.baseCuryID>>,
						And<INItemSite.valMethod, Equal<INValMethod.standard>,
						And<Where<InventoryItemBom.aMBOMID, Equal<AMBomCost.bOMID>,
							Or<InventoryItemBom.aMBOMID, IsNull>>>>
							>>>(this);

			if (bomCosts == null || bomCosts.Count == 0) { return (cmd, parms); }

			cmd.WhereAnd<Where<AMBomCost.inventoryID.IsIn<@P.AsInt>>>();
			var items = bomCosts.Select(s => s.InventoryID.GetValueOrDefault()).Distinct().ToArray();
			parms.Add(items);

			return (cmd, parms);
		}

		protected virtual PXResultset<INItemSite> GetStandardCostItemWarehouseResults(List<AMBomCost> bomCosts)
		{
			var cmdResult = StandardCostItemWarehouseQueryBase(bomCosts);
			return (cmdResult.cmdParams == null || cmdResult.cmdParams.Count == 0) ? cmdResult.cmd.Select() : cmdResult.cmd.Select(cmdResult.cmdParams.ToArray()); 
		}

		/// <summary>
		/// Update the pending standard cost for each BOM cost item
		/// </summary>
		protected virtual void UpdatePending(List<AMBomCost> bomCosts)
        {
			if (bomCosts == null || bomCosts.Count == 0) { return; }

			var bomCostHash = bomCosts
				.Select(s => string.Join(":", s.BOMID, s.RevisionID, s.SiteID))
				.ToHashSet();

			foreach (var bomCostsChunk in bomCosts.ChunkBy(500))
			{
				foreach (PXResult<INItemSite, AMBomCost, InventoryItemBom, InventoryItemCurySettings> result in GetStandardCostItemWarehouseResults(bomCostsChunk))
				{
					var bomCost = BomCostRecs.Cache.LocateElse2(PXResult.Unwrap<AMBomCost>(result));
					if (!bomCostHash.Contains(string.Join(":", bomCost.BOMID, bomCost.RevisionID, bomCost.SiteID))) { continue; }

					var inventoryItem = PXResult.Unwrap<InventoryItemBom>(result);
					var itemSite = Caches[typeof(INItemSite)].LocateElse2(PXResult.Unwrap<INItemSite>(result));

					var itemCuryLookup = PXResult.Unwrap<InventoryItemCurySettings>(result) ?? new InventoryItemCurySettings
					{
						CuryID = Accessinfo.BaseCuryID,
						InventoryID = inventoryItem.InventoryID
					};
					var itemCury = ItemCurySettings.Cache.LocateElse2(itemCuryLookup);

					var originalIndex = bomCosts.IndexOf(bomCost);
					try
					{
						UpdatePending(bomCost, itemSite, inventoryItem, itemCury);
						PXProcessing<AMBomCost>.SetInfo(originalIndex, ActionsMessages.RecordProcessed);
					}
					catch (Exception e)
					{
						if (IsContractBasedAPI || IsImport)
						{
							var traceSB = new System.Text.StringBuilder($"[{Common.Cache.GetCacheName(typeof(AMBomCost))}] ");
							traceSB.Append(PXUIFieldAttribute.GetDisplayName<AMBomCost.bOMID>(BomCostRecs.Cache));
							traceSB.Append(": ");
							traceSB.Append(bomCost?.BOMID);
							traceSB.Append(", ");
							traceSB.Append(PXUIFieldAttribute.GetDisplayName<AMBomCost.revisionID>(BomCostRecs.Cache));
							traceSB.Append(": ");
							traceSB.Append(bomCost?.RevisionID);
							traceSB.Append(", ");
							traceSB.Append(PXUIFieldAttribute.GetDisplayName<AMBomCost.inventoryID>(BomCostRecs.Cache));
							traceSB.Append(": ");
							traceSB.Append(inventoryItem?.InventoryCD.TrimIfNotNullEmpty());
							if (PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>())
							{
								traceSB.Append(", ");
								traceSB.Append(PXUIFieldAttribute.GetDisplayName<AMBomCost.curyID>(BomCostRecs.Cache));
								traceSB.Append(": ");
								traceSB.Append(bomCost?.CuryID);
							}
							traceSB.Append(". ");
							traceSB.Append(e.Message);
							PXTrace.WriteError(traceSB.ToString());
							throw; 
						}

						PXProcessing<AMBomCost>.SetError(originalIndex, e);
					}
				}

				if (PXAccess.FeatureInstalled<FeaturesSet.warehouse>())
				{
					UpdateItemSiteStdCostOverrides(bomCostsChunk, bomCostHash);
				}
			}
        }

		protected virtual void UpdatePending(AMBomCost bomCost, INItemSite itemSite, InventoryItemBom inventoryItem, InventoryItemCurySettings itemCury)
		{
			if (bomCost?.InventoryID == null || bomCost.UnitCost.GetValueOrDefault() < 0 || inventoryItem?.InventoryID == null)
			{
				return;
			}

			if (itemCury?.InventoryID == null)
			{
				var itemCuryLookup = new InventoryItemCurySettings
				{
					CuryID = Accessinfo.BaseCuryID,
					InventoryID = inventoryItem.InventoryID
				};

				itemCury = (InventoryItemCurySettings)(ItemCurySettings.Cache.Locate(itemCuryLookup) ?? ItemCurySettings.Insert(itemCuryLookup));
			}

			if (!bomCost.IsDefaultBom.GetValueOrDefault() && ItemCurySettings.Cache.GetStatus(itemCury).IsIn(PXEntryStatus.Inserted, PXEntryStatus.Updated)) { return; }

			if (itemCury == null) { throw new ArgumentNullException(nameof(itemCury)); }

			itemCury.PendingStdCost = bomCost.UnitCost.GetValueOrDefault();
			itemCury.PendingStdCostDate = Accessinfo.BusinessDate;
			ItemCurySettings.Update(itemCury);
#if DEBUG
			INSite inSite = PXSelect<INSite, Where<INSite.siteID, Equal<Required<INSite.siteID>>>>.Select(this, itemSite.SiteID);
			if (inSite != null)
			{
				AMDebug.TraceWriteMethodName($"Updating item {inventoryItem.InventoryCD.TrimIfNotNullEmpty()} at warehouse {inSite.SiteCD.TrimIfNotNullEmpty()} pending cost to {bomCost.UnitCost.GetValueOrDefault()} from BOM {bomCost.BOMID.TrimIfNotNullEmpty()}");
			}
			else
			{
				AMDebug.TraceWriteMethodName("No INSite record found");
			}
#endif
			if (itemSite != null)
			{
				itemSite.PendingStdCost = bomCost.UnitCost.GetValueOrDefault();
				itemSite.PendingStdCostDate = Accessinfo.BusinessDate;
				ItemSiteRecs.Update(itemSite); 
			}

			bomCost.HasPendingProcessed = true;
			BomCostRecs.Update(bomCost);
		}

		/// <summary>
		/// Handle standard cost overrides at the site level using primary bom for the site
		/// </summary>
		protected virtual void UpdateItemSiteStdCostOverrides(List<AMBomCost> bomCosts, HashSet<string> bomCostHash)
        {
			if (bomCosts == null || bomCosts.Count == 0) { return; }

			var inventoryIDs = bomCosts.Select(s => s.InventoryID.GetValueOrDefault()).Distinct().ToArray();
            foreach (PXResult<AMBomCost, INItemSite> result in SelectFrom<AMBomCost>
                .InnerJoin<INItemSite>
                    .On<AMBomCost.inventoryID.IsEqual<INItemSite.inventoryID>
                    .And<AMBomCost.siteID.IsEqual<INItemSite.siteID>>>
				.Where<AMBomCost.userID.IsEqual<AccessInfo.userID.FromCurrent>
					.And<AMBomCost.curyID.IsEqual<AccessInfo.baseCuryID.FromCurrent>
					.And<INItemSite.valMethod.IsEqual<INValMethod.standard>
					.And<INItemSite.stdCostOverride.IsEqual<True>
					.And<Brackets<INItemSiteExt.aMBOMID.IsEqual<AMBomCost.bOMID>
						.Or< INItemSiteExt.aMBOMID.IsNull>>
					.And<AMBomCost.inventoryID.IsIn<@P.AsInt>>>>>>>
                .View.Select(this, new[] { inventoryIDs }))
            {
                var amBomCost = BomCostRecs.Cache.LocateElse2(PXResult.Unwrap<AMBomCost>(result));
				if (!bomCostHash.Contains(string.Join(":", amBomCost.BOMID, amBomCost.RevisionID, amBomCost.SiteID))) { continue; }
				var inItemSite = Caches[typeof(INItemSite)].LocateElse2(PXResult.Unwrap<INItemSite>(result));

                if (amBomCost?.InventoryID == null || amBomCost.UnitCost.GetValueOrDefault() < 0 ||
                    amBomCost.SiteID == null || inItemSite?.InventoryID == null || inItemSite.SiteID == null)
                {
                    continue;
                }

				inItemSite.PendingStdCost = amBomCost.UnitCost.GetValueOrDefault();
				inItemSite.PendingStdCostDate = Accessinfo.BusinessDate;
                ItemSiteRecs.Update(inItemSite);

				if (amBomCost.HasPendingProcessed != true)
				{
					amBomCost.HasPendingProcessed = true;
					BomCostRecs.Update(amBomCost); 
				}
			}
        }

		protected virtual BOMCostResult ProcessCost(AMBomItem bomItem, int level, bool isDefault, InventoryItem inventoryItem, List<INItemSite> itemSites, INItemCost itemCost)
		{
			if (itemSites == null || itemSites.Count == 0) { return null; }

			var multiBOMCostResult = new BOMCostResult();
			foreach (INItemSite itemSite in itemSites)
			{
				multiBOMCostResult.MergeResult(ProcessCost(bomItem, level, isDefault, inventoryItem, itemSite, itemCost));
			}
			return multiBOMCostResult;
		}

        protected virtual BOMCostResult ProcessCost(AMBomItem bomItem, int level, bool isDefault, InventoryItem inventoryItem, INItemSite itemSite, INItemCost itemCost)
        {
            var successful = true;
			var processCostResult = new BOMCostResult();
			if (bomItem?.BOMID == null)
            {
                return processCostResult;
            }

			if(Accessinfo.BaseCuryID == null)
			{
				PXTrace.WriteError(new PXException(ErrorMessages.FieldIsEmpty, nameof(Accessinfo.BaseCuryID)));
			}

			var siteID = itemSite?.SiteID ?? bomItem.SiteID;
            var bomcostrec = new AMBomCost
            {
                InventoryID = bomItem.InventoryID,
                SubItemID = bomItem.SubItemID,
                BOMID = bomItem.BOMID,
                RevisionID = bomItem.RevisionID,
                SiteID = siteID,
                MultiLevelProcess = Settings.Current.SnglMlti == RollupSettings.SelectOptSM.Multi,
                UserID = this.Accessinfo.UserID,
                Level = level,
                // Might have to update later for subitem indication - currently only looks at INItemSite default BOM ID
                IsDefaultBom = isDefault,
				ItemClassID = inventoryItem?.ItemClassID,
				StdCost = itemSite?.StdCost ?? 0m,
				PendingStdCost = itemSite?.PendingStdCost ?? 0m,
				CuryID = Accessinfo.BaseCuryID ?? INSite.PK.Find(this, siteID)?.BaseCuryID,
				ReplenishmentSource = itemSite?.ReplenishmentSource ?? inventoryItem.ReplenishmentSource,
				ValMethod = inventoryItem.ValMethod
            };

			if(inventoryItem == null)
			{
				inventoryItem = InventoryHelper.CacheQueryInventoryItem(InvItemRecs.Cache, bomcostrec.InventoryID);
				bomcostrec.ItemClassID = inventoryItem?.ItemClassID;
			}

			if(itemSite == null)
			{
				itemSite = InventoryHelper.CacheQueryINItemSite(ItemSiteRecs.Cache, bomcostrec.InventoryID, bomcostrec.SiteID);
				bomcostrec.StdCost = itemSite?.StdCost ?? 0m;
				bomcostrec.PendingStdCost = itemSite?.PendingStdCost ?? 0m;
			}

			bomcostrec.LastCost = itemSite?.LastCost ?? itemCost?.LastCost ?? 0m;
			bomcostrec.AvgCost = itemSite?.AvgCost ?? itemCost?.AvgCost ?? 0m;
			bomcostrec.MinCost = itemSite?.MinCost ?? itemCost?.MinCost ?? 0m;
			bomcostrec.MaxCost = itemSite?.MaxCost ?? itemCost?.MaxCost ?? 0m;

            // Set Lot Size based on Filter Settings
            if (Settings.Current.IgnoreMinMaxLotSizeValues == true)
            {
                bomcostrec.LotSize = 1;
            }
            else if(bomcostrec.BOMID == Settings.Current.BOMID && Settings.Current.LotSize.GetValueOrDefault() != 0
                && Settings.Current.IgnoreMinMaxLotSizeValues == false)
            {
                bomcostrec.LotSize = Settings.Current.LotSize.GetValueOrDefault();
            }
            else
            {
                bomcostrec.LotSize = inventoryItem == null ? 
                    InventoryHelper.GetMfgReorderQty(this, bomcostrec.InventoryID, bomcostrec.SiteID) :
                    InventoryHelper.GetMfgReorderQty(this, inventoryItem, itemSite);
            }

            if (bomcostrec.LotSize.GetValueOrDefault() <= 0)
            {
                bomcostrec.LotSize = 1;
            }

            bomcostrec.FLaborCost = 0;
            bomcostrec.VLaborCost = 0;
            var laborCostAndHours = SetLaborCost(ref bomcostrec, Settings.Current?.IncFixed == true);

            bomcostrec.MachCost = GetMachineCost(bomcostrec);

            bomcostrec.ToolCost = GetToolCost(bomcostrec);

            var allMaterial = PXSelectReadonly2<AMBomMatl,
                InnerJoin<InventoryItem, On<AMBomMatl.inventoryID, Equal<InventoryItem.inventoryID>>,
                LeftJoin<INItemSite, On<AMBomMatl.inventoryID, Equal<INItemSite.inventoryID>,
                      And<INItemSite.siteID, Equal<Required<INItemSite.siteID>>>>,
				LeftJoin<AMBomMatlCury,
						On<AMBomMatlCury.bOMID,Equal<AMBomMatl.bOMID>,
						And<AMBomMatlCury.revisionID,Equal<AMBomMatl.revisionID>,
						And<AMBomMatlCury.operationID,Equal<AMBomMatl.operationID>,
						And<AMBomMatlCury.lineID,Equal<AMBomMatl.lineID>,
						And<AMBomMatlCury.curyID,Equal<Current<AccessInfo.baseCuryID>>>>>>>>>>,
                Where<AMBomMatl.bOMID, Equal<Required<AMBomMatl.bOMID>>,
                    And<AMBomMatl.revisionID, Equal<Required<AMBomMatl.revisionID>>
                    >>>.Select(this, bomcostrec.SiteID, bomcostrec.BOMID, bomcostrec.RevisionID);

            //Merge of Regular Material and Subcontract Material (excluding Reference/vendor supplied material)
            OperationCosts matlTotal = new OperationCosts();

			var allMaterialErrors = new System.Text.StringBuilder();
			if (allMaterial.Count > 0)
            {
                var purchase = new List<PXResult<AMBomMatl, InventoryItem, INItemSite>>();
                var manufactured = new List<PXResult<AMBomMatl, InventoryItem, INItemSite>>();
                var subcontract = new List<PXResult<AMBomMatl, InventoryItem, INItemSite>>();
                var refMaterial = new List<PXResult<AMBomMatl, InventoryItem, INItemSite>>();

                foreach (PXResult<AMBomMatl, InventoryItem, INItemSite, AMBomMatlCury> result in allMaterial)
                {
                    var bomMatl = (AMBomMatl) result;
					var matlCury = (AMBomMatlCury) result;
                    if(bomMatl == null || 
                        (bomMatl.EffDate != null && bomMatl.EffDate > Accessinfo.BusinessDate) ||
                        (bomMatl.ExpDate != null && bomMatl.ExpDate <= Accessinfo.BusinessDate))
                    {
                        continue;
                    }    

					bomMatl.SiteID = matlCury?.SiteID ?? bomcostrec.SiteID;

                    // Check for COMP BOMID, if exists, item is Manufactured
                    if (bomMatl.CompBOMID != null)
                    {
                        manufactured.Add(result);
                        continue;
                    }

                    if (bomMatl.MaterialType == AMMaterialType.Subcontract && bomMatl.SubcontractSource != AMSubcontractSource.VendorSupplied)
                    {
                        subcontract.Add(result);
                        continue;
                    }

                    if (bomMatl.MaterialType == AMMaterialType.Subcontract && bomMatl.SubcontractSource == AMSubcontractSource.VendorSupplied)
                    {
                        refMaterial.Add(result);
                        continue;
                    }

                    var replenishmentSource = GetReplenishmentSource((InventoryItem)result, (INItemSite)result);
                    if (replenishmentSource == INReplenishmentSource.Manufactured)
                    {
                        manufactured.Add(result);
                        continue;
                    }

                    purchase.Add(result);
                }

                var purchaseCost = GetMaterialCost(bomcostrec, purchase, IsMultiLevel, out var purchaseMatlMessages);
                var manufacturedCost = GetMaterialCost(bomcostrec, manufactured, IsMultiLevel, out var manufacturedMatlMessages);
                var subcontractCost = GetMaterialCost(bomcostrec, subcontract, IsMultiLevel, out var subContractMatlMessages);
                var refmaterialCost = GetMaterialCost(bomcostrec, refMaterial, IsMultiLevel, out var refMaterialMatlMessages);

                if (purchaseMatlMessages != null)
                {
                    foreach (var matlMessage in purchaseMatlMessages)
                    {
						allMaterialErrors.Append(matlMessage);
                    }
                }

                if (manufacturedMatlMessages != null)
                {
                    foreach (var matlMessage in manufacturedMatlMessages)
                    {
						allMaterialErrors.Append(matlMessage);
                    }
                }

                if (subContractMatlMessages != null)
                {
                    foreach (var matlMessage in subContractMatlMessages)
                    {
						allMaterialErrors.Append(matlMessage);
                    }
                }

                if (refMaterialMatlMessages != null)
                {
                    foreach (var matlMessage in refMaterialMatlMessages)
                    {
						allMaterialErrors.Append(matlMessage);
                    }
                }

                bomcostrec.MatlManufacturedCost = manufacturedCost?.TotalCost ?? 0m;
                bomcostrec.MatlNonManufacturedCost = purchaseCost?.TotalCost ?? 0m;
                bomcostrec.SubcontractMaterialCost = subcontractCost?.TotalCost ?? 0m;
                bomcostrec.ReferenceMaterialCost = refmaterialCost?.TotalCost ?? 0m;

                matlTotal = new OperationCosts(manufacturedCost);
                matlTotal.Add(purchaseCost, true);
                matlTotal.Add(subcontractCost, true);
            }

            bomcostrec.FOvdCost = 0;
            bomcostrec.VOvdCost = 0;
            SetOverheadCosts(ref bomcostrec, Settings.Current.IncFixed.GetValueOrDefault(), matlTotal, laborCostAndHours.Item1, laborCostAndHours.Item2);
			bomcostrec.FOvdCost = UomHelper.PriceCostRound(bomcostrec.FOvdCost ?? 0m);
			bomcostrec.VOvdCost = UomHelper.PriceCostRound(bomcostrec.VOvdCost ?? 0m);

			bomcostrec.TotalCost = UomHelper.PriceCostRound(bomcostrec.FLaborCost.GetValueOrDefault()
                + bomcostrec.VLaborCost.GetValueOrDefault()
                + bomcostrec.MachCost.GetValueOrDefault()
                + bomcostrec.MatlManufacturedCost.GetValueOrDefault()
                + bomcostrec.MatlNonManufacturedCost.GetValueOrDefault()
                + bomcostrec.FOvdCost.GetValueOrDefault()
                + bomcostrec.VOvdCost.GetValueOrDefault()
                + bomcostrec.ToolCost.GetValueOrDefault()
                + bomcostrec.OutsideCost.GetValueOrDefault()
                + bomcostrec.DirectCost.GetValueOrDefault()
                + bomcostrec.SubcontractMaterialCost.GetValueOrDefault()
				+ bomcostrec.ReferenceMaterialCost.GetValueOrDefault()
				);

            bomcostrec.UnitCost = UomHelper.PriceCostRound(bomcostrec.TotalCost.GetValueOrDefault() / bomcostrec.LotSize.GetValueOrDefault());

			if (allMaterialErrors.Length > 0)
			{
				successful = false;
				PXTrace.WriteWarning(allMaterialErrors.ToString());
				processCostResult.WarningMessages.Add(allMaterialErrors.ToString());
			}

			try
            {
                BomCostRecs.Insert(bomcostrec);
				processCostResult.IsSuccess = successful;
			}
            catch (Exception e)
            {
                if (e is PXOuterException)
                {
                    PXTraceHelper.PxTraceOuterException((PXOuterException)e, PXTraceHelper.ErrorLevel.Error);
                }

                InventoryItem item = PXSelect<InventoryItem, Where<InventoryItem.inventoryID, Equal<Required<InventoryItem.inventoryID>>>>
                        .Select(this, bomcostrec.InventoryID);

                if (item == null)
                {
					var invalidItem = Messages.GetLocal(Messages.InvalidInventoryIDOnBOM, bomItem.BOMID);
                    PXTrace.WriteInformation(invalidItem);
					processCostResult.WarningMessages.Add(invalidItem);
                }
                else
                {
					processCostResult.ErrorMessages.Add(Messages.GetLocal(Messages.UnableToSaveRecordForInventoryID, Messages.GetLocal(Messages.BOMCost), item.InventoryCD.Trim(), e.Message));
                 //   throw new PXException(Messages.GetLocal(Messages.UnableToSaveRecordForInventoryID), Messages.GetLocal(Messages.BOMCost), item.InventoryCD.Trim(), e.Message);
                }
            }

            return processCostResult;
        }

		protected virtual string GetReplenishmentSource(InventoryItem item, int? siteID)
		{
			return GetReplenishmentSource(item, INItemSite.PK.Find(this, item?.InventoryID, siteID));
		}

		protected virtual string GetReplenishmentSource(InventoryItem invItem, INItemSite inItemSite)
		{
			// Override in multi level extension
			return null;
		}

        /// <summary>
        /// Calculate the total tool cost for a BOM
        /// </summary>
        protected virtual decimal? GetToolCost(AMBomCost amBomCost)
        {
            var vartool = 0m;
            foreach (AMBomTool bomToolRec in PXSelect<
                AMBomTool,
                Where<AMBomTool.bOMID, Equal<Required<AMBomTool.bOMID>>,
                    And<AMBomTool.revisionID, Equal<Required<AMBomTool.revisionID>>>>>
                .Select(this, amBomCost.BOMID, amBomCost.RevisionID))
            {
				var toolCury = AMBomToolCury.PK.Find(this, bomToolRec.BOMID, bomToolRec.RevisionID, bomToolRec.OperationID, bomToolRec.LineID, Accessinfo.BaseCuryID);
                vartool += (toolCury?.UnitCost ?? 0) * bomToolRec.QtyReq.GetValueOrDefault() * amBomCost.LotSize.GetValueOrDefault();
            }
            return UomHelper.PriceCostRound(vartool);
        }

        /// <summary>
        /// Update the current BOM Cost row with the correct calculated overhead costs
        /// </summary>
        /// <param name="currentAMBomCost">BOM Cost row being updated</param>
        /// <param name="includeFixValues">Should the fixed overheads be included</param>
        /// <param name="operationMatlCosts">previously calculated material costs</param>
        /// <param name="operationLaborCosts">previously calculated labor costs</param>
        /// <param name="operationLaborHours">previously calculated labor hours</param>
        protected virtual void SetOverheadCosts(ref AMBomCost currentAMBomCost, bool includeFixValues,
            OperationCosts operationMatlCosts, OperationCosts operationLaborCosts, OperationCosts operationLaborHours)
        {
            SetWorkCenterOverheadCosts(ref currentAMBomCost, includeFixValues,
                operationMatlCosts, operationLaborCosts, operationLaborHours);

            SetBomOverheadCosts(ref currentAMBomCost, includeFixValues,
                operationMatlCosts, operationLaborCosts, operationLaborHours);
        }

        /// <summary>
        /// Update the current BOM Cost row with the correct calculated BOM Only overhead costs
        /// </summary>
        /// <param name="currentAMBomCost">BOM Cost row being updated</param>
        /// <param name="includeFixValues">Should the fixed overheads be included</param>
        /// <param name="operationMatlCosts">previously calculated material costs</param>
        /// <param name="operationLaborCosts">previously calculated labor costs</param>
        /// <param name="operationLaborHours">previously calculated labor hours</param>
        protected virtual void SetBomOverheadCosts(ref AMBomCost currentAMBomCost, bool includeFixValues,
            OperationCosts operationMatlCosts, OperationCosts operationLaborCosts, OperationCosts operationLaborHours)
        {
            foreach (PXResult<AMBomOper, AMBomOvhd, AMOverhead, AMOverheadCurySettings> result in PXSelectJoin<
                AMBomOper,
                InnerJoin<AMBomOvhd,
                    On<AMBomOper.bOMID, Equal<AMBomOvhd.bOMID>,
                    And<AMBomOper.revisionID, Equal<AMBomOvhd.revisionID>,
                    And<AMBomOper.operationID, Equal<AMBomOvhd.operationID>>>>,
                InnerJoin<AMOverhead,
                    On<AMBomOvhd.ovhdID, Equal<AMOverhead.ovhdID>>,
				InnerJoin<AMOverheadCurySettings,
					On<AMOverheadCurySettings.ovhdID, Equal<AMOverhead.ovhdID>,
						And<AMOverheadCurySettings.curyID, Equal<Current<AccessInfo.baseCuryID>>>>>>>,
                Where<AMBomOper.bOMID, Equal<Required<AMBomOper.bOMID>>,
                    And<AMBomOper.revisionID, Equal<Required<AMBomOper.revisionID>>>>>
                .Select(this, currentAMBomCost.BOMID, currentAMBomCost.RevisionID))
            {
                var amBomOper = (AMBomOper)result;
                var amBomOvhd = (AMBomOvhd)result;
                var amOverhead = (AMOverhead)result;
				var amOverheadCury = (AMOverheadCurySettings)result;

                if (string.IsNullOrEmpty(amBomOper?.BOMID)
                   || string.IsNullOrWhiteSpace(amBomOvhd?.OvhdID)
                   || string.IsNullOrWhiteSpace(amOverhead?.OvhdID))
                {
                    continue;
                }

                var overheadCost = CalculateOverheadCost(amOverhead, amBomOvhd, amBomOper, currentAMBomCost.LotSize.GetValueOrDefault(),
                    operationMatlCosts, operationLaborCosts, operationLaborHours, amOverheadCury);

                SetBomCostOverheadValues(ref currentAMBomCost, amOverhead, overheadCost, includeFixValues);
            }
        }

        /// <summary>
        /// Sets the correct overhead field of the BOM Cost row
        /// </summary>
        /// <param name="currentAMBomCost">BOM Cost row being updated</param>
        /// <param name="amOverhead">Overhead master row</param>
        /// <param name="overheadCost">calculated overhead cost</param>
        /// <param name="includeFixValues">Should the fixed overheads be included</param>
        protected virtual void SetBomCostOverheadValues(ref AMBomCost currentAMBomCost, AMOverhead amOverhead, decimal overheadCost, bool includeFixValues)
        {
            if (amOverhead.OvhdType == OverheadType.FixedType)
            {
                currentAMBomCost.FOvdCost += includeFixValues ? overheadCost : 0;
                return;
            }

            currentAMBomCost.VOvdCost += overheadCost;
        }

        /// <summary>
        /// Update the current BOM Cost row with the correct calculated Operation Work Center Only overhead costs
        /// </summary>
        /// <param name="currentAMBomCost">BOM Cost row being updated</param>
        /// <param name="includeFixValues">Should the fixed overheads be included</param>
        /// <param name="operationMatlCosts">previously calculated material costs</param>
        /// <param name="operationLaborCosts">previously calculated labor costs</param>
        /// <param name="operationLaborHours">previously calculated labor hours</param>
        protected virtual void SetWorkCenterOverheadCosts(ref AMBomCost currentAMBomCost, bool includeFixValues,
            OperationCosts operationMatlCosts, OperationCosts operationLaborCosts, OperationCosts operationLaborHours)
        {
            foreach (PXResult<AMBomOper, AMWC, AMWCOvhd, AMOverhead, AMOverheadCurySettings> result in PXSelectJoin<
                AMBomOper,
                InnerJoin<AMWC,
                    On<AMBomOper.wcID, Equal<AMWC.wcID>>,
                InnerJoin<AMWCOvhd,
                    On<AMWC.wcID, Equal<AMWCOvhd.wcID>>,
                InnerJoin<AMOverhead,
                    On<AMWCOvhd.ovhdID, Equal<AMOverhead.ovhdID>>,
				LeftJoin<AMOverheadCurySettings, On<AMOverheadCurySettings.ovhdID, Equal<AMOverhead.ovhdID>,
					And<AMOverheadCurySettings.curyID, Equal<Current<AccessInfo.baseCuryID>>>>>>>>,
                Where<AMBomOper.bOMID, Equal<Required<AMBomOper.bOMID>>,
                    And<AMBomOper.revisionID, Equal<Required<AMBomOper.revisionID>>>>>
                .Select(this, currentAMBomCost.BOMID, currentAMBomCost.RevisionID))
            {
                var amBomOper = (AMBomOper)result;
                var amWCOvhd = (AMWCOvhd)result;
                var amOverhead = (AMOverhead)result;
				var ovhdCury = (AMOverheadCurySettings)result;

                if (string.IsNullOrEmpty(amBomOper?.BOMID)
                   || string.IsNullOrWhiteSpace(amWCOvhd?.OvhdID)
                   || string.IsNullOrWhiteSpace(amOverhead?.OvhdID))
                {
                    continue;
                }

                var overheadCost = CalculateOverheadCost(amOverhead, amWCOvhd, amBomOper, currentAMBomCost.LotSize.GetValueOrDefault(),
                    operationMatlCosts, operationLaborCosts, operationLaborHours, ovhdCury);

                SetBomCostOverheadValues(ref currentAMBomCost, amOverhead, overheadCost, includeFixValues);
            }
        }

        /// <summary>
        /// Calculate the overhead costs based on a work center overhead row
        /// </summary>
        /// <returns>Calculated overhead cost</returns>
        protected virtual decimal CalculateOverheadCost(AMOverhead amOverhead, AMWCOvhd amWCOvhd, AMBomOper amBomOper, decimal quantity,
            OperationCosts operationMatlCosts, OperationCosts operationLaborCosts, OperationCosts operationLaborHours, AMOverheadCurySettings ovhdCury)
        {
            var baseOverheadCost = amWCOvhd.OFactor.GetValueOrDefault() * ovhdCury?.CostRate ?? 0;
            return CalculateOverheadCost(baseOverheadCost, amOverhead.OvhdType, quantity,
                operationLaborHours?.OperationCost(amBomOper.OperationID) ?? 0,
                operationLaborCosts?.OperationCost(amBomOper.OperationID) ?? 0,
                operationMatlCosts?.OperationCost(amBomOper.OperationID) ?? 0,
                amBomOper.GetMachineUnitsPerHour() == 0m ? 0m : quantity / amBomOper.GetMachineUnitsPerHour());
        }

        /// <summary>
        /// Calculate the overhead costs based on a BOM overhead row
        /// </summary>
        /// <returns>Calculated overhead cost</returns>
        protected virtual decimal CalculateOverheadCost(AMOverhead amOverhead, AMBomOvhd amBomOvhd, AMBomOper amBomOper, decimal quantity,
            OperationCosts operationMatlCosts, OperationCosts operationLaborCosts, OperationCosts operationLaborHours, AMOverheadCurySettings ovhdCury)
        {
            var baseOverheadCost = amBomOvhd.OFactor.GetValueOrDefault() * ovhdCury?.CostRate ?? 0;
            return CalculateOverheadCost(baseOverheadCost, amOverhead.OvhdType, quantity,
                operationLaborHours?.OperationCost(amBomOper.OperationID) ?? 0,
                operationLaborCosts?.OperationCost(amBomOper.OperationID) ?? 0,
                operationMatlCosts?.OperationCost(amBomOper.OperationID) ?? 0,
                amBomOper.GetMachineUnitsPerHour() == 0m ? 0m : quantity / amBomOper.GetMachineUnitsPerHour());
        }

        /// <summary>
        /// Calculate the overhead costs based on type and correct variables
        /// </summary>
        /// <returns>Calculated overhead cost</returns>
        protected virtual decimal CalculateOverheadCost(decimal baseOverheadCost, string overheadType,
            decimal quantity, decimal laborHours, decimal laborCosts, decimal materialCosts, decimal machineHours)
        {
            switch (overheadType)
            {
                case OverheadType.VarQtyTot:
                case OverheadType.VarQtyComp:
                    return baseOverheadCost * quantity;

                case OverheadType.VarLaborHrs:
                    return baseOverheadCost * laborHours;

                case OverheadType.VarLaborCost:
                    return baseOverheadCost * laborCosts;

                case OverheadType.VarMatlCost:
                    return baseOverheadCost * materialCosts;

                case OverheadType.VarMachHrs:
                    return baseOverheadCost * machineHours;

                case OverheadType.FixedType:
                    return baseOverheadCost;
            }

            return 0;
        }

        /// <summary>
        /// Update the BOM Material unit cost into the cache
        /// </summary>
        /// <param name="amBomMatl">BOM Material Row</param>
        /// <param name="unitCost">Unit cost to use in the update process</param>
        protected virtual void UpdateMaterialUnitCost(AMBomMatl amBomMatl, decimal? unitCost)
        {
            if (amBomMatl == null || unitCost == null)
            {
                return;
            }

			var baseCuryID = Accessinfo.BaseCuryID?? INSite.PK.Find(this, amBomMatl.SiteID)?.BaseCuryID;
			if(Accessinfo.BaseCuryID == null)
			{
				PXTrace.WriteError(new PXException(ErrorMessages.FieldIsEmpty, nameof(Accessinfo.BaseCuryID)));
			}

			if(!PXDatabase.Update<AMBOMCurySettings>(
				new PXDataFieldRestrict<AMBOMCurySettings.bOMID>(PXDbType.NVarChar, 15, amBomMatl.BOMID),
				new PXDataFieldRestrict<AMBOMCurySettings.revisionID>(PXDbType.NVarChar, 10, amBomMatl.RevisionID),
				new PXDataFieldRestrict<AMBOMCurySettings.operationID>(PXDbType.Int, amBomMatl.OperationID),
				new PXDataFieldRestrict<AMBOMCurySettings.lineID>(PXDbType.Int, amBomMatl.LineID),
				new PXDataFieldRestrict<AMBOMCurySettings.lineType>(PXDbType.NChar, 1, BOMCurySettingsLineType.Material),
				new PXDataFieldRestrict<AMBOMCurySettings.curyID>(PXDbType.NVarChar, 10, baseCuryID),
				new PXDataFieldAssign<AMBOMCurySettings.unitCost>(PXDbType.Decimal, unitCost.GetValueOrDefault()),
				new PXDataFieldAssign<AMBOMCurySettings.lastModifiedDateTime>(PXDbType.DateTime, Common.Dates.UtcNow),
				new PXDataFieldAssign<AMBOMCurySettings.lastModifiedByScreenID>(PXDbType.Char, 8, Accessinfo?.ScreenID.Replace(".", "")),
				new PXDataFieldAssign<AMBOMCurySettings.lastModifiedByID>(PXDbType.UniqueIdentifier, Accessinfo?.UserID)
				))
			{
				PXDatabase.Insert<AMBOMCurySettings>(
					new PXDataFieldAssign<AMBOMCurySettings.bOMID>(PXDbType.NVarChar, 15, amBomMatl.BOMID),
					new PXDataFieldAssign<AMBOMCurySettings.revisionID>(PXDbType.NVarChar, 10, amBomMatl.RevisionID),
					new PXDataFieldAssign<AMBOMCurySettings.operationID>(PXDbType.Int, amBomMatl.OperationID),
					new PXDataFieldAssign<AMBOMCurySettings.lineID>(PXDbType.Int, amBomMatl.LineID),
					new PXDataFieldAssign<AMBOMCurySettings.lineType>(PXDbType.NChar, 1, BOMCurySettingsLineType.Material),
					new PXDataFieldAssign<AMBOMCurySettings.curyID>(PXDbType.NVarChar, 10, baseCuryID),
					new PXDataFieldAssign<AMBOMCurySettings.unitCost>(PXDbType.Decimal, unitCost.GetValueOrDefault()),
					new PXDataFieldAssign<AMBOMCurySettings.createdDateTime>(PXDbType.DateTime, Common.Dates.UtcNow),
					new PXDataFieldAssign<AMBOMCurySettings.createdByScreenID>(PXDbType.Char, 8, Accessinfo?.ScreenID.Replace(".", "")),
					new PXDataFieldAssign<AMBOMCurySettings.createdByID>(PXDbType.UniqueIdentifier, Accessinfo?.UserID),
					new PXDataFieldAssign<AMBOMCurySettings.lastModifiedDateTime>(PXDbType.DateTime, Common.Dates.UtcNow),
					new PXDataFieldAssign<AMBOMCurySettings.lastModifiedByScreenID>(PXDbType.Char, 8, Accessinfo?.ScreenID.Replace(".", "")),
					new PXDataFieldAssign<AMBOMCurySettings.lastModifiedByID>(PXDbType.UniqueIdentifier, Accessinfo?.UserID)
					);
			}

            PXDatabase.Update<AMBomMatl>(                
                new PXDataFieldAssign<AMBomMatl.lastModifiedDateTime>(PXDbType.DateTime, Common.Dates.UtcNow),
                new PXDataFieldAssign<AMBomMatl.lastModifiedByScreenID>(PXDbType.Char, 8, Accessinfo?.ScreenID.Replace(".", "")),
                new PXDataFieldAssign<AMBomMatl.lastModifiedByID>(PXDbType.UniqueIdentifier, Accessinfo?.UserID),
                new PXDataFieldRestrict<AMBomMatl.bOMID>(PXDbType.NVarChar, 15, amBomMatl.BOMID),
                new PXDataFieldRestrict<AMBomMatl.revisionID>(PXDbType.NVarChar, 10, amBomMatl.RevisionID),
                new PXDataFieldRestrict<AMBomMatl.operationID>(PXDbType.Int, amBomMatl.OperationID),
                new PXDataFieldRestrict<AMBomMatl.lineID>(PXDbType.Int, amBomMatl.LineID));
        }

        /// <summary>
        /// Get the total BOM/Operations material cost
        /// </summary>
        protected virtual OperationCosts GetMaterialCost(AMBomCost currentAMBomCost, IEnumerable<PXResult<AMBomMatl, InventoryItem, INItemSite>> material, bool isMultLevel, out List<string> materialMessage)
        {
            materialMessage = new List<string>();

            if (currentAMBomCost == null || string.IsNullOrWhiteSpace(currentAMBomCost.BOMID) || material == null)
            {
                return null;
            }

            var operationMaterialCosts = new OperationCosts();
            foreach(var result in material)
            {
				var matlRec = result.GetItem<AMBomMatl>();
				var inventoryItem = result.GetItem<InventoryItem>();
				var itemSite = result.GetItem<INItemSite>();

                if (matlRec?.BOMID == null || inventoryItem?.InventoryCD == null)
                {
                    continue;
                }

                decimal? unitcost = null;
                if (isMultLevel)
                {
					var replenishmentSource = GetReplenishmentSource(inventoryItem, itemSite);
					if (replenishmentSource == INReplenishmentSource.Manufactured)
					{
						AMBomItem bomItem = null;
						if (itemSite?.SiteID == matlRec.SiteID)
						{
							bomItem = PrimaryBomIDManager.GetNotArchivedRevisionBomItem(this,
							new PrimaryBomIDManager(this)?.GetPrimaryAllLevels(inventoryItem, itemSite, matlRec.SubItemID));
						}
						else
						{
							bomItem = PrimaryBomIDManager.GetNotArchivedRevisionBomItem(this,
							new PrimaryBomIDManager(this)?.GetPrimaryAllLevels(inventoryItem.InventoryID, matlRec.SiteID, matlRec.SubItemID));
						}
						unitcost = GetCurrentBomCost(bomItem?.BOMID, bomItem?.RevisionID, matlRec.SiteID ?? bomItem?.SiteID);
					}
#if DEBUG
                    if (unitcost != null)
                    {
                        AMDebug.TraceWriteMethodName($"Item {inventoryItem.InventoryCD} ({matlRec.InventoryID}) on BOM {currentAMBomCost.BOMID}-{currentAMBomCost.RevisionID} using bom cost value of {unitcost}");
                    }
#endif
                }

                if (unitcost == null)
                {
                    unitcost = GetUnitCost(inventoryItem, itemSite, matlRec.SiteID);
#if DEBUG
                    AMDebug.TraceWriteMethodName($"Item {inventoryItem.InventoryCD} ({matlRec.InventoryID}) on BOM {currentAMBomCost.BOMID}-{currentAMBomCost.RevisionID} using inventory cost value of {unitcost}");
#endif
                }

                var inUnit = (INUnit) PXSelectorAttribute.Select<AMBomMatl.uOM>(this.Caches<AMBomMatl>(), matlRec) ??
                             (INUnit) PXSelect<INUnit,
                                Where<INUnit.inventoryID, Equal<Required<INUnit.inventoryID>>,
                                   And<INUnit.fromUnit, Equal<Required<INUnit.fromUnit>>>
                                >>.Select(this, matlRec.InventoryID, matlRec.UOM);

                if (inUnit == null)
                {
                    materialMessage.Add(Messages.GetLocal(Messages.InvalidUOMForMaterialonBOM, matlRec.UOM.TrimIfNotNullEmpty(), inventoryItem.InventoryCD, matlRec.BOMID, matlRec.RevisionID));
                    continue;
                }

                if (UomHelper.TryConvertToBaseCost<AMBomMatl.inventoryID>(this.Caches[typeof(AMBomMatl)], matlRec, matlRec.UOM, unitcost.GetValueOrDefault(), out var matlUnitCost))
                {
                    unitcost = matlUnitCost.GetValueOrDefault();
                }

                var itemExt = inventoryItem.GetExtension<InventoryItemExt>();

                var totalQtyRequired = matlRec.QtyReq.GetValueOrDefault() *
                        (1 + (Settings.Current.IncMatScrp.GetValueOrDefault() ? matlRec.ScrapFactor.GetValueOrDefault() : 0m)) *
                        (matlRec.BatchSize.GetValueOrDefault() == 0m ? 1m :
                        currentAMBomCost.LotSize.GetValueOrDefault() / matlRec.BatchSize.GetValueOrDefault());

                totalQtyRequired = itemExt.AMQtyRoundUp == false ? totalQtyRequired : Math.Ceiling(totalQtyRequired);

                var matlCost = totalQtyRequired * unitcost.GetValueOrDefault();

                operationMaterialCosts.Add(matlRec.OperationID, matlCost, true);

                if (Settings.Current.UpdateMaterial.GetValueOrDefault())
                {
                    UpdateMaterialUnitCost(matlRec, unitcost);
                }
            }

            return operationMaterialCosts;
        }

        /// <summary>
        /// Get the current BOM unitcost calculated in the <see cref="AMBomCost"/> table/cache
        /// </summary>
        protected virtual decimal? GetCurrentBomCost(string bomId, string revisionId, int? siteID)
        {
            if (string.IsNullOrWhiteSpace(bomId) || string.IsNullOrWhiteSpace(revisionId))
            {
                return null;
            }

            var foundAMBomCost = BomCostRecs.Locate(new AMBomCost
            {
                BOMID = bomId,
                RevisionID = revisionId,
                UserID = Accessinfo.UserID,
                CuryID = Accessinfo.BaseCuryID,
				SiteID = siteID
            }) ?? PXSelect<
                    AMBomCost,
                    Where<AMBomCost.bOMID, Equal<Required<AMBomCost.bOMID>>,
                        And<AMBomCost.revisionID, Equal<Required<AMBomCost.revisionID>>,
                            And<AMBomCost.userID, Equal<Current<AccessInfo.userID>>,
                                And<AMBomCost.curyID, Equal<Current<AccessInfo.baseCuryID>>,
									And<AMBomCost.siteID, Equal<Required<AMBomCost.siteID>>>>>>>>
                .Select(this, bomId, revisionId, siteID);

            return foundAMBomCost?.UnitCost;
        }

        /// <summary>
        /// Get total BOM Machine cost
        /// </summary>
        /// <param name="amBomCost">BOM Cost row being processed</param>
        /// <returns></returns>
        protected virtual decimal? GetMachineCost(AMBomCost amBomCost)
        {
            var varmach = 0m;

            decimal machineMinutes = 0;

            foreach (AMBomOper operrec in this.Caches[typeof(AMBomOper)].Cached.RowCast<AMBomOper>()
                .Where(r => r.BOMID == amBomCost.BOMID && r.RevisionID == amBomCost.RevisionID))
            {
                if (operrec.MachineUnitTime.GetValueOrDefault() <= 0 || operrec.MachineUnits.GetValueOrDefault() <= 0)
                {
                    continue;
                }

                machineMinutes += operrec.MachineUnitTime.GetValueOrDefault() / operrec.MachineUnits.GetValueOrDefault();
				//TODO: remove the subquery and make this a single query

				foreach (PXResult<AMWCMach, AMMach, AMMachCurySettings, AMWCMachCury> result in PXSelectJoin<AMWCMach,
					InnerJoin<AMMach, On<AMWCMach.machID, Equal<AMMach.machID>>,
						LeftJoin<AMMachCurySettings, On<AMMachCurySettings.machID, Equal<AMMach.machID>,
							And<AMMachCurySettings.curyID, Equal<Current<AccessInfo.baseCuryID>>>>,
						LeftJoin<AMWCMachCury, On<AMWCMachCury.wcID, Equal<AMWCMach.wcID>,
							And<AMWCMachCury.detailID, Equal<AMWCMach.machID>,
							And<AMWCMachCury.curyID, Equal<Current<AccessInfo.baseCuryID>>>>>>>>,
					Where<AMWCMach.wcID, Equal<Required<AMWCMach.wcID>>>
				>.Select(this, operrec.WcID))
				{
                    var wcMachine = (AMWCMach)result;
                    var machine = (AMMach)result;
					var machCury = (AMMachCurySettings)result;
					var wcMachCury = (AMWCMachCury)result;

					if (string.IsNullOrWhiteSpace(wcMachine?.MachID)
                        || string.IsNullOrWhiteSpace(machine?.MachID)
                        || !machine.ActiveFlg.GetValueOrDefault())
                    {
                        continue;
                    }

					decimal? standardCost = machCury?.StdCost ?? 0;
                    if (wcMachine.MachineOverride.GetValueOrDefault())
                    {						
						standardCost = wcMachCury?.StdCost ?? 0;
                    }

                    varmach += operrec.GetMachineUnitsPerHour() == 0m ? 0m
                        : standardCost.GetValueOrDefault() * amBomCost.LotSize.GetValueOrDefault() / operrec.GetMachineUnitsPerHour();
                }
            }

            // Set the machine Time Rounded to nearest Minute
            amBomCost.MachineTime = machineMinutes.ToCeilingInt();

            return UomHelper.PriceCostRound(varmach);
        }

        /// <summary>
        /// Converts the bom operation record into the total labor hours
        /// </summary>
        /// <param name="amBomOper"></param>
        /// <param name="includeSetupTime">Include the setup hours in the total</param>
        /// <returns>Total operation labor hours</returns>
        protected static decimal? GetLaborHours(AMBomOper amBomOper, bool includeSetupTime = true)
        {
            if (amBomOper == null
                || string.IsNullOrWhiteSpace(amBomOper.BOMID)
                || amBomOper.OperationID == null)
            {
                return null;
            }

            decimal? operSetupHrsPerPc = 0;
            decimal? operRunHrsPerPc = 0;

            operSetupHrsPerPc = amBomOper.SetupTime.ToHours();

            operRunHrsPerPc = amBomOper.GetRunUnitsPerHour() == 0m ? 0m : 1 / amBomOper.GetRunUnitsPerHour();

            if (includeSetupTime)
            {
                return operSetupHrsPerPc.GetValueOrDefault() + operRunHrsPerPc.GetValueOrDefault();
            }

            return operRunHrsPerPc.GetValueOrDefault();
        }

        /// <summary>
        /// Get the total labor cost and hours while updating the current ambomcost record with the correct labor values.
        /// </summary>
        /// <param name="currentAmBomCost">Current AMBomCost record that will be updated</param>
        /// <param name="includeFixValues">Indicates if fixed labor should be included in the calculations</param>
        /// <returns>Operation Labor Costs (Item1) and Operation Labor Hours (Item2)</returns>
        protected virtual Tuple<OperationCosts, OperationCosts> SetLaborCost(ref AMBomCost currentAmBomCost, bool includeFixValues)
        {
            var operationLaborCosts = new OperationCosts();
            var operationLaborHours = new OperationCosts();

            decimal fixedMinutes = 0;
            decimal variableMinutes = 0;

            foreach (PXResult<AMBomOper> result in PXSelect<
                AMBomOper,               
                Where<AMBomOper.bOMID, Equal<Required<AMBomOper.bOMID>>,
                    And<AMBomOper.revisionID, Equal<Required<AMBomOper.revisionID>>
                >>>.Select(this, currentAmBomCost.BOMID, currentAmBomCost.RevisionID))
            {
                var amBomOper = (AMBomOper)result;

                if (amBomOper?.OperationID == null
                    || string.IsNullOrWhiteSpace(amBomOper?.WcID))
                {
                    continue;
                }

                // Cache oper record for use later in other cost lookups
                Common.Cache.AddRowToCache(this, amBomOper);

                var laborHours = includeFixValues && amBomOper.SetupTime.GetValueOrDefault() > 0 ? amBomOper.SetupTime.ToHours() : 0;
                var wcStdCost = ShiftDiffType.GetShiftDifferentialCost(this, amBomOper.WcID);
                var laborCosts = includeFixValues && amBomOper.SetupTime.GetValueOrDefault() > 0 ? amBomOper.SetupTime.ToHours() * wcStdCost : 0;

                currentAmBomCost.FLaborCost += laborCosts;
                fixedMinutes += laborHours.GetValueOrDefault() * 60m;

                var varLaborHours = GetLaborHours(amBomOper, false) * currentAmBomCost.LotSize.GetValueOrDefault();
                variableMinutes += varLaborHours.GetValueOrDefault() * 60m;
                currentAmBomCost.VLaborCost += varLaborHours.GetValueOrDefault() * wcStdCost;

                laborCosts += varLaborHours.GetValueOrDefault() * wcStdCost;

                laborHours += varLaborHours.GetValueOrDefault();

                operationLaborHours.Add(amBomOper.OperationID, laborHours.GetValueOrDefault());
                operationLaborCosts.Add(amBomOper.OperationID, laborCosts.GetValueOrDefault());
            }

            // Set the Fixed and Variable Labor Time Rounded to nearest Minute
            currentAmBomCost.FixedLaborTime = fixedMinutes.ToCeilingInt();
            currentAmBomCost.VariableLaborTime = variableMinutes.ToCeilingInt();

            return new Tuple<OperationCosts, OperationCosts>(operationLaborCosts, operationLaborHours);
        }

        public static void UpdatePlannedMaterialCosts(PXGraph graph, AMProdItem amproditem)
        {
            if (amproditem == null || graph == null)
            {
                return;
            }

            var costRollGraph = PXGraph.CreateInstance<BOMCostRoll>();
            foreach (PXResult<AMProdMatl, InventoryItem> result in PXSelectJoin<AMProdMatl,
                InnerJoin<InventoryItem, On<AMProdMatl.inventoryID, Equal<InventoryItem.inventoryID>>>,
                    Where<AMProdMatl.orderType, Equal<Required<AMProdMatl.orderType>>,
                    And<AMProdMatl.prodOrdID, Equal<Required<AMProdMatl.prodOrdID>>>
                        >>.Select(graph, amproditem.OrderType, amproditem.ProdOrdID))
            {
                UpdatePlannedMaterialCost(graph, costRollGraph, amproditem, graph.Caches[typeof(AMProdMatl)].LocateElse((AMProdMatl)result), result);
            }
        }

        public static void UpdatePlannedMaterialCost(PXGraph callingGraph, BOMCostRoll costRollGraph, AMProdItem amproditem, AMProdMatl amProdMatl, InventoryItem inventoryItem)
        {
            if (callingGraph == null)
            {
                throw new PXArgumentException(nameof(callingGraph));
            }

            if (costRollGraph == null)
            {
                throw new PXArgumentException(nameof(costRollGraph));
            }

            if (amproditem == null || string.IsNullOrWhiteSpace(amproditem.ProdOrdID)
                                   || amProdMatl == null || string.IsNullOrWhiteSpace(amProdMatl.ProdOrdID) ||
                                   inventoryItem?.InventoryID == null)
            {
                return;
            }

            costRollGraph.Clear();
            costRollGraph.IsImport = true;
            if (costRollGraph?.Settings?.Current == null)
            {
                costRollGraph.Settings.Current = new RollupSettings();
            }
            costRollGraph.Settings.Current.IsPersistMode = false;
            costRollGraph.Settings.Current.ApplyPend = false;
            costRollGraph.Settings.Current.IncFixed = true;
            costRollGraph.Settings.Current.IncMatScrp = true;
            costRollGraph.Settings.Current.UpdateMaterial = false;
            costRollGraph.Settings.Current.SnglMlti = RollupSettings.SelectOptSM.Multi;

            int? siteID = amProdMatl.SiteID ?? amproditem.SiteID;

            //for production we do not want to roll standard cost items. Standard cost is standard cost.
            if (inventoryItem.ValMethod != INValMethod.Standard
                && costRollGraph.GetReplenishmentSource(inventoryItem, siteID) == INReplenishmentSource.Manufactured)
            {
                var totalQtyRequired = amProdMatl.TotalQtyRequired.GetValueOrDefault();
                if (totalQtyRequired <= 0)
                {
                    totalQtyRequired = 1;
                }

                costRollGraph.Settings.Current.LotSize = totalQtyRequired;

                if (!string.IsNullOrWhiteSpace(amProdMatl.CompBOMID))
                {
                    costRollGraph.Settings.Current.BOMID = amProdMatl.CompBOMID;
                    costRollGraph.Settings.Current.RevisionID = amProdMatl.CompBOMRevisionID;
                }
                else
                {
                    var bomId = new PrimaryBomIDManager(callingGraph).GetItemSitePrimary(amProdMatl.InventoryID, siteID, amProdMatl.SubItemID);
                    var bomItem = PrimaryBomIDManager.GetNotArchivedRevisionBomItem(costRollGraph, bomId);
                    if (bomItem?.BOMID != null)
                    {
                        costRollGraph.Settings.Current.BOMID = bomItem.BOMID;
                        costRollGraph.Settings.Current.RevisionID = bomItem.RevisionID;
                    }
                }
            }

            decimal? materialUnitCost = costRollGraph.GetUnitCost(inventoryItem, null, siteID);

            // Convert the Unit Cost to Production Material UOM
            if (UomHelper.TryConvertToBaseCost<AMProdMatl.inventoryID>(callingGraph.Caches[typeof(AMProdMatl)], amProdMatl, amProdMatl.UOM, materialUnitCost.GetValueOrDefault(), out var matlUnitCost))
            {
                materialUnitCost = matlUnitCost;
            }

            if (materialUnitCost.GetValueOrDefault() == 0 ||
                amProdMatl.UnitCost.GetValueOrDefault() == materialUnitCost.GetValueOrDefault())
            {
                //leave the current cost if the new calculated cost is zero
                return;
            }

            amProdMatl.UnitCost = materialUnitCost.GetValueOrDefault();
            callingGraph.Caches[typeof(AMProdMatl)].Update(amProdMatl);
        }

        internal AMBomCost LocateBomCost(string bomId, string revisionId)
        {
            return (AMBomCost)BomCostRecs.Cache.Locate(new AMBomCost
            {
                BOMID = bomId,
                RevisionID = revisionId,
                UserID = Accessinfo.UserID,
                CuryID = Accessinfo.BaseCuryID,
            });
        }

		[Obsolete("This method has been deprecated and will be removed in Acumatica ERP 2023R1. Logic in BOMCostRollMultiLevelExt")]
        public static decimal? GetUnitCostFromINItemSiteTable(INItemSite inItemSite)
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

		[Obsolete("This method has been deprecated and will be removed in Acumatica ERP 2023R1. Logic in BOMCostRollMultiLevelExt")]
        public static decimal? GetUnitCostFromINItemCostTable(INItemCost inItemCost)
        {
            if (inItemCost != null && (inItemCost.TranUnitCost != null || inItemCost.LastCost != null))
            {
                if ((inItemCost.TranUnitCost ?? 0) == 0 && (inItemCost.LastCost ?? 0) != 0)
                {
                    return inItemCost.LastCost;
                }

                return inItemCost.TranUnitCost;
            }

            return null;
        }

        public virtual decimal? GetUnitCost(InventoryItem inventoryItem, INItemSite inItemSite, int? siteid)
        {
			// override in extension
			return null;
        }

        /// <summary>
        /// Delete any calculated BOM cost records for the current user
        /// </summary>
        public virtual void DeleteUserCostRollData()
        {
            DeleteUserCostRollData(Accessinfo.UserID);
        }

        /// <summary>
        /// Delete any calculated BOM cost records for the given user
        /// </summary>
        public static void DeleteUserCostRollData(Guid userID)
        {
            PXDatabase.Delete<AMBomCost>(new PXDataFieldRestrict<AMBomCost.userID>(userID));
        }

        /// <summary>
        /// Record costs or units for a set of operations
        /// </summary>
        public class OperationCosts
        {
            private Dictionary<int?, decimal> _operationCostDictionary;
            private decimal _totalCost;

            /// <summary>
            /// Total costs across all operation costs
            /// </summary>
            public decimal TotalCost => _totalCost;

            /// <summary>
            /// Cost for the given operation
            /// </summary>
            /// <param name="operationID">Operation ID</param>
            /// <returns></returns>
            public decimal OperationCost(int? operationID)
            {
                if (_operationCostDictionary.ContainsKey(operationID))
                {
                    return _operationCostDictionary[operationID];
                }

                return 0;
            }

            public OperationCosts()
            {
                _operationCostDictionary = new Dictionary<int?, decimal>();
            }

            public OperationCosts(OperationCosts existingOperCost)
            {
                _operationCostDictionary = existingOperCost?._operationCostDictionary ?? new Dictionary<int?, decimal>();
                _totalCost = existingOperCost?._totalCost ?? 0m;
            }

            public void Add(OperationCosts existingOperCost, bool addToExistingCost)
            {
                if (existingOperCost?._operationCostDictionary == null)
                {
                    return;
                }

                foreach (var kvp in existingOperCost._operationCostDictionary)
                {
                    Add(kvp.Key, kvp.Value, addToExistingCost);
                }
            }

            /// <summary>
            /// Add costs to an operation
            /// </summary>
            /// <param name="operationID">OperationID</param>
            /// <param name="cost">cost/unit value</param>
            /// <param name="addToExistingCost">Should the entry add to an existing cost if found (when true) or be replaced (when false)</param>
            public void Add(int? operationID, decimal cost, bool addToExistingCost = false)
            {
                decimal currentCost = 0;
                if (operationID == null)
                {
                    return;
                }

                if (_operationCostDictionary.ContainsKey(operationID))
                {
                    currentCost = _operationCostDictionary[operationID];
                    _operationCostDictionary.Remove(operationID);
                    _totalCost -= currentCost;
                    if (!addToExistingCost)
                    {
                        currentCost = 0;
                        if (_totalCost < 0)
                        {
                            _totalCost = 0;
                        }
                    }
                }

                _operationCostDictionary.Add(operationID, cost + currentCost);
                _totalCost += cost + currentCost;
            }
        }

		public virtual IEnumerable<Type> GetINItemSiteFieldScope()
		{
			yield return typeof(INItemSite.inventoryID);
			yield return typeof(INItemSite.siteID);
			yield return typeof(INItemSite.replenishmentSource);
			yield return typeof(INItemSite.pendingStdCost);
			yield return typeof(INItemSite.stdCost);
			yield return typeof(INItemSite.tranUnitCost);
			yield return typeof(INItemSite.lastCost);
			yield return typeof(INItemSite.avgCost);
			yield return typeof(INItemSite.minCost);
			yield return typeof(INItemSite.maxCost);
			yield return typeof(INItemSiteExt.aMMinOrdQty);
			yield return typeof(INItemSiteExt.aMMaxOrdQty);
			yield return typeof(INItemSiteExt.aMLotSize);
			yield return typeof(INItemSiteExt.aMBOMID);
		}

		protected virtual Dictionary<int, List<INItemSite>> GetAllItemSitesByNoWarehouseBomInventoryID(MultiLevelBomResults bomResults)
		{
			var d = new Dictionary<int, List<INItemSite>>();
			var inventoryIDs = bomResults.Values.Where(b => b.BomItem.SiteID == null).Select(b => b.InventoryID).Distinct().ToList();
			if (inventoryIDs.Count == 0 ) { return d; }

			var query = new SelectFrom<INItemSite>
						.InnerJoin<INSite>
							.On<INItemSite.siteID.IsEqual<INSite.siteID>>
						.Where<INSite.baseCuryID.IsEqual<AccessInfo.baseCuryID.FromCurrent>
							.And<INItemSite.inventoryID.IsIn<@P.AsInt>>>
						.View(this);

			using (new PXFieldScope(query.View, GetINItemSiteFieldScope()))
			{
				foreach (var inventoryIDChunk in inventoryIDs.ChunkBy(500))
				{
					foreach (INItemSite itemSite in query.Select(new[] { inventoryIDChunk }))
					{
						var inventoryID = itemSite.InventoryID.GetValueOrDefault();
						if (!d.TryGetValue(inventoryID, out var currentItemSite))
						{
							currentItemSite = new List<INItemSite>();
							d[inventoryID] = currentItemSite;
						}

						currentItemSite.Add(itemSite);
					}
				} 
			}

			return d;
		}

		protected virtual List<INSite> GetSites()
		{
			var inSetup = (INSetup)SelectFrom<INSetup>.View.Select(this);
			return SelectFrom<INSite>
				.View.Select(this).ToFirstTableList()
				.Where(r => r.Active.GetValueOrDefault() && r.BaseCuryID == Accessinfo.BaseCuryID && r.SiteID != inSetup?.TransitSiteID)
				.ToList();
		}

		protected virtual int? PickDefaultSite(List<INSite> sites)
			=> sites?.FirstOrDefault()?.SiteID;

        public virtual bool RollCosts(MultiLevelBomResults multiLevelBomResults)
        {
            var processedAll = true;
            BomCostRecs.Cache.Clear();
			if(multiLevelBomResults == null)
			{
				return processedAll;
			}

			var allSites = GetSites();
			var defaultSite = PickDefaultSite(allSites);
			var siteCount = allSites?.Count() ?? 0;

			var itemSites = GetAllItemSitesByNoWarehouseBomInventoryID(multiLevelBomResults);
			var canLookupItemSite = itemSites != null && itemSites.Count > 0;
            using (new DisableSelectorValidationScope(BomCostRecs.Cache))
            {
                foreach (var multiLevelBomResult in multiLevelBomResults.OrderByLevel())
                {
					if(multiLevelBomResult.IsRecursive && Settings?.Current != null)
					{
						Settings.Current.FoundRecursiveBom = true;
					}

					PXProcessing<AMBomItem>.SetCurrentItem(multiLevelBomResult.BomItem);
					if (canLookupItemSite && multiLevelBomResult.BomItem.SiteID == null && itemSites.TryGetValue(multiLevelBomResult.InventoryID, out var bomItemSites))
					{
						multiLevelBomResult.ItemSites = bomItemSites;
					}
					if (multiLevelBomResult.ItemSite?.InventoryID != null && multiLevelBomResult.ItemSites == null)
					{
						multiLevelBomResult.ItemSites = new List<INItemSite> { multiLevelBomResult.ItemSite };
					}
					if (multiLevelBomResult.ItemSite?.InventoryID == null && multiLevelBomResult.ItemSites == null)
					{
						if (defaultSite != null)
						{
							if (siteCount > 1)
							{
								var itemCury = (InventoryItemCurySettings)SelectFrom<InventoryItemCurySettings>
									.Where<InventoryItemCurySettings.inventoryID.IsEqual<@P.AsInt>
										.And<InventoryItemCurySettings.curyID.IsEqual<AccessInfo.baseCuryID.FromCurrent>>>
									.View.Select(this, multiLevelBomResult.InventoryID);
								defaultSite = itemCury?.DfltSiteID ?? defaultSite;
							}

							var dummyItemSite = new INItemSite
							{
								InventoryID = multiLevelBomResult.InventoryID,
								SiteID = defaultSite,
								ReplenishmentSource = multiLevelBomResult.InventoryItem?.ReplenishmentSource,
								AvgCost = multiLevelBomResult.ItemCost?.AvgCost ?? 0,
								LastCost = multiLevelBomResult.ItemCost?.LastCost ?? 0,
								MinCost = multiLevelBomResult.ItemCost?.MinCost ?? 0,
								MaxCost = multiLevelBomResult.ItemCost?.MaxCost ?? 0,
							};
							multiLevelBomResult.ItemSites = new List<INItemSite> { dummyItemSite };
						}

						if (multiLevelBomResult.ItemSites == null)
						{
							var msg = Messages.GetLocal(Messages.MissingItemWarehouseCostRoll, multiLevelBomResult.InventoryItem?.InventoryCD);
							PXProcessing<AMBomItem>.SetError(multiLevelBomResult.ProcessIndex, msg);
							PXTrace.WriteError($"[{multiLevelBomResult.BomItem?.BOMID}:{multiLevelBomResult.BomItem?.RevisionID}] {msg}");
							processedAll = false;
							continue; 
						}
					}

					var result = ProcessCost(multiLevelBomResult.BomItem, multiLevelBomResult.Level, multiLevelBomResult.IsDefaultBOM, multiLevelBomResult.InventoryItem, multiLevelBomResult.ItemSites, multiLevelBomResult.ItemCost);
					if (result == null)
					{
						PXProcessing<AMBomItem>.SetError(multiLevelBomResult.ProcessIndex, Messages.RollCosts);
						PXTrace.WriteError($"[{multiLevelBomResult.BomItem?.BOMID}:{multiLevelBomResult.BomItem?.RevisionID}] {Messages.GetLocal(Messages.RollCosts)}");
						processedAll = false;
						continue;
					}

					processedAll &= result.IsSuccess;
					if (multiLevelBomResult.IsRecursive)
					{
						result.WarningMessages.Add(multiLevelBomResult.RecursiveMessages);
					}

					if (result.HasError)
					{
						if (result.HasWarning) { result.ErrorMessages.AddRange(result.WarningMessages); }

						PXProcessing<AMBomItem>.SetError(multiLevelBomResult.ProcessIndex, string.Join(" ", result.ErrorMessages));
						PXTrace.WriteError($"[{multiLevelBomResult.BomItem?.BOMID}:{multiLevelBomResult.BomItem?.RevisionID}] {string.Join(" ", result.ErrorMessages)}");
						if (Settings.Current.IsPersistMode == true)
						{
							foreach (AMBomCost insertedBomCost in BomCostRecs.Cache.Inserted)
							{
								BomCostRecs.Cache.Remove(insertedBomCost);
							}
						}
						continue;
					}

					if (result.HasWarning)
					{
						PXProcessing<AMBomItem>.SetWarning(multiLevelBomResult.ProcessIndex, string.Join(" ", result.WarningMessages));
						PXTrace.WriteWarning($"[{multiLevelBomResult.BomItem?.BOMID}:{multiLevelBomResult.BomItem?.RevisionID}] {string.Join(" ", result.WarningMessages)}");
						continue;
					}

					if (Settings.Current.IsPersistMode == true)
					{
						BomCostRecs.Cache.Persist(PXDBOperation.Insert);
						BomCostRecs.Cache.Persisted(false);
					}
					PXProcessing<AMBomItem>.SetInfo(multiLevelBomResult.ProcessIndex, ActionsMessages.RecordProcessed);
				}
            }

            return processedAll;
        }

        /// <summary>
        /// Write AMBomCostHistory record from AMBomCost record
        /// </summary>
        protected virtual AMBomCostHistory WriteAMBomCostHistoryRecord(AMBomCost bomCost)
        {
            var aMBomCostHistory = new AMBomCostHistory
            {
                BOMID = bomCost.BOMID,
                RevisionID = bomCost.RevisionID,
                StartDate = Common.Dates.Today,
                EndDate = null,
                MatlManufacturedCost = bomCost.MatlManufacturedCost,
                MatlNonManufacturedCost = bomCost.MatlNonManufacturedCost,
                FLaborCost = bomCost.FLaborCost,
                VLaborCost = bomCost.VLaborCost,
                MachCost = bomCost.MachCost,
                OutsideCost = bomCost.OutsideCost,
                DirectCost = bomCost.DirectCost,
                FOvdCost = bomCost.FOvdCost,
                VOvdCost = bomCost.VOvdCost,
                ToolCost = bomCost.ToolCost,
                SubcontractMaterialCost = bomCost.SubcontractMaterialCost,
                ReferenceMaterialCost = bomCost.ReferenceMaterialCost,
                InventoryID = bomCost.InventoryID,
                SubItemID = bomCost.SubItemID,
                SiteID = bomCost.SiteID,
                UnitCost = bomCost.UnitCost,
                TotalCost = bomCost.TotalCost,
                LotSize = bomCost.LotSize,
                MultiLevelProcess = bomCost.MultiLevelProcess,
                Level = bomCost.Level,
                IsDefaultBom = bomCost.IsDefaultBom,
                FixedLaborTime = bomCost.FixedLaborTime,
                VariableLaborTime = bomCost.VariableLaborTime,
                MachineTime = bomCost.MachineTime,
                ItemClassID = bomCost.ItemClassID,
                StdCost = bomCost.StdCost,
                PendingStdCost = bomCost.PendingStdCost,
				LastCost = bomCost.LastCost,
				AvgCost = bomCost.AvgCost,
				MinCost	= bomCost.MinCost,
				MaxCost	= bomCost.MaxCost
            };

            return BomCostHistoryRecs.Insert(aMBomCostHistory);
        }

        /// <summary>
        /// Update  existing AMBomCostHistory record from AMBomCost record
        /// </summary>
        protected virtual AMBomCostHistory UpdateAMBomCostHistoryRecord(AMBomCostHistory existingBomCostHistory, AMBomCost bomCost)
        {
            existingBomCostHistory.MatlManufacturedCost = bomCost.MatlManufacturedCost;
            existingBomCostHistory.MatlNonManufacturedCost = bomCost.MatlNonManufacturedCost;
            existingBomCostHistory.FLaborCost = bomCost.FLaborCost;
            existingBomCostHistory.VLaborCost = bomCost.VLaborCost;
            existingBomCostHistory.MachCost = bomCost.MachCost;
            existingBomCostHistory.OutsideCost = bomCost.OutsideCost;
            existingBomCostHistory.DirectCost = bomCost.DirectCost;
            existingBomCostHistory.FOvdCost = bomCost.FOvdCost;
            existingBomCostHistory.VOvdCost = bomCost.VOvdCost;
            existingBomCostHistory.ToolCost = bomCost.ToolCost;
            existingBomCostHistory.SubcontractMaterialCost = bomCost.SubcontractMaterialCost;
            existingBomCostHistory.ReferenceMaterialCost = bomCost.ReferenceMaterialCost;
            existingBomCostHistory.InventoryID = bomCost.InventoryID;
            existingBomCostHistory.SubItemID = bomCost.SubItemID;
            existingBomCostHistory.UnitCost = bomCost.UnitCost;
            existingBomCostHistory.TotalCost = bomCost.TotalCost;
            existingBomCostHistory.LotSize = bomCost.LotSize;
            existingBomCostHistory.MultiLevelProcess = bomCost.MultiLevelProcess;
            existingBomCostHistory.Level = bomCost.Level;
            existingBomCostHistory.IsDefaultBom = bomCost.IsDefaultBom;
            existingBomCostHistory.FixedLaborTime = bomCost.FixedLaborTime;
            existingBomCostHistory.VariableLaborTime = bomCost.VariableLaborTime;
            existingBomCostHistory.MachineTime = bomCost.MachineTime;
            existingBomCostHistory.ItemClassID = bomCost.ItemClassID;
            existingBomCostHistory.StdCost = bomCost.StdCost;
            existingBomCostHistory.PendingStdCost = bomCost.PendingStdCost;
			existingBomCostHistory.LastCost = bomCost.LastCost;
			existingBomCostHistory.AvgCost = bomCost.AvgCost;
			existingBomCostHistory.MinCost = bomCost.MinCost;
			existingBomCostHistory.MaxCost = bomCost.MaxCost;

            return BomCostHistoryRecs.Update(existingBomCostHistory);
        }

		protected virtual List<AMBomCost> GetCurrentSelectedBomCosts()
			=> PXSelect<AMBomCost,
				Where<AMBomCost.userID, Equal<Current<AccessInfo.userID>>
				   >>.Select(this).ToFirstTable().Where(r => r.Selected == true).ToList();

        protected virtual void ArchiveBomCostRecords(List<AMBomCost> bomCosts)
        {
			var index = 0;
            foreach (var bomCostRec in bomCosts)
            {
				try
				{
					ArchiveBomCostRecord(BomCostRecs.Cache.LocateElse2(bomCostRec));
					PXProcessing<AMBomCost>.SetInfo(index, ActionsMessages.RecordProcessed);
				}
				catch (Exception e)
				{
					PXProcessing<AMBomCost>.SetError(index, PXTraceHelper.GetExceptionMessage(e));
				}
				index++;
            }
        }

		protected virtual void ArchiveBomCostRecord(AMBomCost bomCostRec)
		{
			AMBomCostHistory bomCostHistory = PXSelect<AMBomCostHistory,
					Where<AMBomCostHistory.bOMID, Equal<Required<AMBomCostHistory.bOMID>>,
						And<AMBomCostHistory.revisionID, Equal<Required<AMBomCostHistory.revisionID>>,
						And<AMBomCostHistory.curyID, Equal<Required<AMBomCostHistory.curyID>>,
						And<AMBomCostHistory.siteID, Equal<Required<AMBomCostHistory.siteID>>>>>>,
					OrderBy<Desc<AMBomCostHistory.startDate>>
					>.SelectWindowed(this, 0, 1, bomCostRec.BOMID, bomCostRec.RevisionID, bomCostRec.CuryID, bomCostRec.SiteID);

			if (bomCostHistory != null)
			{
				if (bomCostHistory.CreatedDateTime >= Common.Dates.UtcToday
					&& bomCostHistory.CreatedDateTime <= Common.Dates.UtcToday.AddHours(23.98))
				{
					UpdateAMBomCostHistoryRecord(bomCostHistory, bomCostRec);
					bomCostRec.HasArchiveProcessed = true;
					BomCostRecs.Update(bomCostRec);
					return;
				}

				bomCostHistory.EndDate = Common.Dates.Today.AddDays(-1);
				BomCostHistoryRecs.Update(bomCostHistory); 
			}

			WriteAMBomCostHistoryRecord(bomCostRec);
			bomCostRec.HasArchiveProcessed = true;
			BomCostRecs.Update(bomCostRec);
		}

		protected virtual decimal? GetBomCostUnitCost(List<AMBomCost> bomCosts, int? siteID)
		{
			if (bomCosts == null) return null;
			var defaultCostRoll = (AMBomCost)null;
			var siteCostRoll = (AMBomCost)null;
			foreach (var bomCost in bomCosts)
			{
				if (bomCost.IsDefaultBom.GetValueOrDefault())
				{
					defaultCostRoll = bomCost;
				}

				if (siteID != null && bomCost.SiteID == siteID.GetValueOrDefault())
				{
					if (bomCost.IsDefaultBom.GetValueOrDefault() && bomCost.UnitCost.GetValueOrDefault() != 0m)
					{
						return bomCost.UnitCost.GetValueOrDefault();
					}

					siteCostRoll = bomCost;
				}
			}

			return defaultCostRoll?.UnitCost ?? siteCostRoll?.UnitCost;
		}

		protected virtual Dictionary<int, List<AMBomCost>> GetAllBomCostsByItem()
			=> SelectFrom<AMBomCost>
				.Where<AMBomCost.userID.IsEqual<AccessInfo.userID.FromCurrent>
					.And<AMBomCost.curyID.IsEqual<AccessInfo.baseCuryID.FromCurrent>>>
					.View.Select(this).ToFirstTable()
				.GroupBy(g => g.InventoryID.GetValueOrDefault()).ToDictionary(k => k.Key, v => v.ToList());

		protected virtual void UpdateMaterialCosts(List<AMBomCost> bomCosts)
		{
			if (bomCosts == null || bomCosts.Count == 0) {  return; }

			var allBomCosts = GetAllBomCostsByItem();
			foreach (var bomCostChunk in bomCosts.ChunkBy(500))
			{
				var processedBoms = new HashSet<string>();
				var bomsWithError = new Dictionary<string, List<string>>();
				var bomCostByBomRev = bomCostChunk.GroupBy(g => string.Join(":", g.BOMID, g.RevisionID)).ToDictionary(k => k.Key, v => v.ToList());
				var itemWarehouseUnitCostDictionary = new Dictionary<string, decimal>();
				var lastBomItem = (AMBomItem)null;
				List<AMBomCost> currentCostRolls = null;
				var bomKey = string.Empty;
				foreach (var result in GetBomMaterialResults(bomCostChunk))
				{
					var bomMatl = PXResult.Unwrap<AMBomMatl>(result);
					var inventoryItem = PXResult.Unwrap<InventoryItem>(result);
					var bomMatlCury = PXResult.Unwrap<AMBomMatlCury>(result);
					var itemSite = PXResult.Unwrap<INItemSite>(result);
					var bomItem = PXResult.Unwrap<AMBomItem>(result);
					bomKey = string.Join(":", bomMatl?.BOMID, bomMatl?.RevisionID);

					try
					{
						if (lastBomItem != null && !lastBomItem.SameBOM(bomItem))
						{
							var lastBomKey = string.Join(":", lastBomItem?.BOMID, lastBomItem?.RevisionID);
							processedBoms.Add(lastBomKey);
							if (bomsWithError.TryGetValue(lastBomKey, out var bErrors))
							{
								MarkMaterialProcessed(bomCosts, currentCostRolls, string.Join(";", bErrors.ToArray()), PXErrorLevel.Error);
							}
							else
							{
								MarkMaterialProcessed(bomCosts, currentCostRolls, ActionsMessages.RecordProcessed, PXErrorLevel.Undefined);
							}
							currentCostRolls = null;
						}
						if (currentCostRolls == null)
						{
							bomCostByBomRev.TryGetValue(bomKey, out currentCostRolls);
						}

						var unitCost = 0m;
						var siteId = bomMatlCury?.SiteID ?? bomItem.SiteID;
						if (itemWarehouseUnitCostDictionary.TryGetValue(string.Join(":", bomMatl.InventoryID, siteId), out var existingUnitCost))
						{
							unitCost = existingUnitCost;
						}
						else
						{
							var bomCostUnitCost = allBomCosts.TryGetValue(bomMatl.InventoryID.GetValueOrDefault(), out var itemBomCosts) ? GetBomCostUnitCost(itemBomCosts, siteId) : null;
							if (bomCostUnitCost != null)
							{
								unitCost = bomCostUnitCost.GetValueOrDefault();
							}
							else
							{
								var calcUnitCost = GetUnitCost(inventoryItem, siteId != null && itemSite?.SiteID == siteId ? itemSite : null, siteId);
								if (calcUnitCost == null) { continue; }
								unitCost = calcUnitCost.GetValueOrDefault();
							}
						}

						if (bomMatlCury?.BOMID == null || bomMatlCury.UnitCost.GetValueOrDefault() != unitCost)
						{
							UpdateMaterialUnitCost(bomMatl, unitCost);
						}
						lastBomItem = bomItem;
					}
					catch (Exception e)
					{
						PXTrace.WriteError(e);
						var errorMsg = $"[{inventoryItem?.InventoryCD?.Trim()}] {PXTraceHelper.GetExceptionMessage(e)}";
						if (bomsWithError.TryGetValue(bomKey, out var bomErrors))
						{
							bomErrors.Add(errorMsg);
							continue;
						}
						bomsWithError[bomKey] = new List<string> { errorMsg };
					}
				}

				processedBoms.Add(bomKey);
				if (bomsWithError.TryGetValue(bomKey, out var existingBomErrors))
				{
					MarkMaterialProcessed(bomCosts, currentCostRolls, string.Join(";", existingBomErrors.ToArray()), PXErrorLevel.Error);
				}
				else
				{
					MarkMaterialProcessed(bomCosts, currentCostRolls, ActionsMessages.RecordProcessed, PXErrorLevel.Undefined);
				}

				var hasBomsWithoutMaterial = false;
				foreach (var bomCost in bomCostChunk)
				{
					var key = string.Join(":", bomCost.BOMID, bomCost.RevisionID);
					if (!processedBoms.Add(key)) { continue; }
					hasBomsWithoutMaterial = true;
					bomCost.HasMaterialProcessed = true;
					BomCostRecs.Update(bomCost);
				}

				if (hasBomsWithoutMaterial)
				{
					BomCostRecs.Cache.Persist(PXDBOperation.Update);
					BomCostRecs.Cache.Persisted(false);
				}
			}
		}

		protected virtual void MarkMaterialProcessed(List<AMBomCost> allBomCosts, List<AMBomCost> processingBomCosts, string msg, PXErrorLevel errorLevel)
		{
			if (processingBomCosts == null) { return; }

			var hasUpdates = false;
			foreach (var bomCost in processingBomCosts)
			{
				var index = allBomCosts.IndexOf(bomCost);
				if (errorLevel == PXErrorLevel.Error)
				{
					PXProcessing<AMBomCost>.SetError(index, msg);
					continue;
				}

				bomCost.HasMaterialProcessed = true;
				BomCostRecs.Update(bomCost);
				hasUpdates |= BomCostRecs.Update(bomCost) != null;
				if (errorLevel == PXErrorLevel.Warning)
				{
					PXProcessing<AMBomCost>.SetWarning(index, msg);
					continue;
				}
				PXProcessing<AMBomCost>.SetInfo(index, msg);
			}

			if (hasUpdates)
			{
				BomCostRecs.Cache.Persist(PXDBOperation.Update);
				BomCostRecs.Cache.Persisted(false);
			}
		}

		protected virtual PXResultset<AMBomMatl> GetBomMaterialResults(List<AMBomCost> bomCosts)
		{
			var cmdResult = BomMaterialQueryBase(bomCosts);
			return (cmdResult.cmdParams == null || cmdResult.cmdParams.Count == 0) ? cmdResult.cmd.Select() : cmdResult.cmd.Select(cmdResult.cmdParams.ToArray());
		}

		protected virtual (PXSelectBase<AMBomMatl> cmd, List<object> cmdParams) BomMaterialQueryBase(List<AMBomCost> bomCosts)
		{
			var parms = new List<object>();
			var cmd = new SelectFrom<AMBomMatl>
				.InnerJoin<InventoryItem>
					.On<AMBomMatl.inventoryID.IsEqual<InventoryItem.inventoryID>>
				.InnerJoin<AMBomItem>
					.On<AMBomMatl.FK.BOM>
				.LeftJoin<AMBomMatlCury>
					.On<AMBomMatl.bOMID.IsEqual<AMBomMatlCury.bOMID>
					.And<AMBomMatl.revisionID.IsEqual<AMBomMatlCury.revisionID>
					.And<AMBomMatl.operationID.IsEqual<AMBomMatlCury.operationID>
					.And<AMBomMatl.lineID.IsEqual<AMBomMatlCury.lineID>
					.And<AMBomMatlCury.curyID.IsEqual<AccessInfo.baseCuryID.FromCurrent>>>>>>
				.LeftJoin<INItemSite>
					.On<AMBomMatl.inventoryID.IsEqual<INItemSite.inventoryID>
						.And<AMBomItem.siteID.IsEqual<INItemSite.siteID>>>
				.View(this);

			if (bomCosts == null || bomCosts.Count == 0) { return (cmd, parms); }

			var bomRevHash = new HashSet<string>();
			foreach (var bomCost in bomCosts)
			{
				if (!bomRevHash.Add(string.Join(":", bomCost.BOMID, bomCost.RevisionID))) {  continue; }

				cmd.WhereOr<Where<AMBomMatl.bOMID.IsEqual<@AMP.AsUnicodeString>.And<AMBomMatl.revisionID.IsEqual<@AMP.AsUnicodeString>>>>();
				parms.Add(bomCost.BOMID);
				parms.Add(bomCost.RevisionID);
			}

			return (cmd, parms);
		}
	}

    /// <summary>
    /// BOM Cost roll filter DAC
    /// </summary>
    [Serializable]
    [PXCacheName("Cost Roll Settings")]
    public class RollupSettings : PXBqlTable, IBqlTable
    {
		#region ProcessAction
		/// <inheritdoc cref="ProcessAction"/>
		public abstract class processAction : PX.Data.BQL.BqlString.Field<processAction> { }

		/// <summary>
		/// Processing action for Process Cost Roll Results (AM508000).
		/// See <see cref="CostRollProcessAction"/> for possible values.
		/// </summary>
		[PXString(7, IsFixed = true)]
		[PXUnboundDefault(CostRollProcessAction.Undefined)]
		[PXUIField(DisplayName = "Action")]
		[CostRollProcessAction.List]
		public virtual string ProcessAction { get; set; }
		#endregion
		#region SnglMlti
		/// <inheritdoc cref="SnglMlti"/>
		public abstract class snglMlti : PX.Data.BQL.BqlString.Field<snglMlti> { }
		/// <summary>
		/// Process of 'Single' or 'Multi' BOM level.
		/// </summary>
		protected String _SnglMlti;
        [PXDBString(1, IsFixed = true)]
        [PXDefault(SelectOptSM.Sngle)]
        [PXUIField(DisplayName = "Level")]
        [SelectOptSM.List]
        public virtual String SnglMlti
        {
            get
            {
                return this._SnglMlti;
            }
            set
            {
                this._SnglMlti = value;
            }
        }
        #endregion
        #region SiteID
        public abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID> { }

        protected Int32? _SiteID;
		/// <summary>
		/// Warehouse filter
		/// </summary>
		[AMSite]
        public virtual Int32? SiteID
        {
            get
            {
                return this._SiteID;
            }
            set
            {
                this._SiteID = value;
            }
        }
        #endregion
        #region InventoryID
        public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

        protected Int32? _InventoryID;
		/// <summary>
		/// Unrestricted Inventory ID filter.
		/// </summary>
		[StockItemNoRestrict]
        public virtual Int32? InventoryID
        {
            get
            {
                return this._InventoryID;
            }
            set
            {
                this._InventoryID = value;
            }
        }
        #endregion
        #region SubItemID
        public abstract class subItemID : PX.Data.BQL.BqlInt.Field<subItemID> { }

        protected Int32? _SubItemID;
        [SubItem(typeof(RollupSettings.inventoryID))]
        public virtual Int32? SubItemID
        {
            get
            {
                return this._SubItemID;
            }
            set
            {
                this._SubItemID = value;
            }
        }
        #endregion
        #region LotSize
        public abstract class lotSize : PX.Data.BQL.BqlDecimal.Field<lotSize> { }

        protected decimal? _LotSize;
        [PXQuantity]
        [PXUIField(DisplayName = "Lot Size")]
        [PXUnboundDefault(TypeCode.Decimal,"0.0")]
        public virtual decimal? LotSize
        {
            get
            {
                return this._LotSize;
            }
            set
            {
                this._LotSize = value;
            }
        }
        #endregion
        #region BOMID
        public abstract class bOMID : PX.Data.BQL.BqlString.Field<bOMID> { }

        protected String _BOMID;
		/// <summary>
		/// Bill of Material selector filter.
		/// </summary>
		[BomID]
        [BOMIDSelector]
        public virtual String BOMID
        {
            get
            {
                return this._BOMID;
            }
            set
            {
                this._BOMID = value;
            }
        }
        #endregion
        #region RevisionID
        public abstract class revisionID : PX.Data.BQL.BqlString.Field<revisionID> { }

        protected String _RevisionID;
		/// <summary>
		/// Bill of Material revision filter based off of the <see cref="BOMID"/> filter.
		/// </summary>
		[RevisionIDField]
        [PXRestrictor(typeof(Where<AMBomItem.status, Equal<AMBomStatus.active>, Or<AMBomItem.status, Equal<AMBomStatus.hold>>>), Messages.BomRevisionIsArchived, typeof(AMBomItem.bOMID), typeof(AMBomItem.revisionID), CacheGlobal = true)]
        [PXSelector(typeof(Search<AMBomItem.revisionID,
                Where<AMBomItem.bOMID, Equal<Current<RollupSettings.bOMID>>>>)
            , typeof(AMBomItem.revisionID)
            , typeof(AMBomItem.status)
            , typeof(AMBomItem.descr)
            , typeof(AMBomItem.effStartDate)
            , typeof(AMBomItem.effEndDate)
            , DescriptionField = typeof(AMBomItem.descr))]
        public virtual String RevisionID
        {
            get
            {
                return this._RevisionID;
            }
            set
            {
                this._RevisionID = value;
            }
        }
        #endregion
        #region IncMatScrp
        public abstract class incMatScrp : PX.Data.BQL.BqlBool.Field<incMatScrp> { }

        protected Boolean? _IncMatScrp;
		/// <summary>
		/// Processing option: Include Material Scrap Factors
		/// </summary>
		[PXDBBool]
        [PXDefault(false)]
        [PXUIField(DisplayName = "Include Material Scrap Factors")]
        public virtual Boolean? IncMatScrp
        {
            get
            {
                return this._IncMatScrp;
            }
            set
            {
                this._IncMatScrp = value;
            }
        }
        #endregion
        #region IncFixed
        public abstract class incFixed : PX.Data.BQL.BqlBool.Field<incFixed> { }

        protected Boolean? _IncFixed;
		/// <summary>
		/// Processing option: Include Fixed Costs
		/// </summary>
		[PXDBBool]
        [PXDefault(false)]
        [PXUIField(DisplayName = "Include Fixed Costs")]
        public virtual Boolean? IncFixed
        {
            get
            {
                return this._IncFixed;
            }
            set
            {
                this._IncFixed = value;
            }
        }
        #endregion
        #region UsePending
        public abstract class usePending : PX.Data.BQL.BqlBool.Field<usePending> { }

        protected Boolean? _UsePending;
		/// <summary>
		/// Processing option: Use Pending Standard Cost for Purchase Items
		/// </summary>
		[PXDBBool]
        [PXDefault(false)]
        [PXUIField(DisplayName = "Use Pending Standard Cost for Purchase Items")]
        public virtual Boolean? UsePending
        {
            get
            {
                return this._UsePending;
            }
            set
            {
                this._UsePending = value;
            }
        }
        #endregion
        #region Update Material
        public abstract class updateMaterial : PX.Data.BQL.BqlBool.Field<updateMaterial> { }

        protected Boolean? _UpdateMaterial;
        [PXDBBool]
        [PXDefault(true)]
        [PXUIField(DisplayName = "Update Material")]
        public virtual Boolean? UpdateMaterial
        {
            get
            {
                return this._UpdateMaterial;
            }
            set
            {
                this._UpdateMaterial = value;
            }
        }
        #endregion
        #region ApplyPend
        public abstract class applyPend : PX.Data.BQL.BqlBool.Field<applyPend> { }

        protected Boolean? _ApplyPend;
        [PXDBBool]
        [PXDefault]
        [PXUIField(DisplayName = "Apply to Pending Costs")]
        public virtual Boolean? ApplyPend
        {
            get
            {
                return this._ApplyPend;
            }
            set
            {
                this._ApplyPend = value;
            }
        }
        #endregion
        #region Item Class ID
        public abstract class itemClassID : PX.Data.BQL.BqlInt.Field<itemClassID> { }

        protected int? _ItemClassID;
		/// <summary>
		/// Item Class ID filter
		/// </summary>
		[PXDBInt]
        [PXUIField(DisplayName = "Item Class")]
        [PXDimensionSelector(INItemClass.Dimension, typeof(Search<INItemClass.itemClassID>), typeof(INItemClass.itemClassCD), DescriptionField = typeof(INItemClass.descr))]
        public virtual int? ItemClassID
        {
            get
            {
                return this._ItemClassID;
            }
            set
            {
                this._ItemClassID = value;
            }
        }
        #endregion
        #region IgnoreMinMaxLotSizeValues
        public abstract class ignoreMinMaxLotSizeValues : PX.Data.BQL.BqlBool.Field<ignoreMinMaxLotSizeValues> { }

        protected Boolean? _IgnoreMinMaxLotSizeValues;
		/// <summary>
		/// Processing option: Ignore Min/Max/Lot Size Values
		/// </summary>
		[PXDBBool]
        [PXDefault(false)]
        [PXUIField(DisplayName = "Ignore Min/Max/Lot Size Values")]
        public virtual Boolean? IgnoreMinMaxLotSizeValues
        {
            get
            {
                return this._IgnoreMinMaxLotSizeValues;
            }
            set
            {
                this._IgnoreMinMaxLotSizeValues = value;
            }
        }
        #endregion
		#region IgnoreReplenishmentSettings
        public abstract class ignoreReplenishmentSettings : PX.Data.BQL.BqlBool.Field<ignoreReplenishmentSettings> { }

        protected Boolean? _IgnoreReplenishmentSettings;
        /// <summary>
        /// When checked the exploded levels will ignore the items replenishment settings for manufactured items only. 
        /// If a default bom is found it will be used during processing
        /// </summary>
        [PXBool]
        [PXUnboundDefault(false)]
        [PXUIField(DisplayName = "Ignore Replenishment Source")]
        public virtual Boolean? IgnoreReplenishmentSettings
        {
            get { return this._IgnoreReplenishmentSettings; }
            set { this._IgnoreReplenishmentSettings = value; }
        }

        #endregion
        #region SelectSM Option
        public static class SelectOptSM
        {
            //Constants declaration 
            public const string Sngle = "S";
            public const string Multi = "M";

            //List attribute 
            public class ListAttribute : PXStringListAttribute
            {
                public ListAttribute()
                    : base(
                    new string[] { Sngle, Multi },
                    new string[] { "Single", "Multi" })
                {}
            }
            //BQL constants declaration
            public class sngle : PX.Data.BQL.BqlString.Constant<sngle>
            {
                public sngle() : base(Sngle) {}
            }
            public class multi : PX.Data.BQL.BqlString.Constant<multi>
            {
                public multi() : base(Multi) {}
            }

        }
        #endregion

        #region EffectiveDate
        public abstract class effectiveDate : PX.Data.IBqlField
        {
        }
        protected DateTime? _EffectiveDate;
        [PXDBDate]
        [PXDefault(typeof(AccessInfo.businessDate))]
        [PXUIField(DisplayName = "Effective Date")]
        public virtual DateTime? EffectiveDate
        {
            get
            {
                return this._EffectiveDate;
            }
            set
            {
                this._EffectiveDate = value;
            }
        }
        #endregion

        #region IsPersistMode
        /// <summary>
        /// Is the cost roll processing going to persist the overall results after processing?
        /// Useful when call from other processes where we want to skip persisting and just get the results from the cache
        /// </summary>
        public abstract class isPersistMode : PX.Data.BQL.BqlBool.Field<isPersistMode> { }

        protected Boolean? _IsPersistMode;
        /// <summary>
        /// Is the cost roll processing going to persist the overall results after processing?
        /// Useful when call from other processes where we want to skip persisting and just get the results from the cache
        /// </summary>
        [PXBool]
        [PXUnboundDefault(true)]
        [PXUIField(DisplayName = "Persist Results", Enabled = false, Visibility = PXUIVisibility.Invisible)]
        public virtual Boolean? IsPersistMode
        {
            get
            {
                return this._IsPersistMode;
            }
            set
            {
                this._IsPersistMode = value;
            }
        }
        #endregion

        #region FoundRecursiveBom
        /// <summary>
        /// Updated fields from cost roll process which sets the field true when a recursive is found
        /// </summary>
        public abstract class foundRecursiveBom : PX.Data.BQL.BqlBool.Field<foundRecursiveBom> { }

        protected Boolean? _FoundRecursiveBom;
        /// <summary>
        /// Updated fields from cost roll process which sets the field true when a recursive is found
        /// </summary>
        [PXBool]
        [PXUnboundDefault(false)]
        [PXUIField(DisplayName = "Recursive BOM Exists", Enabled = false, Visibility = PXUIVisibility.Invisible)]
        public virtual Boolean? FoundRecursiveBom
        {
            get
            {
                return this._FoundRecursiveBom;
            }
            set
            {
                this._FoundRecursiveBom = value;
            }
        }
        #endregion
    }

	/// <summary>
	/// Graph extension of <see cref="BOMCostRoll"/> to apply reusable business object <see cref="MultiLevelBomProcessBase{TGraph, TPrimary}"/>
	/// </summary>
	public class BOMCostRollMultiLevelExt : MultiLevelBomProcessBase<BOMCostRoll, RollupSettings>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>();
		}

		public override MultiLevelBomProcessFilter GetDefaultFilter
		{
			get
			{
				var filter = base.GetDefaultFilter;
				filter.ExcludedBomStatuses = new List<string> { AMBomStatus.Archived, AMBomStatus.Hold };
				return filter;
			}
		}

		public delegate MultiLevelBomResults GetMultiLevelDataDelegate(RollupSettings costRollSettings);

		/// Overrides <seealso cref="BOMCostRoll.GetMultiLevelData(RollupSettings)"/>
		[PXOverride]
		public MultiLevelBomResults GetMultiLevelData(RollupSettings costRollSettings,
			GetMultiLevelDataDelegate base_GetMultiLevelData) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			return base_GetMultiLevelData(costRollSettings) ?? GetMultiLevelBomResults(ConvertToMultiLevelBomProcessFilter(costRollSettings));
		}

		protected virtual MultiLevelBomProcessFilter ConvertToMultiLevelBomProcessFilter(RollupSettings costRollSettings)
		{
			var multiLevelFilter = GetDefaultFilter;
			multiLevelFilter.IsSingleLevel = costRollSettings?.SnglMlti != RollupSettings.SelectOptSM.Multi;
			multiLevelFilter.ItemClassID = costRollSettings?.ItemClassID;
			multiLevelFilter.BOMID = costRollSettings?.BOMID;
			multiLevelFilter.RevisionID = costRollSettings?.RevisionID;
			multiLevelFilter.InventoryID = costRollSettings?.InventoryID;
			multiLevelFilter.SubItemID = costRollSettings?.SubItemID;
			multiLevelFilter.EffectiveDate = costRollSettings?.EffectiveDate;
			multiLevelFilter.IgnoreReplenishmentSettings = costRollSettings?.IgnoreReplenishmentSettings == true;
			multiLevelFilter.SiteID = costRollSettings?.SiteID;
			multiLevelFilter.IncludeSubAssemblyItemSite = true;

			if(!string.IsNullOrWhiteSpace(multiLevelFilter.BOMID))
			{
				multiLevelFilter.ExcludedBomStatuses = new List<string> { AMBomStatus.Archived };
			}

			return multiLevelFilter;
		}

		public delegate string GetReplenishmentSourceDelegate(InventoryItem invItem, INItemSite inItemSite);

		/// Overrides <seealso cref="BOMCostRoll.GetReplenishmentSource(InventoryItem, INItemSite)"/>
		[PXOverride]
		public string GetReplenishmentSource(InventoryItem invItem, INItemSite inItemSite,
			GetReplenishmentSourceDelegate base_GetReplenishmentSource) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			return base_GetReplenishmentSource(invItem, inItemSite) ?? GetReplenishmentSource(ConvertToMultiLevelBomProcessFilter(Base.Settings?.Current), invItem, inItemSite);
		}

		public delegate decimal? GetUnitCostDelegate(InventoryItem inventoryItem, INItemSite inItemSite, int? siteid);

		/// Overrides <seealso cref="BOMCostRoll.GetUnitCost(InventoryItem, INItemSite, int?)"/>
		[PXOverride]
		public decimal? GetUnitCost(InventoryItem inventoryItem, INItemSite inItemSite, int? siteid,
			GetUnitCostDelegate base_GetUnitCost) // TODO: use generic delegate instead (Action<...> or Func<...>)
		{
			return base_GetUnitCost(inventoryItem, inItemSite, siteid) ?? GetItemUnitCost(inventoryItem, inItemSite, siteid, Base.Settings?.Current?.UsePending == true);
		}
	}

	/// <summary>
	/// Result of processing a cost roll for a single BOM.
	/// </summary>
	public class BOMCostResult
	{
		public bool IsSuccess = true;
		public bool HasWarning => WarningMessages != null && WarningMessages.Count > 0;
		public bool HasError => ErrorMessages != null && ErrorMessages.Count > 0;
		public List<string> ErrorMessages;
		public List<string> WarningMessages;

		public BOMCostResult()
		{
			ErrorMessages = new List<string>();
			WarningMessages = new List<string>();
		}

		public void MergeResult(BOMCostResult mergeResult)
		{
			if (mergeResult == null) { return; }
			IsSuccess &= mergeResult.IsSuccess;
			if (mergeResult.ErrorMessages.Count > 0) { ErrorMessages.AddRange(mergeResult.ErrorMessages); }
			if (mergeResult.WarningMessages.Count > 0) { WarningMessages.AddRange(mergeResult.WarningMessages); }
		}
	}
}
