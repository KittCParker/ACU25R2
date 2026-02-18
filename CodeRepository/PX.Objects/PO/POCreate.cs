using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;

using PX.Objects.AP;
using PX.Objects.AP.MigrationMode;
using PX.Objects.CM;
using PX.Objects.CR;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.TM;

namespace PX.Objects.PO
{
	using CRLocation = CR.Standalone.Location;

	/// <summary>
	/// A graph that manages the creation of purchase orders.
	/// </summary>
	[TableAndChartDashboardType]
	public class POCreate : PXGraph<POCreate>
	{
		public POCreate()
		{
			APSetupNoMigrationMode.EnsureMigrationModeDisabled(this);

			FixedDemand.Cache.AdjustUIReadonly()
				.ForAllFields(a => a.Enabled = false)
				.For<POFixedDemand.selected>(a => a.Enabled = true)
				.SameFor<POFixedDemand.pOSiteID>()
				.SameFor<POFixedDemand.vendorID>()
				.SameFor<POFixedDemand.vendorLocationID>();

			PXUIFieldAttribute.SetDisplayName<InventoryItem.descr>(this.Caches<InventoryItem>(), Messages.InventoryItemDescr);
			PXUIFieldAttribute.SetDisplayName<INSite.descr>(this.Caches<INSite>(), Messages.SiteDescr);
			PXUIFieldAttribute.SetDisplayName<Vendor.acctName>(this.Caches<Vendor>(), Messages.VendorAcctName);
		}

		#region Default Actions
		public PXCancel<POCreateFilter> Cancel;
		#endregion

		#region Views
		public PXFilter<POCreateFilter> Filter;
		protected virtual IEnumerable filter()
		{
			yield return CalculateTotals(Filter.Current);
		}

		[PXFilterable]
		public
			SelectFrom<POFixedDemand>.
			LeftJoin<Vendor>.On<Vendor.bAccountID.IsEqual<POFixedDemand.vendorID>>.
			LeftJoin<POVendorInventory>.On<POVendorInventory.recordID.IsEqual<POFixedDemand.priceRecordID>>.
			LeftJoin<CRLocation>.On<
				CRLocation.bAccountID.IsEqual<POFixedDemand.vendorID>.
				And<CRLocation.locationID.IsEqual<POFixedDemand.vendorLocationID>>>.
			Where<
				POFixedDemand.planQty.IsNotEqual<decimal0>.
				And<
					POCreateFilter.itemClassCDWildcard.FromCurrent.IsNull.
					Or<POFixedDemand.itemClassCD.IsLike<POCreateFilter.itemClassCDWildcard.FromCurrent>>>.
				And<
					POCreateFilter.inventoryID.FromCurrent.IsNull.
					Or<POFixedDemand.inventoryID.IsEqual<POCreateFilter.inventoryID.FromCurrent>>>.
				And<
					POCreateFilter.siteID.FromCurrent.IsNull.
					Or<POFixedDemand.siteID.IsEqual<POCreateFilter.siteID.FromCurrent>>>.
				And<
					POCreateFilter.requestedOnDate.FromCurrent.IsNull.
					Or<POFixedDemand.planDate.IsLessEqual<POCreateFilter.requestedOnDate.FromCurrent>>>.
				And<
					POCreateFilter.vendorID.FromCurrent.IsNull.
					Or<POFixedDemand.vendorID.IsEqual<POCreateFilter.vendorID.FromCurrent>>>>.
			OrderBy<POFixedDemand.inventoryID.Asc>.
			ProcessingView.FilteredBy<POCreateFilter> FixedDemand;
		protected virtual IEnumerable fixedDemand()
		{
			PXResultset<POFixedDemand> fixedDemands = SelectFromFixedDemandView();
			return EnumerateAndPrepareFixedDemands(fixedDemands);
		}

