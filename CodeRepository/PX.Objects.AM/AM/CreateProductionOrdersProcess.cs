using System;
using System.Collections;
using System.Collections.Generic;
using PX.Data;
using PX.Objects.IN;
using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.SO;
using PX.Objects.CR;
using PX.TM;
using PX.Objects.AM.GraphExtensions;
using PX.Objects.AM.Attributes;
using PX.Objects.AM.CacheExtensions;
using PX.Objects.GL;
using PX.Data.BQL;
using PX.Common;
using PX.Data.BQL.Fluent;
using System.Linq;

namespace PX.Objects.AM
{
    /// <summary>
    /// Create Production Orders Process Graph 
    /// Processing Graph for Creating and Scheduling Creation of production orders
    /// </summary>
    [PX.Objects.GL.TableAndChartDashboardType]
    [Serializable]
    public class CreateProductionOrdersProcess : PXGraph<CreateProductionOrdersProcess>
    {
        public PXFilter<ProductionOrdersCreateFilter> Filter;
        public PXCancel<ProductionOrdersCreateFilter> Cancel;

        [PXFilterable]
        public PXFilteredProcessingJoin<AMFixedDemand, ProductionOrdersCreateFilter,
            InnerJoin<InventoryItem, On<InventoryItem.inventoryID, Equal<AMFixedDemand.inventoryID>>,
			InnerJoin<INSite,
				On<AMFixedDemand.siteID, Equal<INSite.siteID>>,
			InnerJoin<Branch,
				On<INSite.branchID, Equal<Branch.branchID>>,
			LeftJoin<SOOrder, On<SOOrder.noteID, Equal<AMFixedDemand.refNoteID>>,
            LeftJoin<SOLineSplit, On<SOLineSplit.planID, Equal<AMFixedDemand.planID>>,
            LeftJoin<SOLine, On<SOLine.orderType, Equal<SOLineSplit.orderType>, And<SOLine.orderNbr, Equal<SOLineSplit.orderNbr>, And<SOLine.lineNbr, Equal<SOLineSplit.lineNbr>>>>,
            LeftJoin<INItemClass, On<INItemClass.itemClassID, Equal<InventoryItem.itemClassID>>,
			LeftJoin<SOOrderType,
				On<SOOrderType.orderType, Equal<SOOrder.orderType>>,
            LeftJoin<SOLineDemandConfiguration, On<SOLineDemandConfiguration.ordTypeRef, Equal<SOLine.orderType>,
                And<SOLineDemandConfiguration.ordNbrRef, Equal<SOLine.orderNbr>,
                And<SOLineDemandConfiguration.ordLineRef, Equal<SOLine.lineNbr>>>>,
            LeftJoin<AMProdMatlSplit, On<AMProdMatlSplit.planID, Equal<AMFixedDemand.planID>>,
            LeftJoin<AMProdMatl,
                On<AMProdMatl.orderType, Equal<AMProdMatlSplit.orderType>,
                And<AMProdMatl.prodOrdID, Equal<AMProdMatlSplit.prodOrdID>,
                And<AMProdMatl.operationID, Equal<AMProdMatlSplit.operationID>,
                And<AMProdMatl.lineID, Equal<AMProdMatlSplit.lineID>>>>>>>>>>>>>>>>,
            Where2<Where<AMFixedDemand.inventoryID, Equal<Current<ProductionOrdersCreateFilter.inventoryID>>, Or<Current<ProductionOrdersCreateFilter.inventoryID>, IsNull>>,
            And2<Where<AMFixedDemand.siteID, Equal<Current<ProductionOrdersCreateFilter.siteID>>, Or<Current<ProductionOrdersCreateFilter.siteID>, IsNull>>,
            And2<Where<SOOrder.customerID, Equal<Current<ProductionOrdersCreateFilter.customerID>>, Or<Current<ProductionOrdersCreateFilter.customerID>, IsNull>>,
            And2<Where<SOOrder.orderType, Equal<Current<ProductionOrdersCreateFilter.sOOrderType>>, Or<Current<ProductionOrdersCreateFilter.sOOrderType>, IsNull>>,
            And2<Where<SOOrder.orderNbr, Equal<Current<ProductionOrdersCreateFilter.sOOrderNbr>>, Or<Current<ProductionOrdersCreateFilter.sOOrderNbr>, IsNull>>,
            And2<Where<AMFixedDemand.planDate, GreaterEqual<Current<ProductionOrdersCreateFilter.requestedOnStartDate>>, Or<Current<ProductionOrdersCreateFilter.requestedOnStartDate>, IsNull>>,
            And2<Where<AMFixedDemand.planDate, LessEqual<Current<ProductionOrdersCreateFilter.requestedOnEndDate>>, Or<Current<ProductionOrdersCreateFilter.requestedOnEndDate>, IsNull>>,
            And2<Where<INItemClass.itemClassCD, Like<Current<ProductionOrdersCreateFilter.itemClassCDWildcard>>, Or<Current<ProductionOrdersCreateFilter.itemClassCDWildcard>, IsNull>>,
            And2<Where2<Where<SOLineDemandConfiguration.configResultsID, IsNull, Or<SOLineDemandConfiguration.completed, Equal<True>>>,
				Or<IsNull<SOLineDemandConfiguration.isCompletionRequired, False>,Equal<False>>>,
            And2<Where<AMProdMatlSplit.orderType, Equal<Current<ProductionOrdersCreateFilter.orderType>>, Or<Current<ProductionOrdersCreateFilter.orderType>, IsNull>>,
            And2<Where<AMProdMatlSplit.prodOrdID, Equal<Current<ProductionOrdersCreateFilter.prodOrdID>>, Or<Current<ProductionOrdersCreateFilter.prodOrdID>, IsNull>>,
			And2<Where<Where2<Where<AMFixedDemand.planType, Equal<INPlanConstants.planM8>,
				And<Where<SOOrderTypeExt.aMEnableLinkingProdOrders, Equal<True>,
					And<SOOrderTypeExt.aMLinkableSOStatuses, Contains<SOOrder.status>>>>>,
			Or<Where<AMFixedDemand.planType, Equal<INPlanConstants.planMA>,
				And2<Where<AMProdMatlSplit.aMOrderType, IsNull, And<AMProdMatlSplit.aMProdOrdID, IsNull>>,
					And<AMFixedDemand.hold, Equal<False>>>>>>>,
			And2<Where<AMFixedDemand.supplyPlanID, Equal<True>, Or<AMFixedDemand.supplyPlanID, IsNull>>,
			And2<Where<SOOrder.completed, IsNull, Or<SOOrder.completed, Equal<False>>>,
			And<Branch.baseCuryID, Equal<Current<AccessInfo.baseCuryID>>>>>>>>>>>>>>>>>> FixedDemand;

        public PXSetup<AMPSetup> ampsetup;
        public PXSetupOptional<AMConfiguratorSetup> ConfiguratorSetup;
        public PXSetup<SOSetup> sosetup;
        
        public CreateProductionOrdersProcess()
        {
            var setup = ampsetup.Current;
            AMPSetup.CheckSetup(setup);

            var filter = Filter.Current;
            FixedDemand.SetProcessDelegate(delegate (List<AMFixedDemand> list)
            {
                CreateProcess(list, filter);
            });

            PXUIFieldAttribute.SetDisplayName<InventoryItem.descr>(Caches[typeof(InventoryItem)], PX.Objects.PO.Messages.InventoryItemDescr);
            PXUIFieldAttribute.SetDisplayName<INSite.descr>(Caches[typeof(INSite)], PX.Objects.PO.Messages.SiteDescr);
            PXUIFieldAttribute.SetDisplayName<Customer.acctName>(Caches[typeof(Customer)], PX.Objects.PO.Messages.CustomerAcctName);
            PXUIFieldAttribute.SetDisplayName<SOOrder.customerLocationID>(Caches[typeof(SOOrder)], PX.Objects.PO.Messages.CustomerLocationID);
            PXUIFieldAttribute.SetDisplayName<INPlanType.descr>(Caches[typeof(INPlanType)], PX.Objects.PO.Messages.PlanTypeDescr);
        }

		[Api.Export.PXOptimizationBehavior(IgnoreBqlDelegate = true)]
        protected virtual IEnumerable fixedDemand()
        {
			PXResultset<AMFixedDemand> fixedDemands = SelectFromFixedDemandView();
			return EnumerateAndPrepareFixedDemands(fixedDemands);
        }

		public virtual PXResultset<AMFixedDemand> SelectFromFixedDemandView()
		{
			PXView query = new PXView(this, false, FixedDemand.View.BqlSelect);

			var fixedDemands = new PXResultset<AMFixedDemand>();
			var startRow = PXView.StartRow;
			var totalRows = 0;
			object[] parameters = null;

			if (PXView.MaximumRows == 1 && PXView.SortColumns != null && PXView.Searches != null
				&& Array.FindIndex(PXView.SortColumns,
					s => s.Equals(nameof(AMFixedDemand.planID), StringComparison.OrdinalIgnoreCase))
					is int planIDIndex
				&& planIDIndex >= 0
				&& PXView.Searches[planIDIndex] != null)
			{
				long planID = Convert.ToInt64(PXView.Searches[planIDIndex]);
				query.WhereAnd<Where<AMFixedDemand.planID.IsEqual<@P.AsLong>>>();
				parameters = parameters.Append(planID);
			}

			using (new PXFieldScope(query, GetFixedDemandFieldScope()))
			{
				foreach (PXResult<AMFixedDemand> demand in query.Select(PXView.Currents, parameters,
					PXView.Searches, PXView.SortColumns, PXView.Descendings, PXView.Filters,
					ref startRow, PXView.MaximumRows, ref totalRows))
				{
					fixedDemands.Add(demand);
				}
			}

			PXView.StartRow = 0;

			return fixedDemands;
		}

