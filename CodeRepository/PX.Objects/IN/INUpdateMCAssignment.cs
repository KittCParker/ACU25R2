using System;
using System.Collections;
using System.Collections.Generic;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.GL.FinPeriods;
using PX.Objects.GL.FinPeriods.TableDefinition;

namespace PX.Objects.IN
{
	#region Update Settings

	[Serializable]
	public partial class UpdateMCAssignmentSettings : PXBqlTable, PX.Data.IBqlTable  // MC = MovementClass
	{
		#region Action
		public abstract class action : BqlString.Field<action>
		{
			public const string CalculateMC = nameof(CalculateMC);
			public const string CalculateAndUpdateMC = nameof(CalculateAndUpdateMC);

			public class ListAttribute : PXStringListAttribute
			{
				public ListAttribute() : base(
					new[] {
						Pair(CalculateMC, Messages.CalculateMC),
						Pair(CalculateAndUpdateMC, Messages.CalculateAndUpdateMC),
					})
				{ }
			}

			public class calculateMC : BqlString.Constant<calculateMC>
			{
				public calculateMC() : base(CalculateMC) { }
			}

			public class calculateAndUpdateMC : BqlString.Constant<calculateAndUpdateMC>
			{
				public calculateAndUpdateMC() : base(CalculateAndUpdateMC) { }
			}
		}
		// Acuminator disable once PX1007 NoXmlCommentForPublicEntityOrDacProperty to be documented later
		[PXString]
		[action.List]
		[PXUnboundDefault(action.CalculateMC)]
		[PXUIField(DisplayName = "Action")]
		public virtual string Action { get; set; }
		#endregion

		#region SiteID
		public abstract class siteID : BqlInt.Field<siteID> { }
		// Acuminator disable once PX1007 NoXmlCommentForPublicEntityOrDacProperty to be documented later
		[Site(Required = true)]
		public virtual Int32? SiteID { get; set; }
		#endregion

		#region EndFinPeriodID
		public abstract class endFinPeriodID : BqlString.Field<endFinPeriodID> { }
		// Acuminator disable once PX1007 NoXmlCommentForPublicEntityOrDacProperty to be documented later
		[AnyPeriodFilterable()]
		[PXUIField(DisplayName = "End Period")]
		[PXDefault(typeof(
			Search<FinPeriod.finPeriodID,
			Where<FinPeriod.organizationID, Equal<FinPeriod.organizationID.masterValue>,
				And<FinPeriod.startDate, LessEqual<Current<AccessInfo.businessDate>>>>,
			OrderBy<Desc<FinPeriod.startDate, Desc<FinPeriod.finPeriodID>>>>
			))]
		public virtual String EndFinPeriodID { get; set; }
		#endregion

		#region StartDateForAvailableQuantity

		public abstract class startDateForAvailableQuantity : PX.Data.BQL.BqlDateTime.Field<startDateForAvailableQuantity> { }
		// Acuminator disable once PX1007 NoXmlCommentForPublicEntityOrDacProperty to be documented later
		[PXDBDate()]
		public virtual DateTime? StartDateForAvailableQuantity { get; set; }

		#endregion

		#region PenultimateFinPeriodID
		public abstract class penultimateFinPeriodID : BqlString.Field<penultimateFinPeriodID> { }
		/// <summary>
		/// A period before the last period to find transactions that were created during the last period.
		/// </summary>
		[PXString]
		public virtual String PenultimateFinPeriodID { get; set; }
		#endregion

		#region ItemClassID
		public abstract class itemClassID : BqlInt.Field<itemClassID> { }
		// Acuminator disable once PX1007 NoXmlCommentForPublicEntityOrDacProperty to be documented later
		[PXDBInt]
		[PXUIField(DisplayName = "Item Class")]
		[PXDimensionSelector(INItemClass.Dimension,
			typeof(Search<INItemClass.itemClassID, Where<INItemClass.stkItem.IsEqual<True>>>),
			typeof(INItemClass.itemClassCD),
			DescriptionField = typeof(INItemClass.descr), CacheGlobal = true)]
		public virtual int? ItemClassID { get; set; }
		#endregion