		#region Views Helpers
		protected virtual POCreateFilter CalculateTotals(POCreateFilter filter)
		{
			var (orderVolume, orderWeight, orderTotal, orderQty) = (0m, 0m, 0m, 0m);
			foreach (POFixedDemand demand in FixedDemand.Cache.Updated)
				if (demand.Selected == true)
				{
					orderVolume += demand.ExtVolume ?? 0m;
					orderWeight += demand.ExtWeight ?? 0m;
					orderTotal += demand.ExtCost ?? 0m;
					orderQty += demand.OrderQty ?? 0m;
				}

			filter.OrderVolume = orderVolume;
			filter.OrderWeight = orderWeight;
			filter.OrderTotal = orderTotal;
			filter.OrderQty = orderQty;

			return filter;
		}

		protected virtual PXResultset<POFixedDemand> SelectFromFixedDemandView()
		{
			PXView query = new(this, false, FixedDemand.View.BqlSelect);
			object[] parameters = null;

			if (PXView.MaximumRows == 1 && PXView.SortColumns != null && PXView.Searches != null
				&& Array.FindIndex(PXView.SortColumns,
					s => s.Equals(nameof(POFixedDemand.planID), StringComparison.OrdinalIgnoreCase))
					is int planIDIndex
				&& planIDIndex >= 0
				&& PXView.Searches[planIDIndex] != null)
			{
				long planID = Convert.ToInt64(PXView.Searches[planIDIndex]);
				query.WhereAnd<Where<POFixedDemand.planID.IsEqual<@P.AsLong>>>();
				parameters = parameters.Append(planID);
			}

			var (startRow, totalRows) = (PXView.StartRow, 0);
			PXResultset<POFixedDemand> fixedDemands = new();
			using (new PXFieldScope(query, GetFixedDemandFieldScope()))
			{
				foreach (PXResult<POFixedDemand> demand in query.Select(
					PXView.Currents, parameters, PXView.Searches,
					PXView.SortColumns, PXView.Descendings, PXView.Filters,
					ref startRow, PXView.MaximumRows, ref totalRows))
				{
					fixedDemands.Add(demand);
				}
			}

			PXView.StartRow = 0;

			return fixedDemands;
		}

		protected virtual IEnumerable<Type> GetFixedDemandFieldScope()
		{
			return new[]
			{
				typeof(POFixedDemand),

				typeof(Vendor.bAccountID),
				typeof(Vendor.curyID),
				typeof(Vendor.termsID),

				typeof(POVendorInventory.recordID),
				typeof(POVendorInventory.lastPrice),
				typeof(POVendorInventory.addLeadTimeDays),

				typeof(CRLocation.locationID),
				typeof(CRLocation.vLeadTime),
				typeof(CRLocation.vCarrierID),
			};
		}

		/// <summary>
		/// Enumerates the and prepares fixed demands for the view delegate. This is an extension point used by Lexware PriceUnit customization.
		/// </summary>
		/// <param name="fixedDemands">The fixed demands.</param>
		/// <returns/>
		protected virtual IEnumerable EnumerateAndPrepareFixedDemands(PXResultset<POFixedDemand> fixedDemands)
		{
			foreach (PXResult<POFixedDemand> rec in fixedDemands)
			{
				var demand = PXResult.Unwrap<POFixedDemand>(rec);
				if (FixedDemand.Locate(demand) is POFixedDemand cached && FixedDemand.Cache.GetStatus(cached).IsIn(PXEntryStatus.Held, PXEntryStatus.Updated)) // only already prepared records
				{
					FixedDemand.Cache.RestoreCopy(demand, cached);
				}
				else
				{
					EnumerateAndPrepareFixedDemandRow(rec);
					FixedDemand.Cache.SetStatus(demand, PXEntryStatus.Held); // It's necessary because we use PXFieldScope and the platform doesn't add the rows to the cache.
				}

				yield return rec;
			}
		}