		public virtual IEnumerable<Type> GetFixedDemandFieldScope()
		{
			yield return typeof(AMFixedDemand);
			yield return typeof(SOOrderType);
			yield return typeof(SOOrder);
			yield return typeof(SOOrder.orderType);
			yield return typeof(SOOrder.orderNbr);
			yield return typeof(SOOrder.customerID);
			yield return typeof(SOOrder.customerLocationID);
			yield return typeof(SOOrder.noteID);
			yield return typeof(SOOrder.curyID);
			yield return typeof(SOOrder.branchID);
			yield return typeof(SOOrder.cancelled);
			yield return typeof(SOOrder.completed);
			yield return typeof(SOOrder.hold);
			yield return typeof(SOOrder.approved);
			yield return typeof(SOLine.orderType);
			yield return typeof(SOLine.orderNbr);
			yield return typeof(SOLine.lineNbr);
			yield return typeof(SOLine.unitPrice);
			yield return typeof(SOLine.inventoryID);
			yield return typeof(SOLine.uOM);
			yield return typeof(SOLine.noteID);
			yield return typeof(SOLine.tranDesc);
			yield return typeof(SOLineSplit.orderType);
			yield return typeof(SOLineSplit.orderNbr);
			yield return typeof(SOLineSplit.lineNbr);
			yield return typeof(SOLineSplit.splitLineNbr);
			yield return typeof(InventoryItem.inventoryCD);
			yield return typeof(InventoryItem.descr);
			yield return typeof(InventoryItem.itemClassID);
			yield return typeof(InventoryItem.parentItemClassID);
			yield return typeof(INItemClass.itemClassID);
			yield return typeof(INItemClass.itemClassCD);
			yield return typeof(INItemClass.descr);
			yield return typeof(Branch);
			yield return typeof(INSite.branchID);
			yield return typeof(INSite.baseCuryID);
			yield return typeof(INSite.descr);
			yield return typeof(AMProdMatl);
			yield return typeof(AMProdMatlSplit.orderType);
			yield return typeof(AMProdMatlSplit.prodOrdID);
			yield return typeof(AMProdMatlSplit.operationID);
			yield return typeof(AMProdMatlSplit.lineID);
			yield return typeof(AMProdMatlSplit.splitLineNbr);
		}

        /// <summary>
		/// Enumerates the and prepares fixed demands for the view delegate. 
		/// </summary>
		/// <param name="fixedDemands">The fixed demands.</param>
		/// <returns/>
		protected virtual IEnumerable EnumerateAndPrepareFixedDemands(PXResultset<AMFixedDemand> fixedDemands)
        {
			foreach (PXResult<AMFixedDemand> rec in fixedDemands)
			{
				TryPrepareFixedDemandRow(rec);
				yield return rec;
			}
		}

		public virtual bool TryPrepareFixedDemandRow(PXResult<AMFixedDemand> rec)
		{
			var demand = (AMFixedDemand)rec;
			var line = PXResult.Unwrap<SOLine>(rec);
			var matlSplit = PXResult.Unwrap<AMProdMatlSplit>(rec);
			var matl = PXResult.Unwrap<AMProdMatl>(rec);

			if (demand?.InventoryID != null && demand.UOM != null && Filter.Current.CreationDate != null && line?.OrderType != null && line?.OrderNbr != null
				&& line?.LineNbr != null)
			{
				demand.SOOrderType = line.OrderType;
				demand.SOOrderNbr = line.OrderNbr;
				demand.SOLineNbr = line.LineNbr;
				demand.Descr = line.TranDesc;
			}

			if (demand?.InventoryID != null && demand.UOM != null && Filter.Current.CreationDate != null && matlSplit?.OrderType != null && matlSplit?.ProdOrdID != null
				&& matlSplit?.LineID != null)
			{
				demand.Descr = matl.Descr;
                demand.NoteID = matl.NoteID;
			}

			return true;
		}

        #region Actions