		#region InventoryID
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }
		// Acuminator disable once PX1007 NoXmlCommentForPublicEntityOrDacProperty to be documented later
		[AnyInventory(typeof(
			SelectFrom<InventoryItem>
			.Where<
				Match<AccessInfo.userName.FromCurrent>
				.And<InventoryItem.stkItem.IsEqual<True>>
				.And<
					itemClassID.FromCurrent.IsNull
					.Or<InventoryItem.itemClassID.IsEqual<itemClassID.FromCurrent>>>>
			.SearchFor<InventoryItem.inventoryID>),
			typeof(InventoryItem.inventoryCD), typeof(InventoryItem.descr))]
		public virtual int? InventoryID { get; set; }
		#endregion
	}

	#endregion

	#region UpdateResult
	[PXProjection(typeof(
		Select2<INItemSite,
		InnerJoin<InventoryItem,
		On<
			InventoryItem.inventoryID, Equal<INItemSite.inventoryID>,
			And<InventoryItem.stkItem, Equal<boolTrue>>>>,
		Where<INItemSite.siteID, Equal<CurrentValue<UpdateMCAssignmentSettings.siteID>>>>))]
	[PXHidden]
	public partial class UpdateMCAssignmentResult : PXBqlTable, PX.Data.IBqlTable
	{
		#region Selected
		/// <inheritdoc cref="Selected"/>
		public abstract class selected : BqlBool.Field<selected> { }

		/// <summary>
		/// A Boolean value that indicates (if set to <see langword="true"/>) that the record is selected for
		/// processing by a user.
		/// </summary>
		[PXBool]
		[PXUnboundDefault(false)]
		[PXUIField(DisplayName = "Selected")]
		public virtual bool? Selected {	get; set; }
		#endregion
		#region InventoryID
		public abstract class inventoryID : BqlInt.Field<inventoryID> { }
		[Inventory(IsKey = true, DisplayName = "Inventory ID", BqlField = typeof(INItemSite.inventoryID))]
		public virtual Int32? InventoryID {	get; set; }
		#endregion
		#region ItemClassID
		public abstract class itemClassID : BqlInt.Field<itemClassID> { }
		[PXDBInt(BqlField = typeof(InventoryItem.itemClassID))]
		public virtual int? ItemClassID { get; set; }
		#endregion
		#region Descr
		public abstract class descr : BqlString.Field<descr> { }
		[PXDBString(Common.Constants.TranDescLength, IsUnicode = true, BqlField = typeof(InventoryItem.descr))]
		[PXUIField(DisplayName = "Description")]
		public virtual String Descr	{ get; set;	}
		#endregion
		#region OldMC
		public abstract class oldMC : BqlString.Field<oldMC> { }

		/// <summary>
		/// Current movement class for an Inventory Item in a Warehouse.
		/// </summary>
		[PXDBString(1, BqlField = typeof(INItemSite.movementClassID))]
		[PXUIField(DisplayName = "Current Movement Class")]
		[PXSelector(typeof(Search<INMovementClass.movementClassID>), DescriptionField = typeof(INMovementClass.descr))]
		public virtual String OldMC	{ get; set;	}
		#endregion
		#region MCFixed
		public abstract class mCFixed : BqlBool.Field<mCFixed> { }

		/// <summary>
		/// Indicates (if set to <see langword="true"/>) that movement class will not be changed when movement class assignments are updated.
		/// </summary>
		[PXDBBool(BqlField = typeof(INItemSite.movementClassIsFixed))]
		[PXUIField(DisplayName = "Fixed")]
		public virtual bool? MCFixed { get;	set; }
		#endregion
		#region NewMC
		public abstract class newMC : BqlString.Field<newMC> { }

		/// <summary>
		/// Preview of a Movement class that was calculated earlier and most likely would be stored as current value after update.
		/// </summary>
		[PXString(1)]
		[PXDBCalced(typeof(
			Switch<
				Case<
					Where<INItemSite.movementClassIsFixed, Equal<True>>,
					INItemSite.movementClassID,
				Case<
					Where<
						CurrentValue<UpdateMCAssignmentSettings.endFinPeriodID>, Equal<INItemSite.pendingMovementClassPeriodID>,
						And<DateDiff<INItemSite.pendingMovementClassUpdateDate, CurrentValue<AccessInfo.businessDate>, DateDiff.day>, Equal<int0>>>,
					INItemSite.pendingMovementClassID>>,
			Null>),
			typeof(String))]
		[PXUIField(DisplayName = "Projected Movement Class")]
		[PXSelector(typeof(Search<INMovementClass.movementClassID>), DescriptionField = typeof(INMovementClass.descr))]
		public virtual String NewMC	{ get; set;	}
		#endregion
	}
	#endregion

	[PX.Objects.GL.TableAndChartDashboardType]
	public class INUpdateMCAssignment : PXGraph<INUpdateMCAssignment>, PXImportAttribute.IPXPrepareItems, PXImportAttribute.IPXProcess
	{
		public PXCancel<UpdateMCAssignmentSettings> Cancel;
		public PXFilter<UpdateMCAssignmentSettings> UpdateSettings;

		[PXFilterable]
		public PXFilteredProcessingOrderBy<UpdateMCAssignmentResult, UpdateMCAssignmentSettings, OrderBy<Asc<UpdateMCAssignmentResult.inventoryID>>> ResultPreview;
		protected virtual IEnumerable resultPreview() => GetMCAssignments();

		public PXSelect<INItemSite> itemsite;
		public PXSetup<INSetup>	INSetup;

		[InjectDependency]
		public IFinPeriodRepository FinPeriodRepository { get; set; }

		public INUpdateMCAssignment()
		{
			ResultPreview.Cache.AllowInsert = false;
			ResultPreview.Cache.AllowDelete = false;
			ResultPreview.Cache.AllowUpdate = true;

			ResultPreview.SetSelected<UpdateMCAssignmentResult.selected>();
		}

		protected string CalculateNewMCAssignment(INItemSite currentItemSite)
		{
			if (currentItemSite.MovementClassIsFixed == true)
			{
				return currentItemSite.MovementClassID;
			}

			PXSelectBase<INItemSiteHistDay> cmd1 = new
				PXSelectJoinGroupBy<INItemSiteHistDay,
				InnerJoin<INItemSiteHistByLastDayInPeriod,
					On<
						INItemSiteHistDay.inventoryID, Equal<INItemSiteHistByLastDayInPeriod.inventoryID>,
						And<INItemSiteHistDay.siteID, Equal<INItemSiteHistByLastDayInPeriod.siteID>,
						And<INItemSiteHistDay.subItemID, Equal<INItemSiteHistByLastDayInPeriod.subItemID>,
						And<INItemSiteHistDay.locationID, Equal<INItemSiteHistByLastDayInPeriod.locationID>,
						And<INItemSiteHistDay.sDate, Equal<INItemSiteHistByLastDayInPeriod.lastActivityDate>>>>>>>,
				Where<
					INItemSiteHistDay.siteID, Equal<Current<UpdateMCAssignmentSettings.siteID>>,
					And<INItemSiteHistDay.inventoryID, Equal<Required<INItemSiteHistDay.inventoryID>>,
					And<INItemSiteHistByLastDayInPeriod.finPeriodID, LessEqual<Current<UpdateMCAssignmentSettings.endFinPeriodID>>,
					And<
						Where<Current<UpdateMCAssignmentSettings.startDateForAvailableQuantity>, IsNull,
						Or<INItemSiteHistDay.sDate, Greater<Current<UpdateMCAssignmentSettings.startDateForAvailableQuantity>>>>>>>>,
				Aggregate<
					Sum<INItemSiteHistDay.endQty,
					Count<INItemSiteHistByLastDayInPeriod.finPeriodID>>>>(this);

			decimal tranYtdQty = 0m;

			PXResult<INItemSiteHistDay> ihYtdQty = cmd1.Select(currentItemSite.InventoryID);
			var itemHistTranYtdQty = (INItemSiteHistDay)ihYtdQty;

			if (ihYtdQty.RowCount != 0)
			{
				tranYtdQty += (itemHistTranYtdQty.EndQty ?? 0m) / ihYtdQty.RowCount.Value;
			}

			PXSelectBase<INItemSiteHistDay> cmd2 = new
				PXSelectJoinGroupBy<INItemSiteHistDay,
				InnerJoin<MasterFinPeriod,
					On<
						MasterFinPeriod.startDate, LessEqual<INItemSiteHistDay.sDate>,
						And<INItemSiteHistDay.sDate, Less<MasterFinPeriod.endDate>>>>,
				Where<
					INItemSiteHistDay.siteID, Equal<Current<UpdateMCAssignmentSettings.siteID>>,
					And<INItemSiteHistDay.inventoryID, Equal<Required<INItemCostHist.inventoryID>>,
					And<MasterFinPeriod.finPeriodID, LessEqual<Current<UpdateMCAssignmentSettings.endFinPeriodID>>,
					And<
						Where<Current<UpdateMCAssignmentSettings.penultimateFinPeriodID>, IsNull,
						Or<MasterFinPeriod.finPeriodID, Greater<Current<UpdateMCAssignmentSettings.penultimateFinPeriodID>>>>>>>>,
				Aggregate<
					Sum<INItemSiteHistDay.qtySales,
					Count<MasterFinPeriod.finPeriodID>>>>(this);

			decimal tranPtdQtySales = 0m;

			PXResult<INItemSiteHistDay> ihPtdQtySales = cmd2.Select(currentItemSite.InventoryID);
			INItemSiteHistDay itemHistTranPtdQtySales = (INItemSiteHistDay)ihPtdQtySales;

			if (ihPtdQtySales.RowCount != 0)
			{
				tranPtdQtySales += (itemHistTranPtdQtySales.QtySales ?? 0m) / ihPtdQtySales.RowCount.Value;
			}

			if (tranYtdQty != 0m || tranPtdQtySales != 0m)
			{
				decimal radio = MovementToStockRatio(tranYtdQty, tranPtdQtySales);

				PXSelectBase<INMovementClass> cmd3 = new
					PXSelectReadonly<INMovementClass,
					Where<INMovementClass.maxTurnoverPct, GreaterEqual<Required<INMovementClass.maxTurnoverPct>>>,
					OrderBy<Asc<INMovementClass.maxTurnoverPct>>>(this);

				INMovementClass movementClass = (INMovementClass)cmd3.Select(radio);
				return movementClass?.MovementClassID;
			}
			return null;
		}

		protected virtual IEnumerable GetMCAssignments()
		{
			UpdateMCAssignmentSettings us = UpdateSettings.Current;

			var list = new PXDelegateResult();

			if (us?.SiteID == null || us?.EndFinPeriodID == null) { return list; } //empty

			var cmd = this.ResultPreview.View.BqlSelect;

			var parameters = new List<object>();
			cmd = AppendFilter(cmd, parameters, us);

			int totalRows = 0;

			int startRow = PXView.StartRow;

			var view = new PXView(this, ResultPreview.View.IsReadOnly, cmd);
			var rows = view.Select(PXView.Currents, parameters.ToArray(), PXView.Searches, PXView.SortColumns,
				PXView.Descendings, PXView.Filters, ref startRow, PXView.MaximumRows, ref totalRows);

			PXView.StartRow = 0;
			return rows;
		}

		public virtual BqlCommand AppendFilter(BqlCommand cmd, IList<object> parameters, UpdateMCAssignmentSettings filter)
		{
			if (filter.ItemClassID != null)
			{
				cmd = cmd.WhereAnd<Where<UpdateMCAssignmentResult.itemClassID.IsEqual<@P.AsInt>>>();
				parameters.Add(filter.ItemClassID);
			}

			return cmd;
		}


		#region Misc.

		// common code to be called from sorting delegate both for a and b parts of comparison
		private static decimal MovementToStockRatio(decimal stockYtdQty, decimal salesByPeriod)
		{
			if (stockYtdQty < 0m) { stockYtdQty = 0m; }
			decimal ratio;
			if (salesByPeriod == 0m && stockYtdQty != 0m)
			{
				ratio = 0m;
			}
			else
			{
				if (stockYtdQty == 0m)
				{
					ratio = decimal.MaxValue;
				}
				else
				{
					ratio = salesByPeriod  * 100 / stockYtdQty;
				}
			}
			return ratio;
		}

		#endregion Misc.

		public virtual void _(Events.RowSelected<UpdateMCAssignmentSettings> e)
		{
			UpdateMCAssignmentSettings filter = e.Row;
			ResultPreview.SetProcessDelegate((INUpdateMCAssignment graph, UpdateMCAssignmentResult item) =>
			{
				var newFilter = graph.UpdateSettings.Current;
				graph.UpdateSettings.Cache.RestoreCopy(newFilter, filter);

				switch(newFilter.Action)
				{
					case UpdateMCAssignmentSettings.action.CalculateMC:
						{
							graph.SetNewMCAssignment(item);
							graph.Actions.PressSave();
							break;
						}
					case UpdateMCAssignmentSettings.action.CalculateAndUpdateMC:
						{
							graph.SetNewMCAssignment(item);
							graph.UpdateMCAssignment(item);
							graph.Actions.PressSave();
							break;
						}
					default:
						throw new NotImplementedException();
				}
			});
		}

		/// <summary>
		/// Calculates and sets new projected movement class for an inventory item in a warehouse for selected financial period.
		/// </summary>
		protected virtual void SetNewMCAssignment(UpdateMCAssignmentResult item)
		{
			var currentItemSite = INItemSite.PK.Find(this, item.InventoryID, UpdateSettings.Current.SiteID, PKFindOptions.IncludeDirty);
			var newMCAssignment = this.CalculateNewMCAssignment(currentItemSite);
			
			currentItemSite.PendingMovementClassID = newMCAssignment;
			currentItemSite.PendingMovementClassPeriodID = UpdateSettings.Current.EndFinPeriodID;
			currentItemSite.PendingMovementClassUpdateDate = Accessinfo.BusinessDate;
			itemsite.Update(currentItemSite);

			item.NewMC = currentItemSite.PendingMovementClassID;
			ResultPreview.Update(item);
		}

		/// <summary>
		/// Saves projected movement class as current movement class for an inventory item in a warehouse.
		/// </summary>
		protected virtual void UpdateMCAssignment(UpdateMCAssignmentResult item)
		{
			var currentItemSite = INItemSite.PK.Find(this, item.InventoryID, UpdateSettings.Current.SiteID, PKFindOptions.IncludeDirty);

			currentItemSite.MovementClassID = currentItemSite.PendingMovementClassID;
			itemsite.Update(currentItemSite);

			item.OldMC = currentItemSite.MovementClassID;
			ResultPreview.Update(item);
		}

		public virtual void _(Events.RowUpdated<UpdateMCAssignmentSettings> e)
		{
			UpdateMCAssignmentSettings row = e.Row;
			UpdateMCAssignmentSettings oldRow = e.OldRow;
			if (row != null && oldRow != null && !UpdateSettings.Cache.ObjectsEqual<UpdateMCAssignmentSettings.siteID, UpdateMCAssignmentSettings.endFinPeriodID>(row, oldRow))
			{
				ResultPreview.Cache.Clear();
				ResultPreview.Cache.ClearQueryCache();
			}
		}

		protected virtual void _(Events.FieldDefaulting<UpdateMCAssignmentSettings, UpdateMCAssignmentSettings.startDateForAvailableQuantity> e)
		{
			if (e?.Row?.EndFinPeriodID == null) return;

			// it doesn't have to be 12 months, it's 12 periods
			const int periodsOffset = -12;
			e.NewValue = FinPeriodRepository.FindOffsetPeriod(e.Row.EndFinPeriodID, periodsOffset, FinPeriod.organizationID.MasterValue)?.EndDate;
		}

		protected virtual void _(Events.FieldDefaulting<UpdateMCAssignmentSettings, UpdateMCAssignmentSettings.penultimateFinPeriodID> e)
		{
			if (e?.Row?.EndFinPeriodID == null) return;

			// it doesn't have to be 1 month, it's 1 period
			const int periodsOffset = -1;
			e.NewValue = FinPeriodRepository.FindOffsetPeriod(e.Row.EndFinPeriodID, periodsOffset, FinPeriod.organizationID.MasterValue)?.FinPeriodID;
		}

		public virtual void _(Events.FieldUpdated<UpdateMCAssignmentSettings, UpdateMCAssignmentSettings.endFinPeriodID> e)
		{
			if (e.Row != null && e.OldValue != e.NewValue)
			{
				e.Cache.SetDefaultExt<UpdateMCAssignmentSettings.startDateForAvailableQuantity>(e.Row);
				e.Cache.SetDefaultExt<UpdateMCAssignmentSettings.penultimateFinPeriodID>(e.Row);
			}
		}

		#region PXImportAttribute.IPXPrepareItems and PXImportAttribute.IPXProcess implementations
		public virtual bool PrepareImportRow(string viewName, IDictionary keys, IDictionary values) => true;

		public virtual bool RowImporting(string viewName, object row) => row == null;

		public virtual bool RowImported(string viewName, object row, object oldRow) => oldRow == null;

		public virtual void PrepareItems(string viewName, IEnumerable items) { }

		public virtual void ImportDone(PXImportAttribute.ImportMode.Value mode) { }
		#endregion
	}
}
