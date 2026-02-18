#nullable enable
using PX.Common;
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AM.Attributes;
using PX.Objects.CS;
using PX.Objects.IN;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace PX.Objects.AM
{
	/// <summary>
	/// Processing graph for 'Generate Cost Rollups' (AM518000) screen.
	/// Rolls cost of selected BOMs. Feeds graph <see cref="BOMCostRoll"/> and screen 'Process Cost Roll Results' (AM508000).
	/// </summary>
	public class GenerateCostRollupProcess : PXGraph<GenerateCostRollupProcess>
	{
		#region Views

		public PXFilter<GenerateCostRollupSettings> Filter = null!;

		[PXFilterable]
		public PXFilteredProcessingJoin<AMBomItem, GenerateCostRollupSettings,
			InnerJoin<InventoryItem, On<AMBomItem.inventoryID, Equal<InventoryItem.inventoryID>>>> SelectedBOMs = null!;

		#endregion
		#region Actions / Buttons

		public PXCancel<GenerateCostRollupSettings> Cancel;

		public PXAction<GenerateCostRollupSettings> BOMCostRollRedirect = null!;
		[PXUIField(DisplayName = "Process Rollups")]
		[PXButton]
		protected virtual IEnumerable bOMCostRollRedirect(PXAdapter adapter)
		{
			PXRedirectHelper.TryRedirect(CreateInstance<BOMCostRoll>(), PXRedirectHelper.WindowMode.New);
			return adapter.Get();
		}

		public PXAction<GenerateCostRollupSettings> BOMArchivedRedirect = null!;
		[PXUIField(DisplayName = "View Archived Rollups")]
		[PXButton]
		protected virtual IEnumerable bOMArchivedRedirect(PXAdapter adapter)
		{
			PXRedirectHelper.TryRedirect(CreateInstance<CostRollHistory>(), PXRedirectHelper.WindowMode.New);
			return adapter.Get();
		}

		#endregion

		#region Cache Attached

		[PXDBInt]
		[PXUIField(DisplayName = "Item Class")]
		protected virtual void _(Events.CacheAttached<InventoryItem.itemClassID> e)
		{ /* Avoid query to Item class table */ }

		[PXDBGuid]
		protected virtual void _(Events.CacheAttached<AMBomItem.noteID> e)
		{ /* Avoid query to Note table */ }

		[PXDBInt]
		[PXUIField(DisplayName = "Inventory ID")]
		protected virtual void _(Events.CacheAttached<AMBomItem.inventoryID> e)
		{ /* Avoid query to Inventory table */ }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.setupTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.runUnitTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.machineUnitTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.queueTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.finishTime> e) { }

		[PXMergeAttributes]
		[PXRemoveBaseAttribute(typeof(OperationDBTimeAttribute))]
		[PXDBInt]
		protected virtual void _(Events.CacheAttached<AMBomOper.moveTime> e) { }
		#endregion

		public override void Clear()
		{
			base.Clear();
			_LastMultiLevelData.Clear();
			_LastMultiLevelData.IsWhereUsedResults = false;
			LastGenerateCostRollupSettings = null;
			LastResults = null;
		}

		public GenerateCostRollupProcess()
		{
			var filter = Filter.Current;
			var bomData = _LastMultiLevelData;
			SelectedBOMs.SetProcessDelegate(
			delegate (List<AMBomItem> list)
			{
				RollCosts(list, filter, bomData);
			});

			PXUIFieldAttribute.SetVisible<GenerateCostRollupSettings.siteID>(Filter.Cache, null, !PXAccess.FeatureInstalled<FeaturesSet.multipleBaseCurrencies>());
		}

		protected GenerateCostRollupSettings? LastGenerateCostRollupSettings = null;
		protected IEnumerable? LastResults = null;

		/// <summary>
		/// <see cref="SelectedBOMs"/> view delegate.
		/// </summary>
		protected virtual IEnumerable selectedBOMs()
		{
			if (LastGenerateCostRollupSettings != null && LastResults != null && ObjCompareHelper.RowsEqual(Filter.Cache, LastGenerateCostRollupSettings, Filter.Current))
			{
				return LastResults;
			}

			PXResultset<AMBomItem> boms = QueryBOMs();
			LastGenerateCostRollupSettings = PXCache<GenerateCostRollupSettings>.CreateCopy(Filter.Current);
			LastResults = EnumerateAndPrepareBOMs(boms);
			return LastResults;
		}

		protected virtual PXResultset<AMBomItem> QueryBOMs()
		{
			var pxResultset = new PXResultset<AMBomItem>();
			foreach (var item in GetMultiLevelData().Values.ToList())
			{
				pxResultset.Add(new PXResult<AMBomItem, InventoryItem, INItemSite>(item.BomItem, item.InventoryItem ?? new InventoryItem(), item.ItemSite ?? new INItemSite()));
			}

			return pxResultset;
		}

		protected virtual IEnumerable EnumerateAndPrepareBOMs(PXResultset<AMBomItem> boms)
		{
			foreach (PXResult<AMBomItem> rec in boms)
			{
				EnumerateAndPrepareBOMRow(rec);

				yield return rec;
			}
		}

		protected virtual void EnumerateAndPrepareBOMRow(PXResult<AMBomItem> rec)
		{
			var inventoryItem = PXResult.Unwrap<InventoryItem>(rec);
			var itemSite = PXResult.Unwrap<INItemSite>(rec);
			if (inventoryItem != null && itemSite?.ReplenishmentSource != null)
			{
				inventoryItem.ReplenishmentSource = itemSite.ReplenishmentSource;
			}
		}

		private GenerateCostRollupSettings? _LastMLDataSettings;
		private MultiLevelBomResults _LastMultiLevelData = new MultiLevelBomResults();

		protected virtual MultiLevelBomResult? GetMultiLevelBomResult(AMBomItem bomItem)
			=> _LastMultiLevelData?.Find(bomItem);

		protected virtual MultiLevelBomResults GetMultiLevelData()
		{
			var siteCache = this.Caches[typeof(INSite)];
			if (!siteCache.Cached.Any_())
			{
				foreach (INSite site in SelectFrom<INSite>.View.Select(this))
				{
					siteCache.Hold(site);
				}
			}

			var multiLevelExt = GetExtension<GenerateCostRollupProcessMultiLevelExt>();
			var refreshData = _LastMLDataSettings == null || _LastMultiLevelData.Count == 0 || HasFilterChangeForData();
			_LastMLDataSettings = PXCache<GenerateCostRollupSettings>.CreateCopy(Filter.Current);
			if (!refreshData)
			{
				return _LastMultiLevelData;
			}

			var multiLevelData = multiLevelExt.GetMultiLevelData(Filter.Current);
			if (multiLevelData != null)
			{
				_LastMultiLevelData.IsWhereUsedResults = multiLevelData.IsWhereUsedResults;
				foreach (var data in multiLevelData.Values)
				{
					_LastMultiLevelData.AddIfHigherLevel(data);
				} 
			}
			return multiLevelData ?? new MultiLevelBomResults();
		}

		/// <summary>
		/// Is the filter changed which requires a refresh of data
		/// </summary>
		protected virtual bool HasFilterChangeForData()
			=> _LastMLDataSettings == null || Filter.Current == null
			|| _LastMLDataSettings.SnglMlti != Filter.Current.SnglMlti
			|| _LastMLDataSettings.ItemClassID != Filter.Current.ItemClassID
			|| _LastMLDataSettings.SiteID != Filter.Current.SiteID
			|| _LastMLDataSettings.InventoryID != Filter.Current.InventoryID
			|| _LastMLDataSettings.BOMID != Filter.Current.BOMID
			|| _LastMLDataSettings.RevisionID != Filter.Current.RevisionID
			|| _LastMLDataSettings.BOMMaterialID != Filter.Current.BOMMaterialID
			|| _LastMLDataSettings.EffectiveDate != Filter.Current.EffectiveDate
			|| _LastMLDataSettings.IgnoreReplenishmentSettings != Filter.Current.IgnoreReplenishmentSettings;

		public static void RollCosts(List<AMBomItem> list, GenerateCostRollupSettings filter, MultiLevelBomResults? multiLevelBomData)
		{
			var costRoll = CreateInstance<BOMCostRoll>();
			costRoll.Settings.Current.IncFixed = filter.IncFixed;
			costRoll.Settings.Current.IncMatScrp = filter.IncMatScrp;
			costRoll.Settings.Current.IgnoreMinMaxLotSizeValues = filter.IgnoreMinMaxLotSizeValues;
			costRoll.Settings.Current.UsePending = filter.UsePending;
			costRoll.Settings.Current.UpdateMaterial = false;
			costRoll.Settings.Current.SnglMlti = filter.SnglMlti;
			costRoll.Settings.Current.IgnoreReplenishmentSettings = filter.IgnoreReplenishmentSettings;
			costRoll.Settings.Current.EffectiveDate = filter.EffectiveDate;

			if (IsRunAllMultiLevel(filter) || multiLevelBomData == null || multiLevelBomData.Count == 0)
			{
				costRoll.Settings.Current.SiteID = filter.SiteID;
				costRoll.Settings.Current.ItemClassID = filter.ItemClassID;
				costRoll.Settings.Current.BOMID = filter.BOMID;
				costRoll.Settings.Current.RevisionID = filter.RevisionID;
				costRoll.Settings.Current.InventoryID = filter.InventoryID;
				// Run full normal cost roll to make sure levels are correctly set.
				costRoll.RollCosts(list);
				return;
			}

			// Else, we are only calculating the displayed levels for smaller portions or single level and levels should already be set.
			costRoll.DeleteUserCostRollData();
			var multiLevelBomResults = new MultiLevelBomResults()
			{
				IsWhereUsedResults = multiLevelBomData.IsWhereUsedResults
			};
			var index = 0;
			foreach (var bomItem in list)
			{
				var mlData = multiLevelBomData?.Find(bomItem)
					?? new MultiLevelBomResult(0, bomItem, InventoryItem.PK.Find(costRoll, bomItem.InventoryID), bomItem.SiteID == null ? null : INItemSite.PK.Find(costRoll, bomItem.InventoryID, bomItem.SiteID));
				mlData.ProcessIndex = index++;
				multiLevelBomResults.Add(mlData);
			}

			costRoll.RollCosts(multiLevelBomResults);
			costRoll.Persist();
		}

		protected static bool IsRunAllMultiLevel(GenerateCostRollupSettings f)
			=> f != null && f.SnglMlti == RollupSettings.SelectOptSM.Multi && f.InventoryID == null && f.BOMID == null && f.RevisionID == null && f.BOMMaterialID == null && f.BOMMaterialID == null;

		#region Events
		protected virtual void _(Events.RowSelected<GenerateCostRollupSettings> e)
		{
			if (e.Row?.SnglMlti == null) { return; }
			SelectedBOMs.SetProcessEnabled(e.Row.SnglMlti == RollupSettings.SelectOptSM.Sngle);
		}

		#endregion
	}

	/// <summary>
	/// Generate BOM Cost roll filter for <see cref="GenerateCostRollupProcess"/>.
	/// </summary>
	[PXCacheName("Generate Cost Roll Settings")]
	public class GenerateCostRollupSettings : PXBqlTable, IBqlTable
	{
		#region SnglMlti
		/// <inheritdoc cref="RollupSettings.SnglMlti"/>
		public abstract class snglMlti : PX.Data.BQL.BqlString.Field<snglMlti> { }

		/// <inheritdoc cref="RollupSettings.SnglMlti"/>
		[PXDBString(1, IsFixed = true)]
		[PXDefault(RollupSettings.SelectOptSM.Sngle)]
		[PXUIField(DisplayName = "Level")]
		[RollupSettings.SelectOptSM.List]
		public virtual string? SnglMlti { get; set; }
		#endregion
		#region SiteID
		/// <inheritdoc cref="RollupSettings.SiteID"/>
		public abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID> { }
		/// <inheritdoc cref="RollupSettings.SiteID"/>
		[AMSite]
		public virtual Int32? SiteID { get; set; }
		#endregion
		#region Item Class ID
		/// <inheritdoc cref="RollupSettings.ItemClassID"/>
		public abstract class itemClassID : PX.Data.BQL.BqlInt.Field<itemClassID> { }

		/// <inheritdoc cref="RollupSettings.ItemClassID"/>
		[PXDBInt]
		[PXUIField(DisplayName = "Item Class")]
		[PXDimensionSelector(INItemClass.Dimension, typeof(Search<INItemClass.itemClassID>), typeof(INItemClass.itemClassCD), DescriptionField = typeof(INItemClass.descr))]
		public virtual int? ItemClassID { get; set; }
		#endregion
		#region InventoryID
		/// <inheritdoc cref="RollupSettings.InventoryID"/>
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

		/// <inheritdoc cref="RollupSettings.InventoryID"/>
		[StockItemNoRestrict]
		public virtual Int32? InventoryID { get; set; }
		#endregion
		#region BOMID
		/// <inheritdoc cref="RollupSettings.BOMID"/>
		public abstract class bOMID : PX.Data.BQL.BqlString.Field<bOMID> { }

		/// <inheritdoc cref="RollupSettings.BOMID"/>
		[BomID]
		[BOMIDSelector]
		public virtual string? BOMID { get; set; }
		#endregion
		#region RevisionID
		/// <inheritdoc cref="RollupSettings.RevisionID"/>
		public abstract class revisionID : PX.Data.BQL.BqlString.Field<revisionID> { }

		/// <inheritdoc cref="RollupSettings.RevisionID"/>
		[RevisionIDField]
		[PXRestrictor(typeof(Where<AMBomItem.status, Equal<AMBomStatus.active>, Or<AMBomItem.status, Equal<AMBomStatus.hold>>>), Messages.BomRevisionIsArchived, typeof(AMBomItem.bOMID), typeof(AMBomItem.revisionID), CacheGlobal = true)]
		[PXSelector(typeof(Search<AMBomItem.revisionID,
				Where<AMBomItem.bOMID, Equal<Current<GenerateCostRollupSettings.bOMID>>>>)
			, typeof(AMBomItem.revisionID)
			, typeof(AMBomItem.status)
			, typeof(AMBomItem.descr)
			, typeof(AMBomItem.effStartDate)
			, typeof(AMBomItem.effEndDate)
			, DescriptionField = typeof(AMBomItem.descr))]
		public virtual string? RevisionID { get; set; }
		#endregion
		#region BOMMaterialID
		/// <inheritdoc cref="BOMMaterialID"/>
		public abstract class bOMMaterialID : PX.Data.BQL.BqlInt.Field<bOMMaterialID> { }

		/// <summary>
		/// BOM Material ID.
		/// Filter results where BOM Material ID is used on a BOM. The level of material depends on <see cref="BOMMaterialShowMultiLevel"/>.
		/// </summary>
		[StockItemNoRestrict(DisplayName = "BOM Material ID")]
		public virtual Int32? BOMMaterialID { get; set; }
		#endregion
		#region IncMatScrp
		/// <inheritdoc cref="RollupSettings.IncMatScrp"/>
		public abstract class incMatScrp : PX.Data.BQL.BqlBool.Field<incMatScrp> { }

		/// <inheritdoc cref="RollupSettings.IncMatScrp"/>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Include Material Scrap Factors")]
		public virtual Boolean? IncMatScrp { get; set; }
		#endregion
		#region IncFixed
		/// <inheritdoc cref="RollupSettings.IncFixed"/>
		public abstract class incFixed : PX.Data.BQL.BqlBool.Field<incFixed> { }

		/// <inheritdoc cref="RollupSettings.IncFixed"/>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Include Fixed Costs")]
		public virtual Boolean? IncFixed { get; set; }
		#endregion
		#region UsePending
		/// <inheritdoc cref="RollupSettings.UsePending"/>
		public abstract class usePending : PX.Data.BQL.BqlBool.Field<usePending> { }

		/// <inheritdoc cref="RollupSettings.UsePending"/>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Use Pending Standard Cost for Purchase Items")]
		public virtual Boolean? UsePending { get; set; }
		#endregion
		#region IgnoreMinMaxLotSizeValues
		/// <inheritdoc cref="RollupSettings.IgnoreMinMaxLotSizeValues"/>
		public abstract class ignoreMinMaxLotSizeValues : PX.Data.BQL.BqlBool.Field<ignoreMinMaxLotSizeValues> { }

		/// <inheritdoc cref="RollupSettings.IgnoreMinMaxLotSizeValues"/>
		[PXDBBool]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Ignore Min/Max/Lot Size Values")]
		public virtual Boolean? IgnoreMinMaxLotSizeValues { get; set; }
		#endregion
		#region IgnoreReplenishmentSettings
		/// <inheritdoc cref="RollupSettings.IgnoreReplenishmentSettings"/>
		public abstract class ignoreReplenishmentSettings : PX.Data.BQL.BqlBool.Field<ignoreReplenishmentSettings> { }

		/// <inheritdoc cref="RollupSettings.IgnoreReplenishmentSettings"/>
		[PXBool]
		[PXUnboundDefault(false)]
		[PXUIField(DisplayName = "Ignore Replenishment Source")]
		public virtual Boolean? IgnoreReplenishmentSettings { get; set; }

		#endregion
		#region EffectiveDate
		/// <inheritdoc cref="RollupSettings.EffectiveDate"/>
		public abstract class effectiveDate : PX.Data.IBqlField { }

		/// <inheritdoc cref="RollupSettings.EffectiveDate"/>
		[PXDBDate]
		[PXDefault(typeof(AccessInfo.businessDate))]
		[PXUIField(DisplayName = "Effective Date")]
		public virtual DateTime? EffectiveDate { get; set; }
		#endregion
	}

	/// <summary>
	/// Graph extension of <see cref="GenerateCostRollupProcess"/> to apply reusable business object <see cref="MultiLevelBomProcessBase{TGraph, TPrimary}"/>
	/// </summary>
	public class GenerateCostRollupProcessMultiLevelExt : MultiLevelBomProcessBase<GenerateCostRollupProcess, GenerateCostRollupSettings>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>();

		public override MultiLevelBomProcessFilter GetDefaultFilter
		{
			get
			{
				var filter = base.GetDefaultFilter;
				filter.ExcludedBomStatuses = new List<string> { AMBomStatus.Archived, AMBomStatus.Hold };
				return filter;
			}
		}

		public virtual MultiLevelBomResults GetMultiLevelData(GenerateCostRollupSettings costRollSettings)
			=> GetMultiLevelBomResults(ConvertToMultiLevelBomProcessFilter(costRollSettings));

		protected virtual MultiLevelBomProcessFilter ConvertToMultiLevelBomProcessFilter(GenerateCostRollupSettings costRollSettings)
		{
			var multiLevelFilter = GetDefaultFilter;
			if (costRollSettings == null) { return multiLevelFilter; }

			multiLevelFilter.IsSingleLevel = costRollSettings.SnglMlti != RollupSettings.SelectOptSM.Multi;
			multiLevelFilter.ItemClassID = costRollSettings.ItemClassID;
			multiLevelFilter.SiteID = costRollSettings.SiteID;
			multiLevelFilter.InventoryID = costRollSettings.InventoryID;
			multiLevelFilter.BOMID = costRollSettings.BOMID;
			multiLevelFilter.RevisionID = costRollSettings.RevisionID;
			multiLevelFilter.IgnoreReplenishmentSettings = costRollSettings.IgnoreReplenishmentSettings == true;
			multiLevelFilter.MaterialInventoryID = costRollSettings.BOMMaterialID;
			multiLevelFilter.EffectiveDate = costRollSettings.EffectiveDate;
			multiLevelFilter.IncludeSubAssemblyItemSite = true;

			if (!string.IsNullOrWhiteSpace(multiLevelFilter.BOMID))
			{
				multiLevelFilter.ExcludedBomStatuses = new List<string> { AMBomStatus.Archived };
			}

			multiLevelFilter.IncludeItemCost = true;
			multiLevelFilter.IsSingleLevel = DoesFilterRequireMulti(costRollSettings) ? true : multiLevelFilter.IsSingleLevel;
			return multiLevelFilter;
		}

		protected virtual bool DoesFilterRequireMulti(GenerateCostRollupSettings f)
			=> f.ItemClassID == null && f.InventoryID == null && f.BOMID == null && f.RevisionID == null && f.BOMMaterialID == null;
	}
}