		protected virtual void EnumerateAndPrepareFixedDemandRow(PXResult<POFixedDemand> record)
		{
			var demand = PXResult.Unwrap<POFixedDemand>(record);
			var vendor = PXResult.Unwrap<Vendor>(record);

			demand.CuryID ??= vendor.CuryID;

			if (demand.EffPrice == null)
				RecalculateEffPrice(demand,
					vid => vendor,
					viid => PXResult.Unwrap<POVendorInventory>(record));

			demand.SorterString = GetSorterString(record);
		}
		#endregion
		#endregion

		#region Custom Actions
		public PXAction<POCreateFilter> viewDocument;
		[PXEditDetailButton, PXUIField(DisplayName = "", MapEnableRights = PXCacheRights.Select)]
		public virtual IEnumerable ViewDocument(PXAdapter adapter)
		{
			if (FixedDemand.Current?.RefNoteID is Guid refNoteID)
				TryRedirectToRelatedDocument(refNoteID);

			return adapter.Get();
		}

		public PXAction<POCreateFilter> inventorySummary;
		[PXUIField(DisplayName = "Inventory Summary", MapEnableRights = PXCacheRights.Select)]
		[PXButton(VisibleOnProcessingResults = true)]
		public virtual IEnumerable InventorySummary(PXAdapter adapter)
		{
			POFixedDemand line = FixedDemand.Current;
			if (line == null)
				return adapter.Get();

			InventoryItem item = InventoryItem.PK.Find(this, line.InventoryID);
			if (item != null && item.StkItem == true)
			{
				INSubItem sbitem = (INSubItem)PXSelectorAttribute.Select<POFixedDemand.subItemID>(FixedDemand.Cache, line);
				InventorySummaryEnq.Redirect(item.InventoryID, sbitem?.SubItemCD, line.SiteID, line.LocationID);
			}
			return adapter.Get();
		}
		#endregion

		#region Event Handlers
		#region POCreateFilter
		protected virtual void _(Events.RowSelected<POCreateFilter> e)
		{
			POCreateFilter filter = Filter.Current;

			if (filter == null)
				return;

			FixedDemand.SetProcessDelegate((List<POFixedDemand> list) =>
			{
				POCreate graphPOCreate = PXGraph.CreateInstance<POCreate>();

				//graphPOCreate.Filter.Cache.RestoreCopy(graphPOCreate.Filter.Current, filter);
				// it seems that it was needed only for the GetSpecialOrderCurrencyError,
				// but the branchID is passed to the processing method

				// Acuminator disable once PX1086 SetupNotEnteredExceptionInLongRunOperation Legacy
				graphPOCreate.CreateProc(list, filter);
			});

			PXUIFieldAttribute.SetVisible<POLine.orderNbr>(this.Caches<POLine>(), null, PXLongOperation.GetStatus(this.UID).IsIn(PXLongRunStatus.Completed, PXLongRunStatus.Aborted));
			PXUIFieldAttribute.SetVisible<POCreateFilter.orderTotal>(e.Cache, null, filter.VendorID != null);
		}
		#endregion

		#region POFixedDemand
		protected virtual void _(Events.RowUpdated<POFixedDemand> e)
		{
			if (e.Row != null && e.Row.Selected != true && e.Row.Selected == e.OldRow.Selected)
				e.Row.Selected = true;
		}

		protected virtual void _(Events.RowSelected<POFixedDemand> e)
		{
			if (e.Row == null)
				return;

			e.Cache.AdjustUI(e.Row)
				.For<POFixedDemand.orderQty>(ui => ui.Enabled = e.Row.PlanType == INPlanConstants.Plan90)
				.SameFor<POFixedDemand.fixedSource>()
				.For<POFixedDemand.sourceSiteID>(ui => ui.Enabled = e.Row.FixedSource == INReplenishmentSource.Transfer)
				.For<POFixedDemand.pOSiteID>(ui => ui.Enabled = e.Row.FixedSource == INReplenishmentSource.Purchased)
				.SameFor<POFixedDemand.vendorID>()
				.SameFor<POFixedDemand.vendorLocationID>();
		}

