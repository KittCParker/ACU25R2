using System.Collections;
using PX.Objects.AM.Attributes;
using PX.Data;
using PX.Objects.IN;
using PX.Objects.GL;
using PX.Data.WorkflowAPI;

namespace PX.Objects.AM
{
    /// <summary>
    /// MRP Exceptions
    /// </summary>
    public class MRPExcept : PXGraph<MRPExcept>
    {
        [PXFilterable]
        public PXSelectJoin<AMRPExceptions,
			InnerJoin<Branch, On<AMRPExceptions.branchID, Equal<Branch.branchID>>>,
			Where<Branch.baseCuryID, Equal<Current<AccessInfo.baseCuryID>>>> ExceptRecs;
        public PXSetup<AMRPSetup> Setup;

        // For cache attached
        [PXHidden]
        public PXSelect<AMProdOper> ProdOper;

        #region CacheAttahed

        //Changing the production order keys for display of related document
        [OperationIDField(IsKey = false, Visible = false, Enabled = false)]
        protected virtual void _(Events.CacheAttached<AMProdOper.operationID> e) { }

        //Changing the production order keys for display of related document
        [OperationCDField(IsKey = true, Visibility = PXUIVisibility.SelectorVisible)]
        protected virtual void _(Events.CacheAttached<AMProdOper.operationCD> e) { }

        #endregion

        public MRPExcept()
        {
            ExceptRecs.AllowInsert = false;
            ExceptRecs.AllowUpdate = false;
            ExceptRecs.AllowDelete = false;
        }

        public PXAction<AMRPExceptions> inventorySummary;

        [PXUIField(DisplayName = "Inventory Summary", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
        [PXButton]
        public virtual IEnumerable InventorySummary(PXAdapter adapter)
        {
            var line = ExceptRecs.Current;
            if (line == null)
            {
                return adapter.Get();
            }

            var item = (InventoryItem)PXSelectorAttribute.Select<AMRPExceptions.inventoryID>(ExceptRecs.Cache, line);
            if (item != null && item.StkItem == true)
            {
                var sbitem = (INSubItem)PXSelectorAttribute.Select<AMRPExceptions.subItemID>(ExceptRecs.Cache, line);
                InventorySummaryEnq.Redirect(item.InventoryID,
                                             sbitem != null ? sbitem.SubItemCD : null,
                                             line.SiteID,
                                             null);
            }
            return adapter.Get();
        }

        public PXAction<AMRPExceptions> inventoryAllocationDetails;

        [PXUIField(DisplayName = "Inventory Allocation Details", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
        [PXButton]
        public virtual IEnumerable InventoryAllocationDetails(PXAdapter adapter)
        {
            var line = ExceptRecs.Current;
            if (line == null)
            {
                return adapter.Get();
            }

            var item = (InventoryItem)PXSelectorAttribute.Select<AMRPExceptions.inventoryID>(ExceptRecs.Cache, line);
            if (item != null && item.StkItem == true)
            {
                var sbitem = (INSubItem)PXSelectorAttribute.Select<AMRPExceptions.subItemID>(ExceptRecs.Cache, line);
                InventoryAllocDetEnq.Redirect(item.InventoryID,
                    sbitem != null ? sbitem.SubItemCD : null,
                    null,
                    line.SiteID,
                    null);
            }
            return adapter.Get();
        }

        public PXAction<AMRPExceptions> mrpDetailInquiry;

        [PXUIField(DisplayName = AM.Messages.MRPDetailInquiry, MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select)]
        [PXButton]
        public virtual IEnumerable MrpDetailInquiry(PXAdapter adapter)
        {
            var line = ExceptRecs.Current;
            if (line == null)
            {
                return adapter.Get();
            }

            MRPDetail.Redirect(new InvLookup
            {
                InventoryID = line.InventoryID,
                SiteID = line.SiteID,
                SubItemID = AM.InventoryHelper.SubItemFeatureEnabled ? line.SubItemID : null
            });

            return adapter.Get();
        }

		public sealed override void Configure(PXScreenConfiguration config) =>
			Configure(config.GetScreenConfigurationContext<MRPExcept, AM.AMRPExceptions>());
		protected static void Configure(WorkflowContext<MRPExcept, AM.AMRPExceptions> context)
		{
			context.AddScreenConfigurationFor(screen =>
			{
				return screen
					.WithActions(actions =>
					{
						#region Side Panels

						actions.AddNew("ShowMRPDetailInquiry", a => a
							.DisplayName("Results by Item")
							.IsSidePanelScreen(sp => sp
								.NavigateToScreen<MRPDetail>()
								.WithIcon("visibility")
								.WithAssignments(ass =>
								{
									ass.Add(nameof(AMRPExceptions.InventoryID), e => e.SetFromField<AMRPExceptions.inventoryID>());
									ass.Add(nameof(AMRPExceptions.SiteID), e => e.SetFromField<AMRPExceptions.siteID>());
								})));
						#endregion
					});
			});
		}

	}
}