        public PXAction<ProductionOrdersCreateFilter> inventorySummary;
        [PXUIField(DisplayName = "Inventory Summary", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
        [PXButton]
        public virtual IEnumerable InventorySummary(PXAdapter adapter)
        {
            PXCache tCache = FixedDemand.Cache;
            AMFixedDemand line = FixedDemand.Current;
            if (line == null) return adapter.Get();

            InventoryItem item = (InventoryItem)PXSelectorAttribute.Select<AMFixedDemand.inventoryID>(tCache, line);
            if (item != null && item.StkItem == true)
            {
                INSubItem sbitem = (INSubItem)PXSelectorAttribute.Select<AMFixedDemand.subItemID>(tCache, line);
                InventorySummaryEnq.Redirect(item.InventoryID,
                                             ((sbitem != null) ? sbitem.SubItemCD : null),
                                             line.SiteID,
                                             line.LocationID);
            }
            return adapter.Get();
        }

        public PXAction<ProductionOrdersCreateFilter> inventoryAllocationDetails;
        [PXUIField(DisplayName = "Inventory Allocation Details", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
        [PXButton]
        public virtual IEnumerable InventoryAllocationDetails(PXAdapter adapter)
        {
            PXCache tCache = FixedDemand.Cache;
            AMFixedDemand line = FixedDemand.Current;
            if (line == null) return adapter.Get();

            InventoryItem item = (InventoryItem)PXSelectorAttribute.Select<AMFixedDemand.inventoryID>(tCache, line);
            if (item != null && item.StkItem == true)
            {
                INSubItem sbitem = (INSubItem)PXSelectorAttribute.Select<AMFixedDemand.subItemID>(tCache, line);
                InventoryAllocDetEnq.Redirect(item.InventoryID,
                                             ((sbitem != null) ? sbitem.SubItemCD : null),
                                             line.LotSerialNbr,
                                             line.SiteID,
                                             line.LocationID);
            }
            return adapter.Get();
        }

        public PXAction<ProductionOrdersCreateFilter> viewDocument;
        [PXUIField(Visible = false, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
        [PXButton]
        public virtual IEnumerable ViewDocument(PXAdapter adapter)
        {
            var line = FixedDemand.Current;
            if (line?.RefNoteID == null) return adapter.Get();

            SOOrder doc = PXSelect<SOOrder, Where<SOOrder.noteID, Equal<Required<AMFixedDemand.refNoteID>>>>.Select(this, line.RefNoteID);

            if (doc != null)
            {
                SOOrderEntry graph = PXGraph.CreateInstance<SOOrderEntry>();
                graph.Document.Current = doc;
                PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.NewWindow);
            }
            return adapter.Get();
        }

        #endregion

        public static void CreateProcess(List<AMFixedDemand> list, ProductionOrdersCreateFilter filter)
        {
            var prodMaintGraph = CreateInstance<ProdMaint>();
            var createProdOrdersGraph = CreateInstance<CreateProductionOrdersProcess>();
			if (filter != null && createProdOrdersGraph.Filter.Current != null)
			{
				createProdOrdersGraph.Filter.Current.CreateSubAssemblyOrders = filter.CreateSubAssemblyOrders.GetValueOrDefault();
			}

            Numbering prodNumbering = PXSelectJoin<Numbering, LeftJoin<AMOrderType, On<AMOrderType.prodNumberingID,
                        Equal<Numbering.numberingID>>>, Where<AMOrderType.orderType, Equal<Required<AMOrderType.orderType>>>
                        >.Select(prodMaintGraph, filter.CreationOrderType);

            if (prodNumbering == null)
            {
                throw new PXException(Messages.GetLocal(Messages.NumberingMissingExceptionProduction,
                    filter.CreationOrderType));
            }

            if (prodNumbering.UserNumbering.GetValueOrDefault())
            {
                throw new PXException(Messages.GetLocal(Messages.ManualNumberingNotAllowedForProcess,
                    filter.CreationOrderType));
            }

            createProdOrdersGraph.CreateProductionOrders(list, filter, prodMaintGraph); 

        }

		protected virtual AMFixedDemand GetFixedDemand(SOLine line)
		{
			var soLineAMExtension = line.GetExtension<SOLineExt>();
			if (soLineAMExtension == null
				|| !soLineAMExtension.AMSelected.GetValueOrDefault()
				|| (line.Qty.GetValueOrDefault() < 0 && line.Operation != SOOperation.Issue)
				|| line.Qty.GetValueOrDefault() == 0
				|| !line.IsStockItem.GetValueOrDefault())
			{
				return null;
			}

			SOLineSplit soLineSplit = null;
			foreach (SOLineSplit split in PXSelect<SOLineSplit,
				Where<SOLineSplit.orderType, Equal<Required<SOLineSplit.orderType>>,
					And<SOLineSplit.orderNbr, Equal<Required<SOLineSplit.orderNbr>>,
					And<SOLineSplit.lineNbr, Equal<Required<SOLineSplit.lineNbr>>
				>>>>.Select(this, line.OrderType, line.OrderNbr, line.LineNbr).ToFirstTable())
			{
				if (split.IsAllocated == true || split.AMProdCreate != true)
				{
					continue;
				}

				soLineSplit = split;
				break;
			}

			if (soLineSplit?.PlanID == null) return null;

			AMFixedDemand demand = PXSelectReadonly<AMFixedDemand,
				Where<AMFixedDemand.planID, Equal<Required<AMFixedDemand.planID>>>>.Select(this, soLineSplit.PlanID);

			if (demand?.PlanID == null)
			{
				return null;
			}
#if DEBUG
			AMDebug.TraceWriteMethodName($"Adding fixed demand material planid {demand.PlanID}");
#endif
			demand.Selected = true;
			demand.SOOrderType = line.OrderType;
			demand.SOOrderNbr = line.OrderNbr;
			demand.SOLineNbr = line.LineNbr;
			demand.Descr = line.TranDesc;
			demand.AMOrderType = soLineAMExtension.AMOrderType;
			demand.AMProdOrdID = soLineAMExtension.AMProdOrdID;
			demand.CreateSubAssemblyOrders = soLineAMExtension.CreateSubAssemblyOrders;

			return demand;
		}

		protected virtual List<AMFixedDemand> GetFixedDemand(AMProdItem prodOrder)
			=> SelectFrom<AMFixedDemand>
				.Where<AMFixedDemand.aMOrderType.IsEqual<@P.AsString.Fixed.ASCII>
					.And<AMFixedDemand.aMProdOrdID.IsEqual<@AMP.AsUnicodeString>>
					.And<AMFixedDemand.amProdCreate.IsEqual<True>>>
				.View.Select(this, prodOrder.OrderType, prodOrder.ProdOrdID).ToFirstTableList();

        /// <summary>
        /// Create production orders based on a set list of sales lines
        /// Called from the SOOrderEntry Screen
        /// </summary>
        public virtual void CreateProductionOrdersFromSalesLines(List<SOLine> list)
        {
            var demandList = new List<AMFixedDemand>();
            var graph = CreateInstance<ProdMaint>();

            foreach (var line in list)
            {
				var demand = GetFixedDemand(line);
				if (demand != null)
				{
#if DEBUG
					AMDebug.TraceWriteMethodName($"Adding fixed demand material planid {demand.PlanID}");
#endif
					demandList.Add(FixedDemand.Update(demand));
				}
            }

            CreateProductionOrders(demandList, null, graph);
        }

		/// <summary>
		/// Create Production Orders for production material demands
		/// </summary>
		public virtual List<AMProdItem> CreateProductionOrdersFromProductionOrder(AMProdItem prodOrder, ProdMaint prodMaintGraph)
		{
			Filter.Cache.SetValueExt<ProductionOrdersCreateFilter.creationOrderType>(Filter.Current, prodOrder.OrderType);
			return CreateProductionOrders(GetFixedDemand(prodOrder), Filter.Current, prodMaintGraph);
		}

		/// <summary>
        /// Create production orders 
        /// </summary>
        public virtual List<AMProdItem> CreateProductionOrders(List<AMFixedDemand> list, ProductionOrdersCreateFilter filter, ProdMaint prodMaintGraph)
        {
            if (list == null
                || list.Count == 0)
            {
                return new List<AMProdItem>();
            }

            prodMaintGraph.IsImport = true;

            var errorsFound = false;
            var configSetup = (AMConfiguratorSetup)PXSelect<AMConfiguratorSetup>.Select(prodMaintGraph);
			List<AMProdItem> prodOrders = new List<AMProdItem>();

            for (var i = 0; i < list.Count; i++)
            {
                var demand = list[i];
                try
                {
                    prodMaintGraph.Clear();
					prodMaintGraph.SelectTimeStamp();

                    SOLine soLine = null;
                    SOLineExt soLineExt = null;
					AMProdMatl material = null;
					INItemPlan demandPlan = null;
                    var isSO2Production = demand.PlanType == INPlanConstants.PlanM8;
                    var isProd2Prod = demand.PlanType == INPlanConstants.PlanMA;

                    if (isSO2Production)
                    {
						soLine = SOLine.PK.Find(prodMaintGraph, demand.SOOrderType, demand.SOOrderNbr, demand.SOLineNbr);
                        if (soLine != null)
                        {
                            soLineExt = PXCache<SOLine>.GetExtension<SOLineExt>(soLine);
                        }

                        if (soLine == null || soLineExt == null)
                        {
                            continue;
                        }
                    }

                    var amProdItem = prodMaintGraph.ProdMaintRecords.Insert(new AMProdItem
                    {
                        OrderType = filter == null ? demand.AMOrderType : filter.CreationOrderType,
                        ProdOrdID = filter == null ? demand.AMProdOrdID : null,
                        SupplyType = isSO2Production
                            ? ProductionSupplyType.SalesOrder
                            : ProductionSupplyType.Production,
                        QtytoProd = demand.PlanQty,
						DemandPlanID = demand.PlanID,
						DueDate = demand.PlanDate
                    });

                    amProdItem.Descr = demand.Descr;
                    amProdItem.ProdDate = filter != null ? filter.CreationDate : prodMaintGraph.Accessinfo.BusinessDate;
                    amProdItem.InventoryID = demand.InventoryID;
                    amProdItem.SubItemID = demand.SubItemID;
                    amProdItem.ConstDate = demand.PlanDate;
                    amProdItem.SchedulingMethod = ScheduleMethod.FinishOn;
                    amProdItem.Qty = demand.PlanQty;
                    amProdItem.UOM = InventoryHelper.GetbaseUOM(prodMaintGraph, demand.InventoryID);
                    amProdItem.OrdLineRef = isSO2Production ? demand.SOLineNbr : null;
                    amProdItem.OrdTypeRef = isSO2Production ? demand.SOOrderType : null;
                    amProdItem.OrdNbr = isSO2Production ? demand.SOOrderNbr : null;
                    amProdItem.UpdateProject = false;
                    amProdItem.CustomerID = demand.BAccountID;
					if (demand.AMOrderType != null && demand.AMProdOrdID != null && demand.AMOperationID != null && demand.AMLineID != null)
					{
						material = AMProdMatl.PK.Find(prodMaintGraph, demand.AMOrderType, demand.AMProdOrdID, demand.AMOperationID, demand.AMLineID);
						if (!string.IsNullOrEmpty(material.CompBOMID))
						{
							if (string.IsNullOrEmpty(material.CompBOMRevisionID))
							{
								var compBom = PrimaryBomIDManager.GetActiveRevisionBomItemByDate(prodMaintGraph, material.CompBOMID, amProdItem.BOMEffDate);
								if (compBom != null)
								{
									amProdItem.BOMID = compBom.BOMID;
									amProdItem.BOMRevisionID = compBom.RevisionID;
								}
							}
							else
							{
								amProdItem.BOMID = material.CompBOMID;
								amProdItem.BOMRevisionID = material.CompBOMRevisionID;
							}
						}
					}
                    var customer = (BAccountR) PXSelectorAttribute.Select<AMProdItem.customerID>(prodMaintGraph.ProdMaintRecords.Cache, amProdItem);
                    if (customer?.BAccountID == null || customer.Type != BAccountType.CustomerType && customer.Type != BAccountType.CombinedType)
                    {
                        //not a valid CustomerID (such as planning from a Transfer order)
                        amProdItem.CustomerID = null;
                    }

                    AMProdItem parentProdItem = null;
                    if (isProd2Prod)
                    {
                        parentProdItem = PXSelect<
                            AMProdItem, 
                            Where<AMProdItem.orderType, Equal<Required<AMProdItem.prodOrdID>>,
                                And<AMProdItem.prodOrdID, Equal<Required<AMProdItem.prodOrdID>>>>>
                            .Select(this, demand.AMOrderType, demand.AMProdOrdID);

                        if (parentProdItem?.ProdOrdID != null)
                        {
                            amProdItem.ParentOrderType = parentProdItem.OrderType;
                            amProdItem.ParentOrdID = parentProdItem.ProdOrdID;
                            amProdItem.ProductOrderType = parentProdItem.ProductOrderType;
                            amProdItem.ProductOrdID = parentProdItem.ProductOrdID;

                            if (amProdItem.ProductOrdID == null)
                            {
                                amProdItem.ProductOrderType = parentProdItem.OrderType;
                                amProdItem.ProductOrdID = parentProdItem.ProdOrdID;
                            }

                            if (parentProdItem.ProjectID != null)
                            {
                                amProdItem.ProjectID = parentProdItem.ProjectID;
                                amProdItem.TaskID = parentProdItem.TaskID;
                                amProdItem.CostCodeID = parentProdItem.CostCodeID;
								amProdItem.UpdateProject = parentProdItem.UpdateProject;
                            }
                        }

						amProdItem.FMLTime = parentProdItem.FMLTime;
						demand.SiteID ??= parentProdItem.SiteID;
						switch (parentProdItem.SchedulingMethod)
						{
							case ScheduleMethod.FinishOn:
								amProdItem.SchedulingMethod = ScheduleMethod.FinishOn;
								amProdItem.ConstDate = parentProdItem.StartDate.GetValueOrDefault().AddDays(-1);
								break;
							case ScheduleMethod.UserDates:
								amProdItem.SchedulingMethod = ScheduleMethod.UserDates;
								amProdItem.StartDate = parentProdItem.StartDate;
								amProdItem.EndDate = parentProdItem.EndDate;
								break;
							default:
								amProdItem.SchedulingMethod = ScheduleMethod.FinishOn;
								amProdItem.ConstDate = parentProdItem.StartDate.GetValueOrDefault().AddDays(-1);
								break;
						}
                    }

                    var productionDetailSource = ProductionDetailSource.NoSource;

                    if (isSO2Production)
                    {
                        // Acumatica allows null on SOLine.ProjectID field as it is not a project attribute field.
                        //      Because our field uses the project attribute it needs at least the non project value which it gets from the default value
                        if (soLine.ProjectID != null)
                        {
                            amProdItem.ProjectID = soLine.ProjectID;
                            amProdItem.TaskID = soLine.TaskID;
                            amProdItem.CostCodeID = soLine.CostCodeID;
                        }

                        if (soLineExt.IsConfigurable.GetValueOrDefault() &&
                            configSetup != null &&
                            !string.IsNullOrWhiteSpace(configSetup.ConfigNumberingID) &&
                            OrderTypeAllowConfigurations(prodMaintGraph, demand.SOOrderType))
                        {
                            var configRow = GetConfiguration(prodMaintGraph, soLine);
                            var configuration = (AMConfiguration) PXSelect<AMConfiguration,
                                Where<AMConfiguration.configurationID,
                                    Equal<Required<AMConfigurationResults.configurationID>>,
                                    And<AMConfiguration.revision,
                                        Equal<Required<AMConfigurationResults.revision>>>>>.Select(prodMaintGraph,
                                configRow.ConfigurationID, configRow.Revision);

                            if (configuration?.IsCompletionRequired == true && configRow.Completed != true)
                            {
                                var cfgMsg = Messages.GetLocal(Messages.ProductionOrderConfigurationUncompleted, soLine.TranDesc);
                                PXTrace.WriteWarning(cfgMsg);
                                errorsFound = true;

                                PXProcessing<AMFixedDemand>.SetError(i, cfgMsg);
                                continue;
                            }

                            if (configRow != null)
                            {
                                productionDetailSource = ProductionDetailSource.Configuration;
                                prodMaintGraph.ItemConfiguration.Current =
                                    prodMaintGraph.ItemConfiguration.Update(configRow);
                                prodMaintGraph.ItemConfiguration.Cache
                                    .SetDefaultExt<AMConfigurationResults.prodOrderType>(configRow);
                                prodMaintGraph.ItemConfiguration.Cache
                                    .SetDefaultExt<AMConfigurationResults.prodOrderNbr>(configRow);
                            }
                        }

                        if (productionDetailSource == ProductionDetailSource.NoSource &&
                            !string.IsNullOrWhiteSpace(soLineExt.AMEstimateID) &&
                            !string.IsNullOrWhiteSpace(soLineExt.AMEstimateRevisionID))
                        {
                            productionDetailSource = ProductionDetailSource.Estimate;
                            amProdItem.EstimateID = soLineExt.AMEstimateID;
                            amProdItem.EstimateRevisionID = soLineExt.AMEstimateRevisionID;
                        }
                    }

                    if (productionDetailSource == ProductionDetailSource.NoSource)
                    {
                        productionDetailSource = ProductionDetailSource.BOM;
                    }

                    amProdItem.DetailSource = productionDetailSource;
                    amProdItem.SiteID = demand.SiteID;
                    amProdItem.LocationID = demand.LocationID ?? InventoryHelper.DfltLocation.GetDefault(prodMaintGraph,
                                                InventoryHelper.DfltLocation.BinType.Receipt, demand.InventoryID,
                                                demand.SiteID, true);
					if (filter?.IsOverrideWarehouse == true)
					{
						amProdItem.SiteID = filter.OverrideWarehouse?? amProdItem.SiteID;
						amProdItem.LocationID = filter.OverrideLocation?? amProdItem.LocationID;
					}

                    var amProdItem2 = prodMaintGraph.ProdMaintRecords.Update(amProdItem);

                    prodMaintGraph.AMProdItemCopyBOMNotes(amProdItem2);
                    amProdItem2.Reschedule = true;
                    amProdItem2.BuildProductionBom = true;
                    amProdItem2.DetailSource = productionDetailSource;
                    prodMaintGraph.ProdMaintRecords.Update(amProdItem2);

                    var eventRefNote = parentProdItem?.ProdOrdID != null ? parentProdItem.NoteID : demand.RefNoteID;
                    //This call must be before the first save of PordMaint
                    prodMaintGraph.InsertCreatedOrderEventMessage(GetProductionCreatedEventMessage(amProdItem2, demand, soLine, parentProdItem), eventRefNote);

                    var rowSetWithWarning = false;
                    if (prodMaintGraph.ProdItemSelected.Current != null
                        && prodMaintGraph.ProdItemSelected.Current.DetailSource == ProductionDetailSource.BOM
                        && string.IsNullOrWhiteSpace(prodMaintGraph.ProdItemSelected.Current.BOMID)
                        && !string.IsNullOrWhiteSpace(prodMaintGraph.ProdItemSelected.Current.ProdOrdID))
                    {
                        rowSetWithWarning = true;
                    }

                    if (isSO2Production)
                    {
                        soLineExt.AMOrderType = prodMaintGraph.ProdMaintRecords?.Current?.OrderType;
                        soLineExt.AMProdOrdID = prodMaintGraph.ProdMaintRecords?.Current?.ProdOrdID;
                        soLineExt.AMSchdNoteID = prodMaintGraph.SchdItemRecords?.Current?.NoteID;

                        //Make sure new created Production Nbr set during persist (when auto number value not yet known)
                        PXDBDefaultAttribute.SetDefaultForUpdate<SOLineExt.aMProdOrdID>(prodMaintGraph.LinkSOLineRecords.Cache, soLine, true);

                        soLine = prodMaintGraph.LinkSOLineRecords.Update(soLine);

                        SOLineSplit soLineSplit =
                            PXSelect<SOLineSplit, Where<SOLineSplit.planID, Equal<Required<SOLineSplit.planID>>>>
                                .Select(prodMaintGraph, demand.PlanID);
                        var splitExt = soLineSplit?.GetExtension<SOLineSplitExt>();

                        if (soLineSplit != null && splitExt != null)
                        {
                        soLineSplit.RefNoteID = prodMaintGraph.ProdMaintRecords.Current.NoteID;
                        splitExt.AMOrderType = prodMaintGraph.ProdMaintRecords?.Current?.OrderType;
                        splitExt.AMProdOrdID = prodMaintGraph.ProdMaintRecords?.Current?.ProdOrdID;

                            PXDBDefaultAttribute.SetDefaultForUpdate<SOLineSplitExt.aMProdOrdID>(prodMaintGraph.LinkSOLineSplitRecords.Cache, soLineSplit, true);
                            soLineSplit = prodMaintGraph.LinkSOLineSplitRecords.Update(soLineSplit); 
                        }
                    }

                    if (isProd2Prod && prodMaintGraph.ProdMaintRecords?.Current?.NoteID != null)
                    {
                        var parentMatlSplit = (AMProdMatlSplit2)PXSelect<AMProdMatlSplit2,
                                Where<AMProdMatlSplit2.planID, Equal<Required<AMProdMatlSplit2.planID>>>>
                                .Select(prodMaintGraph, demand.PlanID);

                        if (parentMatlSplit?.ProdOrdID != null)
                        {
                            parentMatlSplit.RefNoteID = prodMaintGraph.ProdMaintRecords.Current.NoteID;
                            parentMatlSplit.AMOrderType = prodMaintGraph.ProdMaintRecords.Current.OrderType;
                            parentMatlSplit.AMProdOrdID = prodMaintGraph.ProdMaintRecords.Current.ProdOrdID;

                            PXDBDefaultAttribute.SetDefaultForUpdate<AMProdMatlSplit2.aMProdOrdID>(prodMaintGraph.LinkProdMatlSplit.Cache, parentMatlSplit, true);
                            prodMaintGraph.LinkProdMatlSplit.Update(parentMatlSplit);
                        }
                    }

					if(amProdItem2.DueDate == null)
					{
						if(demand.PlanDate == null) demandPlan = INItemPlan.PK.Find(prodMaintGraph, demand.PlanID);
						amProdItem2.DueDate = demand.PlanDate?? demandPlan?.PlanDate;
						prodMaintGraph.ProdMaintRecords.Update(amProdItem2);
					}

                    prodMaintGraph.Actions.PressSave();
					amProdItem2 = prodMaintGraph.ProdMaintRecords.Current;
					if (amProdItem2 != null)
					{
						prodOrders.Add(amProdItem2);
					}

					var subAssys = new List<AMProdItem>();
					if (demand.CreateSubAssemblyOrders == true || filter?.CreateSubAssemblyOrders == true)
					{
						var subFilter = PXCache<ProductionOrdersCreateFilter>.CreateCopy(filter ?? Filter.Current);
						subFilter.CreateSubAssemblyOrders |= demand.CreateSubAssemblyOrders == true;
						subFilter.CreationOrderType = amProdItem2.OrderType;
						subAssys = CreateProductionOrders(GetFixedDemand(amProdItem2), subFilter, prodMaintGraph);
						if (subAssys != null)
						{
							prodOrders.AddRange(subAssys);
						}
					}

					var newOrderType = amProdItem2?.OrderType?.Trim();
					var newProdOrdID = amProdItem2?.ProdOrdID?.Trim();
                    if (!rowSetWithWarning)
                    {
                        switch (demand.PlanType)
                        {
                            //Linked to sales order
                            case INPlanConstants.PlanM8:
                                PXProcessing<AMFixedDemand>.SetInfo(i, Messages.GetLocal(Messages.CreatedProductionOrderForSalesOrder, newOrderType, newProdOrdID, soLine?.OrderType, soLine?.OrderNbr));
                                break;

                            //Linked to production order
                            case INPlanConstants.PlanMA:
                                PXProcessing<AMFixedDemand>.SetInfo(i, Messages.GetLocal(Messages.CreatedProductionOrderForProductionOrder, newOrderType, newProdOrdID, demand?.AMOrderType, demand?.AMProdOrdID));
                                break;

                            //No Link
                            default:
                                PXProcessing<AMFixedDemand>.SetInfo(i, ActionsMessages.RecordProcessed);
                                break;
                        }
                    }
                    else
                    {
                        var msg = Messages.GetLocal(Messages.ProductionOrderCreatedWithoutBom, newOrderType, newProdOrdID);
                        PXTrace.WriteWarning(msg);
                        PXProcessing<AMFixedDemand>.SetWarning(i, msg);
                    }
                }
                catch (Exception e)
                {
                    PXProcessing<AMFixedDemand>.SetError(i, e);
                    PXTraceHelper.PxTraceException(e);
                    errorsFound = true;
                }
            }

            if (errorsFound)
            {
                throw new PXException(
                    $"{Messages.GetLocal(Messages.CreatingProductionOrders)}: {Messages.GetLocal(PX.Data.ErrorMessages.SeveralItemsFailed, typeof(PX.Data.ErrorMessages))}");
            }

			return prodOrders;
        }

        /// <summary>
        /// Build the production event for the order created event message
        /// </summary>
        protected virtual string GetProductionCreatedEventMessage(AMProdItem prodItem, AMFixedDemand demand, SOLine soLine, AMProdItem parentProdItem)
        {
            if (soLine?.OrderNbr != null && soLine.OrderType != null)
            {
                return Messages.GetLocal(Messages.CreatedFromOrderTypeOrderNbr, soLine.OrderType.Trim(), soLine.OrderNbr.Trim());
            }

            if (parentProdItem?.ProdOrdID != null && parentProdItem.OrderType != null)
            {
                return Messages.GetLocal(Messages.CreatedFromParentProductionOrder, parentProdItem.OrderType.Trim(), parentProdItem.ProdOrdID.Trim());
            }

            var functionDesc = prodItem?.Function == null
                ? string.Empty
                : OrderTypeFunction.GetDescription(prodItem.Function);

            return Messages.GetLocal(Messages.CreatedOrder, functionDesc);
        }

        private static bool OrderTypeAllowConfigurations(PXGraph graph, string strOrderType)
        {
            SOOrderType orderType = PXSelect<SOOrderType, Where<SOOrderType.orderType, Equal<Required<SOOrderType.orderType>>>>.Select(graph, strOrderType);

            if (orderType != null)
            {
                var soOrderTypeExt = orderType.GetExtension<SOOrderTypeExt>();
                return soOrderTypeExt != null && soOrderTypeExt.AMConfigurationEntry.GetValueOrDefault();
            }
            return false;
        }

        /// <summary>
        /// Get/calculate the sales lines plan date for production
        /// </summary>
        /// <param name="soLine">sales line</param>
        /// <returns>production plan date</returns>
        private static DateTime? GetPlanDate(SOLine soLine, DateTime busienssDate)
        {
            DateTime planDate = soLine.ShipDate ?? soLine.RequestDate.GetValueOrDefault(busienssDate);
            if (Common.Dates.IsMinMaxDate(planDate)
                || Common.Dates.IsDefaultDate(planDate))
            {
                planDate = busienssDate;
            }

            //  lets remove a day to account for production completion before ship date
            return planDate.AddDays(-1);
        }

        private static AMConfigurationResults GetConfiguration(PXGraph graph, SOLine soLine)
        {
            if (soLine == null)
            {
                throw new PXArgumentException(nameof(soLine));
            }

            return PXSelect<AMConfigurationResults,
                    Where<AMConfigurationResults.ordTypeRef, Equal<Required<AMConfigurationResults.ordTypeRef>>,
                        And<AMConfigurationResults.ordNbrRef, Equal<Required<AMConfigurationResults.ordNbrRef>>,
                            And<AMConfigurationResults.ordLineRef, Equal<Required<AMConfigurationResults.ordLineRef>>>>>
                >.SelectWindowed(graph, 0, 1, soLine.OrderType, soLine.OrderNbr, soLine.LineNbr);
        }

        protected virtual void ProductionOrdersCreateFilter_SOOrderType_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
        {
            var row = (ProductionOrdersCreateFilter)e.Row;
            if (row == null)
            {
                return;
            }

            row.SOOrderNbr = null;
        }

        protected virtual void ProductionOrdersCreateFilter_OrderType_FieldUpdated(PXCache cache, PXFieldUpdatedEventArgs e)
        {
            var row = (ProductionOrdersCreateFilter)e.Row;
            if (row == null)
            {
                return;
            }

            row.ProdOrdID = null;
        }

		[Obsolete("Moved the validation logic to FixedDemand BQL query")]
        protected virtual bool OrderAllowsProductionCreation(SOOrderType orderType, SOOrder order)
        {
            return SOOrderEntryAMExtension.CanCreateProductionOrder(orderType, order);
        }

		/// <summary>
		/// Optional filter processing options on the 'Create Production Orders' (AM510000) form (corresponding to the <see cref="CreateProductionOrdersProcess"/> graph).
		/// </summary>
		[Serializable]
        [PXCacheName(Messages.ProductionOrdersCreateFilter)]
        public partial class ProductionOrdersCreateFilter : PXBqlTable, IBqlTable
        {
            #region CreationOrderType
            public abstract class creationOrderType : PX.Data.BQL.BqlString.Field<creationOrderType> { }

            protected String _CreationOrderType;
            [PXDefault(typeof(AMPSetup.defaultOrderType))]
            [AMOrderTypeField(Visibility = PXUIVisibility.SelectorVisible, DisplayName = "Creation Order Type")]
            [PXRestrictor(typeof(Where<AMOrderType.active, Equal<True>>), PX.Objects.SO.Messages.OrderTypeInactive)]
            [AMOrderTypeSelector]
            public virtual String CreationOrderType
            {
                get
                {
                    return this._CreationOrderType;
                }
                set
                {
                    this._CreationOrderType = value;
                }
            }
            #endregion
            #region CreationDate
            public abstract class creationDate : PX.Data.BQL.BqlDateTime.Field<creationDate> { }

            protected DateTime? _CreationDate;
            [PXDBDate]
            [PXDefault(typeof(AccessInfo.businessDate))]
            [PXUIField(DisplayName = "Creation Date", Visibility = PXUIVisibility.SelectorVisible)]
            public virtual DateTime? CreationDate
            {
                get
                {
                    return this._CreationDate;
                }
                set
                {
                    this._CreationDate = value;
                }
            }
            #endregion
            #region CurrentOwnerID
            public abstract class currentOwnerID : PX.Data.BQL.BqlInt.Field<currentOwnerID> { }

            [PXDBInt]
            [CRCurrentOwnerID]
            public virtual int? CurrentOwnerID { get; set; }
            #endregion
            #region MyOwner
            public abstract class myOwner : PX.Data.BQL.BqlBool.Field<myOwner> { }

            protected Boolean? _MyOwner;
            [PXDBBool]
            [PXDefault(false)]
            [PXUIField(DisplayName = "Me")]
            public virtual Boolean? MyOwner
            {
                get
                {
                    return _MyOwner;
                }
                set
                {
                    _MyOwner = value;
                }
            }
            #endregion
            #region OwnerID
            public abstract class ownerID : PX.Data.BQL.BqlInt.Field<ownerID> { }

            protected int? _OwnerID;
            [PX.TM.SubordinateOwner(DisplayName = "Product Manager")]
            public virtual int? OwnerID
            {
                get
                {
                    return (_MyOwner == true) ? CurrentOwnerID : _OwnerID;
                }
                set
                {
                    _OwnerID = value;
                }
            }
            #endregion
            #region WorkGroupID
            public abstract class workGroupID : PX.Data.BQL.BqlInt.Field<workGroupID> { }

            protected Int32? _WorkGroupID;
            [PXDBInt]
            [PXUIField(DisplayName = "Product  Workgroup")]
            [PXSelector(typeof(Search<EPCompanyTree.workGroupID,
                Where<EPCompanyTree.workGroupID, IsWorkgroupOrSubgroupOfContact<Current<AccessInfo.contactID>>>>),
             SubstituteKey = typeof(EPCompanyTree.description))]
            public virtual Int32? WorkGroupID
            {
                get
                {
                    return (_MyWorkGroup == true) ? null : _WorkGroupID;
                }
                set
                {
                    _WorkGroupID = value;
                }
            }
            #endregion
            #region MyWorkGroup
            public abstract class myWorkGroup : PX.Data.BQL.BqlBool.Field<myWorkGroup> { }

            protected Boolean? _MyWorkGroup;
            [PXDefault(false)]
            [PXDBBool]
            [PXUIField(DisplayName = "My", Visibility = PXUIVisibility.Visible)]
            public virtual Boolean? MyWorkGroup
            {
                get
                {
                    return _MyWorkGroup;
                }
                set
                {
                    _MyWorkGroup = value;
                }
            }
            #endregion
            #region FilterSet
            public abstract class filterSet : PX.Data.BQL.BqlBool.Field<filterSet> { }

            [PXDefault(false)]
            [PXDBBool]
            public virtual Boolean? FilterSet
            {
                get
                {
                    return
                        this.OwnerID != null ||
                        this.WorkGroupID != null ||
                        this.MyWorkGroup == true;
                }
            }
            #endregion
            #region ItemClassCD
            public abstract class itemClassCD : PX.Data.BQL.BqlString.Field<itemClassCD> { }
            protected string _ItemClassCD;

            [PXDBString(30, IsUnicode = true)]
            [PXUIField(DisplayName = "Item Class ID", Visibility = PXUIVisibility.SelectorVisible)]
            [PXDimensionSelector(INItemClass.Dimension, typeof(INItemClass.itemClassCD), DescriptionField = typeof(INItemClass.descr), ValidComboRequired = true)]
            public virtual string ItemClassCD
            {
                get { return this._ItemClassCD; }
                set { this._ItemClassCD = value; }
            }
            #endregion
            #region ItemClassCDWildcard
            public abstract class itemClassCDWildcard : PX.Data.BQL.BqlString.Field<itemClassCDWildcard> { }
            [PXString(IsUnicode = true)]
            [PXUIField(Visible = false, Visibility = PXUIVisibility.Invisible)]
            [PXDimension(INItemClass.Dimension, ParentSelect = typeof(Select<INItemClass>), ParentValueField = typeof(INItemClass.itemClassCD), AutoNumbering = false)]
            public virtual string ItemClassCDWildcard
            {
                get { return ItemClassTree.MakeWildcard(ItemClassCD); }
                set { }
            }
            #endregion
            #region InventoryID
            public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

            protected Int32? _InventoryID;
            [StockItem]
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
            #region SiteID
            public abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID> { }

            protected Int32? _SiteID;
            [AMSite(DisplayName = "Warehouse ID")]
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
            #region RequestedOnStartDate
            public abstract class requestedOnStartDate : PX.Data.BQL.BqlDateTime.Field<requestedOnStartDate> { }

            protected DateTime? _RequestedOnStartDate;
            [PXDBDate]
            [PXUIField(DisplayName = "Requested On Start Date")]
            public virtual DateTime? RequestedOnStartDate
            {
                get
                {
                    return this._RequestedOnStartDate;
                }
                set
                {
                    this._RequestedOnStartDate = value;
                }
            }
            #endregion
            #region RequestedOnEndDate
            public abstract class requestedOnEndDate : PX.Data.BQL.BqlDateTime.Field<requestedOnEndDate> { }

            protected DateTime? _RequestedOnEndDate;
            [PXDBDate]
            [PXUIField(DisplayName = "Requested On End Date")]
            public virtual DateTime? RequestedOnEndDate
            {
                get
                {
                    return this._RequestedOnEndDate;
                }
                set
                {
                    this._RequestedOnEndDate = value;
                }
            }
            #endregion
            #region CustomerID
            public abstract class customerID : PX.Data.BQL.BqlInt.Field<customerID> { }

            protected Int32? _CustomerID;
            [Customer]
            public virtual Int32? CustomerID
            {
                get
                {
                    return this._CustomerID;
                }
                set
                {
                    this._CustomerID = value;
                }
            }
            #endregion
            #region SOOrderType
            public abstract class sOOrderType : PX.Data.BQL.BqlString.Field<sOOrderType> { }

            protected String _SOOrderType;
            [PXDBString(2, IsFixed = true, InputMask = ">aa")]
            [PXSelector(typeof(Search<SOOrderType.orderType, Where<SOOrderType.active, Equal<boolTrue>>>))]
            [PXUIField(DisplayName = "SO Order Type", Visibility = PXUIVisibility.SelectorVisible)]
            public virtual String SOOrderType
            {
                get
                {
                    return this._SOOrderType;
                }
                set
                {
                    this._SOOrderType = value;
                }
            }
            #endregion
            #region SOOrderNbr
            public abstract class sOOrderNbr : PX.Data.BQL.BqlString.Field<sOOrderNbr> { }

            protected String _SOOrderNbr;
            [PXDBString(15, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCC")]
            [PXUIField(DisplayName = "SO Order Nbr.", Visibility = PXUIVisibility.SelectorVisible)]
			[PXSelector(typeof(Search2<SOOrder.orderNbr,
				InnerJoin<Branch, On<Branch.branchID, Equal<SOOrder.branchID>>>,
				Where<SOOrder.orderType, Equal<Current<ProductionOrdersCreateFilter.sOOrderType>>>>))]
			[PXRestrictor(typeof(Where<Branch.baseCuryID, Equal<Current<AccessInfo.baseCuryID>>>), Messages.BranchBaseCurrencyDiscrepancy)]
			public virtual String SOOrderNbr
            {
                get
                {
                    return this._SOOrderNbr;
                }
                set
                {
                    this._SOOrderNbr = value;
                }
            }
            #endregion
            #region OrderType
            public abstract class orderType : PX.Data.BQL.BqlString.Field<orderType> { }

            protected String _OrderType;
            [AMOrderTypeField(Visibility = PXUIVisibility.SelectorVisible, DisplayName = "Prod. Order Type")]
            [PXRestrictor(typeof(Where<AMOrderType.active, Equal<True>>), PX.Objects.SO.Messages.OrderTypeInactive)]
            [AMOrderTypeSelector]
            public virtual String OrderType
            {
                get
                {
                    return this._OrderType;
                }
                set
                {
                    this._OrderType = value;
                }
            }
            #endregion
            #region ProdOrdID
            public abstract class prodOrdID : PX.Data.BQL.BqlString.Field<prodOrdID> { }

            protected String _ProdOrdID;
            [ProductionNbr(Visibility = PXUIVisibility.SelectorVisible)]
            [ProductionOrderSelector(typeof(ProductionOrdersCreateFilter.orderType), true)]
            [PX.Data.EP.PXFieldDescription]
            public virtual String ProdOrdID
            {
                get
                {
                    return this._ProdOrdID;
                }
                set
                {
                    this._ProdOrdID = value;
                }
            }
            #endregion
			#region CreateSubAssemblyOrders
			/// <inheritdoc cref="CreateSubAssemblyOrders"/>
			public abstract class createSubAssemblyOrders : PX.Data.BQL.BqlBool.Field<createSubAssemblyOrders> { }

			/// <summary>
			/// Indicate whether it need to create sub assemblies related to current production order while creating it.
			/// </summary>
			[PXBool]
			[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
			[PXUIField(DisplayName = "Generate Orders for Subassemblies", Enabled = true)]
			public bool? CreateSubAssemblyOrders { get; set; }
			#endregion
			#region IsOverrideWarehouse
			public abstract class isOverrideWarehouse : PX.Data.BQL.BqlBool.Field<isOverrideWarehouse> { }

			/// <inheritdoc cref="CreateProdFilter.OverrideWarehouse"/>
			[PXDBBool]
			[PXDefault(false)]
			public virtual Boolean? IsOverrideWarehouse { get; set; }
			#endregion
			#region OverrideWarehouse
			public abstract class overrideWarehouse : PX.Data.BQL.BqlInt.Field<overrideWarehouse> { }

			/// <inheritdoc cref="CreateProdFilter.SiteID"/>
			[PXDBInt]
			public virtual Int32? OverrideWarehouse { get; set; }
			#endregion
			#region OverrideLocation
			public abstract class overrideLocation : PX.Data.BQL.BqlInt.Field<overrideLocation> { }

			/// <inheritdoc cref="CreateProdFilter.LocationID"/>
			[PXDBInt]
			public virtual Int32? OverrideLocation { get; set; }
			#endregion
        }


        /// <summary>
        /// Specialized version of the Projection Attribute. Defines Projection as <br/>
		/// a select of <see cref="INItemPlan"/> Join <see cref="INPlanType"/> Join <see cref="InventoryItem"/> Join <see cref="INUnit"/> Left Join <see cref="INItemSite"/> <br/>
		/// filtered by <see cref="InventoryItem.productWorkgroupID"/> and <see cref="InventoryItem.productManagerID"/> according to the values <br/>
		/// in the <see cref="ProductionOrdersCreateFilter"/>: <br/>
		/// 1. <see cref="ProductionOrdersCreateFilter.ownerID"/> is null or <see cref="ProductionOrdersCreateFilter.ownerID"/> = <see cref="InventoryItem.productManagerID"/> <br/>
		/// 2. <see cref="ProductionOrdersCreateFilter.workGroupID"/> is null or <see cref="ProductionOrdersCreateFilter.workGroupID"/> = <see cref="InventoryItem.productWorkgroupID"/><br/>
		/// 3. <see cref="ProductionOrdersCreateFilter.myWorkGroup"/> = false or <see cref="InventoryItem.productWorkgroupID"/> = InMember&lt;<see cref="ProductionOrdersCreateFilter.currentOwnerID"/>&gt;<br/>
		/// 4. <see cref="InventoryItem.productWorkgroupID"/> is null or <see cref="InventoryItem.productWorkgroupID"/> = Owened&lt;<see cref="ProductionOrdersCreateFilter.currentOwnerID"/>&gt;<br/>
        /// </summary>
        public class ProductionOrdersCreateFilterProjectionAttribute : PX.TM.OwnedFilter.ProjectionAttribute
        {
            /// <summary>
            /// Default ctor
            /// </summary>
			public ProductionOrdersCreateFilterProjectionAttribute()
                : base(typeof(ProductionOrdersCreateFilter),
                BqlCommand.Compose(
            typeof(Select2<,,>),
                typeof(INItemPlan),
                typeof(InnerJoin<INPlanType, On<INPlanType.planType, Equal<INItemPlan.planType>>,
                InnerJoin<InventoryItem, On<InventoryItem.inventoryID, Equal<INItemPlan.inventoryID>>,
				InnerJoin<INSite, On<INSite.siteID, Equal<INItemPlan.siteID>>,
				InnerJoin<INUnit, On<INUnit.inventoryID, Equal<InventoryItem.inventoryID>, And<INUnit.fromUnit, Equal<InventoryItem.salesUnit>, And<INUnit.toUnit, Equal<InventoryItem.baseUnit>>>>,
                LeftJoin<SOLineSplit, On<SOLineSplit.planID, Equal<INItemPlan.planID>>,
				LeftJoin<AMProdMatlSplit, On<AMProdMatlSplit.planID, Equal<INItemPlan.planID>>,
                LeftJoin<SOLine, On<SOLineSplit.orderType, Equal<SOLine.orderType>, And<SOLineSplit.orderNbr, Equal<SOLine.orderNbr>, And<SOLineSplit.lineNbr, Equal<SOLine.lineNbr>>>>,
                LeftJoin<PX.Objects.IN.S.INItemSite, On<PX.Objects.IN.S.INItemSite.inventoryID, Equal<INItemPlan.inventoryID>, And<PX.Objects.IN.S.INItemSite.siteID, Equal<INItemPlan.siteID>>>>>>>>>>>),
            typeof(Where2<,>),
            typeof(Where<INItemPlan.fixedSource, Equal<INReplenishmentSource.manufactured>,
                      And<INPlanType.isFixed, Equal<True>, 
                      And<INPlanType.isDemand, Equal<True>,
                      And<Where<INItemPlan.supplyPlanID, IsNull,
                              And<Where<INItemPlan.planType, Equal<INPlanConstants.planM8>,
                                     Or<INItemPlan.planType, Equal<INPlanConstants.planMA>>>>>>>>>),
            typeof(And<>),
            PX.TM.OwnedFilter.ProjectionAttribute.ComposeWhere(
            typeof(ProductionOrdersCreateFilter),
            typeof(InventoryItem.productWorkgroupID),
            typeof(InventoryItem.productManagerID))))
            {
            }
        }
    }

	/// <summary>
	/// A projection that uses the "Mark for Production" data in the <see cref="INItemPlan"/> class for processing data on the Create Production Orders (AM510000) form (corresponding to the <see cref="CreateProductionOrdersProcess"/> graph).
	/// </summary>
	[CreateProductionOrdersProcess.ProductionOrdersCreateFilterProjection]
    [Serializable]
    [PXCacheName(Messages.AMFixedDemand)]
    public class AMFixedDemand : INItemPlan
    {
        #region Selected
        public new abstract class selected : PX.Data.BQL.BqlBool.Field<selected> { }

        #endregion
        #region InventoryID
        public new abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

        #endregion
        #region SiteID
        public new abstract class siteID : PX.Data.BQL.BqlInt.Field<siteID> { }

        #endregion
        #region PlanDate
        public new abstract class planDate : PX.Data.BQL.BqlDateTime.Field<planDate> { }

        [PXDBDate]
        [PXDefault]
        [PXUIField(DisplayName = "Requested On")]
        public override DateTime? PlanDate
        {
            get
            {
                return this._PlanDate;
            }
            set
            {
                this._PlanDate = value;
            }
        }
        #endregion
        #region PlanID
        public new abstract class planID : PX.Data.BQL.BqlLong.Field<planID> { }

        #endregion
        #region FixedSource
        public new abstract class fixedSource : PX.Data.BQL.BqlString.Field<fixedSource> { }

        [PXDBString(1, IsFixed = true)]
        [PXUIField(DisplayName = "Fixed Source", Enabled = false)]
        [PXDefault(INReplenishmentSource.Manufactured, PersistingCheck = PXPersistingCheck.Nothing)]
        [INReplenishmentSource.INPlanList]
        public override String FixedSource
        {
            get
            {
                return this._FixedSource;
            }
            set
            {
                this._FixedSource = value;
            }
        }
        #endregion
        #region PlanType
        public new abstract class planType : PX.Data.BQL.BqlString.Field<planType> { }

        [PXDBString(2, IsFixed = true)]
        [PXDefault]
        [PXUIField(DisplayName = "Plan Type")]
        [PXSelector(typeof(Search<INPlanType.planType>), CacheGlobal = true, DescriptionField = typeof(INPlanType.descr))]
        public override String PlanType
        {
            get
            {
                return this._PlanType;
            }
            set
            {
                this._PlanType = value;
            }
        }
        #endregion
        #region SubItemID
        public new abstract class subItemID : PX.Data.BQL.BqlInt.Field<subItemID> { }

        #endregion
        #region LocationID
        public new abstract class locationID : PX.Data.BQL.BqlInt.Field<locationID> { }

        #endregion
        #region LotSerialNbr
        public new abstract class lotSerialNbr : PX.Data.BQL.BqlString.Field<lotSerialNbr> { }

        #endregion
        #region PlanQty
        public new abstract class planQty : PX.Data.BQL.BqlDecimal.Field<planQty> { }

        [PXDBQuantity]
        [PXDefault(TypeCode.Decimal, "0.0")]
        [PXUIField(DisplayName = "Requested Qty.")]
        public override Decimal? PlanQty
        {
            get
            {
                return this._PlanQty;
            }
            set
            {
                this._PlanQty = value;
            }
        }
        #endregion
        #region UOM
        public new abstract class uOM : PX.Data.BQL.BqlString.Field<uOM> { }

        protected String _UOM;
        [PXDBString(BqlField = typeof(INUnit.fromUnit))]
        [PXUIField(DisplayName = "UOM")]
        public override String UOM
        {
            get
            {
                return this._UOM;
            }
            set
            {
                this._UOM = value;
            }
        }
        #endregion
        #region UnitMultDiv
        public abstract class unitMultDiv : PX.Data.BQL.BqlString.Field<unitMultDiv> { }

        protected String _UnitMultDiv;
        [PXDBString(1, IsFixed = true, BqlField = typeof(INUnit.unitMultDiv))]
        public virtual String UnitMultDiv
        {
            get
            {
                return this._UnitMultDiv;
            }
            set
            {
                this._UnitMultDiv = value;
            }
        }
        #endregion
        #region UnitRate
        public abstract class unitRate : PX.Data.BQL.BqlDecimal.Field<unitRate> { }

        protected Decimal? _UnitRate;
        [PXDBDecimal(6, BqlField = typeof(INUnit.unitRate))]
        public virtual Decimal? UnitRate
        {
            get
            {
                return this._UnitRate;
            }
            set
            {
                this._UnitRate = value;
            }
        }
        #endregion
        #region PlanUnitQty
        public abstract class planUnitQty : PX.Data.BQL.BqlDecimal.Field<planUnitQty> { }

        protected Decimal? _PlanUnitQty;
        [PXDBCalced(typeof(Switch<Case<Where<INUnit.unitMultDiv, Equal<MultDiv.divide>>, Mult<INItemPlan.planQty, INUnit.unitRate>>, Div<INItemPlan.planQty, INUnit.unitRate>>), typeof(decimal))]
        [PXQuantity]
        public virtual Decimal? PlanUnitQty
        {
            get
            {
                return this._PlanUnitQty;
            }
            set
            {
                this._PlanUnitQty = value;
            }
        }
        #endregion
        #region OrderQty
        public abstract class orderQty : PX.Data.BQL.BqlDecimal.Field<orderQty> { }

        protected Decimal? _OrderQty;
        [PXQuantity]
        [PXUIField(DisplayName = "Quantity")]
        public virtual Decimal? OrderQty
        {
            [PXDependsOnFields(typeof(planUnitQty))]
            get
            {
                return this._OrderQty ?? this._PlanUnitQty;
            }
            set
            {
                this._OrderQty = value;
            }
        }
        #endregion
        #region RefNoteID
        public new abstract class refNoteID : PX.Data.BQL.BqlGuid.Field<refNoteID> { }

        [PXRefNote]
        [PXUIField(DisplayName = "Reference Nbr.")]
        public override Guid? RefNoteID
        {
            get
            {
                return this._RefNoteID;
            }
            set
            {
                this._RefNoteID = value;
            }
        }
        #endregion
        #region Hold
        public new abstract class hold : PX.Data.BQL.BqlBool.Field<hold> { }

        #endregion
        #region InventoryID_InventoryItem_descr
        public abstract class inventoryID_InventoryItem_descr : PX.Data.BQL.BqlString.Field<inventoryID_InventoryItem_descr> { }

        #endregion
        #region SiteID_INSite_descr
        public abstract class siteID_INSite_descr : PX.Data.BQL.BqlString.Field<siteID_INSite_descr> { }

        #endregion
        #region AddLeadTimeDays
        public abstract class addLeadTimeDays : PX.Data.BQL.BqlShort.Field<addLeadTimeDays> { }

        protected Int16? _AddLeadTimeDays;
        [PXShort]
        [PXUIField(DisplayName = "Add. Lead Time (Days)")]
        public virtual Int16? AddLeadTimeDays
        {
            get
            {
                return this._AddLeadTimeDays;
            }
            set
            {
                this._AddLeadTimeDays = value;
            }
        }
        #endregion
        #region AlternateID
        public abstract class alternateID : PX.Data.BQL.BqlString.Field<alternateID> { }

        protected String _AlternateID;
        [PXUIField(DisplayName = "Alternate ID")]
        [PXDBString(50, IsUnicode = true, InputMask = "", BqlField = typeof(SOLine.alternateID))]
        public virtual String AlternateID
        {
            get
            {
                return this._AlternateID;
            }
            set
            {
                this._AlternateID = value;
            }
        }
        #endregion
        #region SOOrderType
        public abstract class sOOrderType : PX.Data.BQL.BqlString.Field<sOOrderType> { }

        protected String _SOOrderType;
        [PXDBString(2, IsFixed = true, BqlField = typeof(SOLine.orderType))]
        [PXUIField(DisplayName = "SO Order Type", Enabled = false)]
        [PXSelector(typeof(Search<SOOrderType.orderType>))]
        public virtual String SOOrderType
        {
            get { return this._SOOrderType; }
            set { this._SOOrderType = value; }
        }
        #endregion
        #region SOOrderNbr
        public abstract class sOOrderNbr : PX.Data.BQL.BqlString.Field<sOOrderNbr> { }

        protected String _SOOrderNbr;
        [PXDBString(15, IsUnicode = true, BqlField = typeof(SOLine.orderNbr), InputMask = "")]
        [PXUIField(DisplayName = "SO Order Nbr.", Enabled = false)]
        [PXSelector(typeof(Search<SOOrder.orderNbr,
            Where<SOOrder.orderType, Equal<Optional<AMFixedDemand.sOOrderType>>>>))]
        public virtual String SOOrderNbr
        {
            get { return this._SOOrderNbr; }
            set { this._SOOrderNbr = value; }
        }
        #endregion
        #region SOLineNbr
        public abstract class sOLineNbr : PX.Data.BQL.BqlInt.Field<sOLineNbr> { }

        protected Int32? _SOLineNbr;
        [PXDBInt(BqlField = typeof(SOLine.lineNbr))]
        [PXUIField(DisplayName = "Line Nbr.", Enabled = false)]
        public virtual Int32? SOLineNbr
        {
            get { return this._SOLineNbr; }
            set { this._SOLineNbr = value; }
        }
        #endregion
        #region AMOrderType
        public abstract class aMOrderType : PX.Data.BQL.BqlString.Field<aMOrderType> { }

        protected String _AMOrderType;
        [PXDBString(2, IsFixed = true, BqlField = typeof(AMProdMatlSplit.orderType))]
        [PXUIField(DisplayName = "Prod. Order Type", Enabled = false)]
        [AMOrderTypeSelector]
        public virtual String AMOrderType
        {
            get { return this._AMOrderType; }
            set { this._AMOrderType = value; }
        }
        #endregion
        #region AMProdOrdID
        public abstract class aMProdOrdID : PX.Data.BQL.BqlString.Field<aMProdOrdID> { }

        protected String _AMProdOrdID;
        [PXDBString(15, IsUnicode = true, BqlField = typeof(AMProdMatlSplit.prodOrdID), InputMask = "")]
        [PXUIField(DisplayName = "Production Nbr.", Enabled = false)]
        [ProductionOrderSelector(typeof(AMFixedDemand.aMOrderType), true, ValidateValue = false)]
        public virtual String AMProdOrdID
        {
            get { return this._AMProdOrdID; }
            set { this._AMProdOrdID = value; }
        }
        #endregion
        #region AMOperationID
        public abstract class aMOperationID : PX.Data.BQL.BqlInt.Field<aMOperationID> { }

        protected Int32? _AMOperationID;
        [PXDBInt(BqlField = typeof(AMProdMatlSplit.operationID))]
        [PXUIField(DisplayName = "Prod. Operation ID", Enabled = false)]
        [PXSelector(typeof(Search<AMProdOper.operationID,
                Where<AMProdOper.orderType, Equal<Optional<AMFixedDemand.aMOrderType>>,
                    And<AMProdOper.prodOrdID, Equal<Current<AMFixedDemand.aMProdOrdID>>>>>),
            SubstituteKey = typeof(AMProdOper.operationCD))]
        public virtual Int32? AMOperationID
        {
            get { return this._AMOperationID; }
            set { this._AMOperationID = value; }
        }
        #endregion
        #region AMLineID
        public abstract class aMLineID : PX.Data.BQL.BqlInt.Field<aMLineID> { }

        protected Int32? _AMLineID;
        [PXDBInt(BqlField = typeof(AMProdMatlSplit.lineID))]
        [PXUIField(DisplayName = "Prod. LineID", Enabled = false)]
        public virtual Int32? AMLineID
        {
            get { return this._AMLineID; }
            set { this._AMLineID = value; }
        }
        #endregion
		#region AMProdCreate
        public abstract class amProdCreate : PX.Data.BQL.BqlBool.Field<amProdCreate> { }

		/// <inheritdoc cref="AMProdMatlSplit.ProdCreate"/>
        [PXDBBool(BqlField = typeof(AMProdMatlSplit.prodCreate))]
        public virtual Boolean? AMProdCreate { get; set; }
        #endregion
        #region Descr
        public abstract class descr : PX.Data.BQL.BqlString.Field<descr> { }

        protected String _Descr;
        [PXDBString(256, IsUnicode = true, BqlField = typeof(SOLine.tranDesc))]
        [PXUIField(DisplayName = "Description", Enabled = false, Visible = false)]
        public virtual String Descr
        {
            get
            {
                return this._Descr;
            }
            set
            {
                this._Descr = value;
            }
        }
        #endregion
		#region NoteID
		public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }
		[PXNote(BqlTable = typeof(SOLine))]
		public virtual Guid? NoteID { get; set; }
		#endregion
		#region CreateSubAssemblyOrders
		/// <inheritdoc cref="createSubAssemblyOrders"/>
        public abstract class createSubAssemblyOrders : PX.Data.BQL.BqlBool.Field<createSubAssemblyOrders> { }

		/// <summary>
		/// Indicate whether it need to create sub assemblies related to current production order while creating it.
		/// </summary>
        [PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Generate Orders for Subassemblies", Enabled = true)]
        public bool? CreateSubAssemblyOrders { get; set; }
        #endregion
    }

	[PXHidden]
	[PXProjection(typeof(Select2<AMConfigurationResults,
		LeftJoin<AMConfiguration, On<AMConfiguration.configurationID, Equal<AMConfigurationResults.configurationID>,
				And<AMConfiguration.revision, Equal<AMConfigurationResults.revision>>>>>), Persistent = false)]
	public class SOLineDemandConfiguration : PXBqlTable, PX.Data.IBqlTable
	{
		#region OrdLineRef
		/// <summary>
		/// <inheritdoc cref="AMConfigurationResults.ordLineRef"/>
		/// </summary>
        public abstract class ordLineRef : PX.Data.BQL.BqlInt.Field<ordLineRef> { }

        protected int? _OrdLineRef;
		/// <summary>
		/// <inheritdoc cref="AMConfigurationResults.OrdLineRef"/>
		/// </summary>
        [PXDBInt(BqlField = typeof(AMConfigurationResults.ordLineRef))]
        [PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
        public virtual int? OrdLineRef
        {
            get
            {
                return this._OrdLineRef;
            }
            set
            {
                this._OrdLineRef = value;
            }
        }
        #endregion
        #region OrdTypeRef
		/// <summary>
		/// <inheritdoc cref="AMConfigurationResults.ordTypeRef"/>
		/// </summary>
        public abstract class ordTypeRef : PX.Data.BQL.BqlString.Field<ordTypeRef> { }

        protected String _OrdTypeRef;
		/// <summary>
		/// <inheritdoc cref="AMConfigurationResults.OrdTypeRef"/>
		/// </summary>
        [PXDBString(BqlField = typeof(AMConfigurationResults.ordTypeRef))]
        [PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
        public virtual String OrdTypeRef
        {
            get
            {
                return this._OrdTypeRef;
            }
            set
            {
                this._OrdTypeRef = value;
            }
        }
        #endregion
        #region OrdNbr
		/// <summary>
		/// <inheritdoc cref="AMConfigurationResults.ordNbrRef"/>
		/// </summary>
        public abstract class ordNbrRef : PX.Data.BQL.BqlString.Field<ordNbrRef> { }

        protected String _OrdNbrRef;
		/// <summary>
		/// <inheritdoc cref="AMConfigurationResults.OrdNbrRef"/>
		/// </summary>
        [PXDBString(BqlField = typeof(AMConfigurationResults.ordNbrRef))]
        [PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
        public virtual String OrdNbrRef
        {
            get
            {
                return this._OrdNbrRef;
            }
            set
            {
                this._OrdNbrRef = value;
            }
        }
        #endregion
		#region ConfigResultsID
		/// <summary>
		/// <inheritdoc cref="AMConfigurationResults.configResultsID"/>
		/// </summary>
        public abstract class configResultsID : PX.Data.BQL.BqlInt.Field<configResultsID> { }

        protected int? _ConfigResultsID;
		/// <summary>
		/// <inheritdoc cref="AMConfigurationResults.ConfigResultsID"/>
		/// </summary>
        [PXDBIdentity(BqlField = typeof(AMConfigurationResults.configResultsID))]
        public virtual int? ConfigResultsID
        {
            get
            {
                return this._ConfigResultsID;
            }
            set
            {
                this._ConfigResultsID = value;
            }
        }
        #endregion
		#region Completed
		/// <summary>
		/// <inheritdoc cref="AMConfigurationResults.completed"/>
		/// </summary>
        public abstract class completed : PX.Data.BQL.BqlBool.Field<completed> { }

        protected bool? _Completed;
		/// <summary>
		/// <inheritdoc cref="AMConfigurationResults.Completed"/>
		/// </summary>
        [PXDBBool(BqlField = typeof(AMConfigurationResults.completed))]
        [PXDefault(false)]
        public virtual bool? Completed
        {
            get
            {
                return this._Completed;
            }
            set
            {
                this._Completed = value;
            }
        }
        #endregion
		#region IsCompletionRequired
		/// <summary>
		/// <inheritdoc cref="AMConfiguration.isCompletionRequired"/>
		/// </summary>
        public abstract class isCompletionRequired : PX.Data.BQL.BqlBool.Field<isCompletionRequired> { }

        protected bool? _IsCompletionRequired;
		/// <summary>
		/// <inheritdoc cref="AMConfiguration.IsCompletionRequired"/>
		/// </summary>
        [PXDBBool(BqlField = typeof(AMConfiguration.isCompletionRequired))]
        [PXDefault(typeof(AMConfiguratorSetup.isCompletionRequired))]
        public virtual bool? IsCompletionRequired
        {
            get
            {
                return this._IsCompletionRequired;
            }
            set
            {
                this._IsCompletionRequired = value;
            }
        }
        #endregion IsCompletionRequired
	}
}