		protected virtual void _(Events.FieldDefaulting<POFixedDemand, POFixedDemand.vendorLocationID, int?> e)
		{
			if (e.Row != null)
			{
				e.Cancel = true;
				e.NewValue =
					POItemCostManager.FetchLocation(
						this,
						e.Row.VendorID,
						e.Row.InventoryID,
						e.Row.SubItemID,
						e.Row.SiteID);
			}
		}

		protected virtual void _(Events.FieldVerifying<POFixedDemand, POFixedDemand.orderQty, decimal?> e)
		{
			if (e.Row != null && e.Row.PlanUnitQty < e.NewValue)
			{
				e.NewValue = e.Row.PlanUnitQty;
				e.Cache.RaiseExceptionHandling<POFixedDemand.orderQty>(e.Row, null,
					new PXSetPropertyException<POFixedDemand.orderQty>(Messages.POOrderQtyValidation, PXErrorLevel.Warning));
			}
		}

		protected virtual void _(Events.FieldUpdated<POFixedDemand, POFixedDemand.priceRecordID, int?> e)
		{
			if (e.Row != null && Filter.Current != null)
				RecalculateEffPrice(e.Row,
					vid => Vendor.PK.Find(this, vid),
					viid => POVendorInventory.PK.Find(this, viid));
		}
		#endregion
		#endregion

		protected virtual string GetSorterString(PXResult<POFixedDemand> record) => String.Empty;

		protected virtual void TryRedirectToRelatedDocument(Guid? refNoteID) { }

		protected virtual void RecalculateEffPrice(POFixedDemand demand, Func<int?, Vendor> getVendor, Func<int?, POVendorInventory> getVendorInventory)
		{
			if (Filter.Current.PurchDate != null && demand.InventoryID != null && demand.DemandUOM != null)
			{
				if (demand.VendorID != null && getVendor(demand.VendorID) is { } vendor && vendor.CuryID != null)
				{
					demand.EffPrice = APVendorPriceMaint.CalculateCuryUnitCost(
						FixedDemand.Cache,
						demand.VendorID,
						demand.VendorLocationID,
						demand.InventoryID,
						demand.SiteID,
						vendor.CuryID,
						demand.DemandUOM,
						demand.OrderQty,
						Filter.Current.PurchDate.Value,
						currentUnitCost: 0m);
				}
			}

			if (demand.PriceRecordID != null && getVendorInventory(demand.PriceRecordID) is { } price)
			{
				demand.EffPrice ??= price.LastPrice ?? 0m;
				demand.AddLeadTimeDays = price.AddLeadTimeDays ?? 0;
			}
			else
			{
				demand.EffPrice ??= 0m;
				demand.AddLeadTimeDays = 0;
			}

			demand.ExtCost = demand.OrderQty * demand.EffPrice;
		}

		[Obsolete("Use the version that accepts the POCreateFilter DAC", true)]
		public virtual void CreateProc(List<POFixedDemand> demands, DateTime? orderDate, bool particularSalesOrder, int? branchID = null)
		{
			CreateProc(demands, new POCreateFilter { PurchDate = orderDate, BranchID = branchID });
		}
		public virtual void CreateProc(List<POFixedDemand> demands, POCreateFilter processingSettings)
		{
			if (CreatePOOrders(demands, processingSettings) is PXRedirectRequiredException poredirect)
				throw poredirect;
		}

		[Obsolete("Use the version that accepts the POCreateFilter DAC", true)]
		public virtual PXRedirectRequiredException CreatePOOrders(List<POFixedDemand> demands, DateTime? orderDate, bool particularSalesOrder, int? branchID = null)
		{
			return CreatePOOrders(demands, new POCreateFilter { PurchDate = orderDate, BranchID = branchID });
		}
		public virtual PXRedirectRequiredException CreatePOOrders(List<POFixedDemand> demands, POCreateFilter processingSettings)
		{
			return PXGraph
				.CreateInstance<POOrderEntry>()
				.GetExtension<GraphExtensions.POOrderEntryExt.CreatePOOrdersFromDemandsExtension>()
				.CreatePOOrders(demands, processingSettings);
		}

		[PXCacheName("Create Purchase Orders Filter")]
		public class POCreateFilter : PXBqlTable, IBqlTable
		{
			#region BranchID
			[Branch(DisplayName = "PO Creation Branch", FieldClass = nameof(FeaturesSet.MultipleBaseCurrencies))]
			public virtual int? BranchID { get; set; }
			public abstract class branchID : BqlInt.Field<branchID> { }
			#endregion
			#region CurrentOwnerID
			[PXDBInt]
			[CRCurrentOwnerID]
			public virtual int? CurrentOwnerID { get; set; }
			public abstract class currentOwnerID : BqlInt.Field<currentOwnerID> { }
			#endregion
			#region MyOwner
			[PXDBBool]
			[PXDefault(false)]
			[PXUIField(DisplayName = "Me")]
			public virtual bool? MyOwner { get; set; }
			public abstract class myOwner : BqlBool.Field<myOwner> { }
			#endregion
			#region OwnerID
			[SubordinateOwner(DisplayName = "Product Manager")]
			public virtual int? OwnerID
			{
				get => MyOwner == true ? CurrentOwnerID : _OwnerID;
				set => _OwnerID = value;
			}
			protected int? _OwnerID;
			public abstract class ownerID : BqlInt.Field<ownerID> { }
			#endregion
			#region WorkGroupID
			[PXDBInt]
			[PXSelector(typeof(
				Search<EPCompanyTree.workGroupID,
				Where<EPCompanyTree.workGroupID, IsWorkgroupOrSubgroupOfContact<Current<AccessInfo.contactID>>>>),
				SubstituteKey = typeof(EPCompanyTree.description))]
			[PXUIField(DisplayName = "Product  Workgroup")]
			public virtual int? WorkGroupID
			{
				get => MyWorkGroup == true ? null : _WorkGroupID;
				set => _WorkGroupID = value;
			}
			protected int? _WorkGroupID;
			public abstract class workGroupID : BqlInt.Field<workGroupID> { }
			#endregion
			#region MyWorkGroup
			[PXDBBool]
			[PXDefault(false)]
			[PXUIField(DisplayName = "My", Visibility = PXUIVisibility.Visible)]
			public virtual bool? MyWorkGroup { get; set; }
			public abstract class myWorkGroup : BqlBool.Field<myWorkGroup> { }
			#endregion
			#region FilterSet
			[PXDBBool]
			[PXDefault(false)]
			public virtual bool? FilterSet => OwnerID != null || WorkGroupID != null || MyWorkGroup == true;
			public abstract class filterSet : BqlBool.Field<filterSet> { }
			#endregion
			#region VendorID
			[Vendor(
				typeof(Search<BAccountR.bAccountID, Where<True.IsEqual<True>>>), // TODO: remove fake Where after AC-101187
				CacheGlobal = true, Filterable = true)]
			[VerndorNonEmployeeOrOrganizationRestrictor]
			[PXRestrictor(
				typeof(Where<Vendor.vStatus.IsNull.Or<Vendor.vStatus.IsIn<VendorStatus.active, VendorStatus.oneTime, VendorStatus.holdPayments>>>),
				AP.Messages.VendorIsInStatus, typeof(Vendor.vStatus))]
			public virtual int? VendorID { get; set; }
			public abstract class vendorID : BqlInt.Field<vendorID> { }
			#endregion
			#region SiteID
			[Site(DisplayName = "Warehouse")]
			public virtual int? SiteID { get; set; }
			public abstract class siteID : BqlInt.Field<siteID> { }
			#endregion
			#region SourceSiteID
			[Site(DisplayName = "Source Warehouse", DescriptionField = typeof(INSite.descr))]
			public virtual int? SourceSiteID { get; set; }
			public abstract class sourceSiteID : BqlInt.Field<sourceSiteID> { }
			#endregion
			#region EndDate
			[PXDBDate]
			[PXDefault(typeof(AccessInfo.businessDate))]
			[PXUIField(DisplayName = "Date Promised")]
			public virtual DateTime? EndDate { get; set; }
			public abstract class endDate : BqlDateTime.Field<endDate> { }
			#endregion
			#region PurchDate
			[PXDBDate]
			[PXDefault(typeof(AccessInfo.businessDate))]
			[PXUIField(DisplayName = "Creation Date")]
			public virtual DateTime? PurchDate { get; set; }
			public abstract class purchDate : BqlDateTime.Field<purchDate> { }
			#endregion
			#region RequestedOnDate
			[PXDBDate]
			[PXUIField(DisplayName = "Requested On")]
			public virtual DateTime? RequestedOnDate { get; set; }
			public abstract class requestedOnDate : BqlDateTime.Field<requestedOnDate> { }
			#endregion
			#region InventoryID
			[StockItem]
			public virtual int? InventoryID { get; set; }
			public abstract class inventoryID : BqlInt.Field<inventoryID> { }
			#endregion
			#region ItemClassCD
			[PXDBString(30, IsUnicode = true)]
			[PXDimensionSelector(INItemClass.Dimension, typeof(INItemClass.itemClassCD),
				DescriptionField = typeof(INItemClass.descr), ValidComboRequired = true)]
			[PXUIField(DisplayName = "Item Class", Visibility = PXUIVisibility.SelectorVisible)]
			public virtual string ItemClassCD { get; set; }
			public abstract class itemClassCD : BqlString.Field<itemClassCD> { }
			#endregion
			#region ItemClassCDWildcard
			[PXString(IsUnicode = true)]
			[PXDimension(INItemClass.Dimension, ParentSelect = typeof(Select<INItemClass>),
				ParentValueField = typeof(INItemClass.itemClassCD), AutoNumbering = false)]
			[PXUIField(Visible = false, Visibility = PXUIVisibility.Invisible)]
			public virtual string ItemClassCDWildcard
			{
				get => ItemClassTree.MakeWildcard(ItemClassCD);
				set { }
			}
			public abstract class itemClassCDWildcard : BqlString.Field<itemClassCDWildcard> { }
			#endregion
			#region OrderWeight
			[PXDBDecimal(6)]
			[PXDefault(TypeCode.Decimal, "0.0")]
			[PXUIField(DisplayName = "Weight", Enabled = false)]
			public virtual decimal? OrderWeight { get; set; }
			public abstract class orderWeight : BqlDecimal.Field<orderWeight> { }
			#endregion
			#region OrderVolume
			[PXDBDecimal(6)]
			[PXDefault(TypeCode.Decimal, "0.0")]
			[PXUIField(DisplayName = "Volume", Enabled = false)]
			public virtual decimal? OrderVolume { get; set; }
			public abstract class orderVolume : BqlDecimal.Field<orderVolume> { }
			#endregion
			#region OrderQty
			// Acuminator disable once PX1007 NoXmlCommentForPublicEntityOrDacProperty to be documented later along with other fields in this DAC
			[PXDBDecimal(6)]
			[PXDefault(TypeCode.Decimal, "0.0")]
			[PXUIField(DisplayName = "Quantity", Enabled = false)]
			public virtual decimal? OrderQty { get; set; }
			public abstract class orderQty : BqlDecimal.Field<orderQty> { }
			#endregion
			#region OrderTotal
			[PXDBDecimal(typeof(SearchFor<Currency.decimalPlaces>.Where<Currency.curyID.IsEqual<Vendor.curyID.FromSelectorOf<vendorID.FromCurrent>>>))]
			[PXDefault(TypeCode.Decimal, "0.0")]
			[PXUIField(DisplayName = "Total", Enabled = false)]
			public virtual decimal? OrderTotal { get; set; }
			public abstract class orderTotal : BqlDecimal.Field<orderTotal> { }
			#endregion
		}
	}
}
