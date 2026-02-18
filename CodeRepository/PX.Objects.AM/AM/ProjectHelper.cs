using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AM.CacheExtensions;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.IN;
using PX.Objects.PM;
using PX.SP;

namespace PX.Objects.AM
{
	public static class ProjectHelper
    {
        /// <summary>
        /// Is the project module enabled
        /// </summary>
        /// <returns></returns>
        public static bool IsProjectFeatureEnabled()
        {
            return PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();
        }

        /// <summary>
        /// Does the account contain an account group (a project GL Account).
        /// </summary>
        public static bool IsProjectAcct(PXGraph graph, int? accountID)
        {
            if (accountID == null)
            {
                return false;
            }

            Account acct = PXSelect<Account, Where<Account.accountID, Equal<Required<Account.accountID>>>>.Select(graph, accountID);
            return acct?.AccountGroupID != null;
        }

        /// <summary>
        /// Does the account contain an account group (a project GL Account).
        /// Only query the account when the project module is enabled.
        /// </summary>
        public static bool IsProjectAcctWithProjectEnabled(PXGraph graph, int? accountID)
        {
            return IsProjectFeatureEnabled() && IsProjectAcct(graph, accountID);
        }

		internal static bool IsPMVisible(PXGraph graph)
        {
            if (graph != null && IsProjectFeatureEnabled() && !PortalHelper.IsPortalContext() && PXAccess.FeatureInstalled<CS.FeaturesSet.manufacturing>())
            {
                PMSetup setup = PXSelect<PMSetup>.Select(graph);
                var ext = setup?.GetExtension<PMSetupExt>();
                return ext?.VisibleInPROD == true;
            }
            
            return false;
        }

		public static void UpdateMaterialProjectFields(PXGraph graph, AMProdItem amProdItem)
		{
			if (!IsProjectFeatureEnabled())
				return;
			PXCache matlCache = graph.Caches<AMProdMatl>();

			foreach (AMProdMatl prodMatl in PXSelect<AMProdMatl,
						  Where<AMProdMatl.orderType, Equal<Required<AMProdMatl.orderType>>,
							  And<AMProdMatl.prodOrdID, Equal<Required<AMProdMatl.prodOrdID>>>>>
						  .Select(graph, amProdItem.OrderType, amProdItem.ProdOrdID))
			{
				prodMatl.UpdateProject = amProdItem.UpdateProject;
				if (amProdItem.UpdateProject != true)
				{
					prodMatl.CostCenterID = CostCenter.FreeStock;
					prodMatl.InventorySource = InventorySourceType.FreeStock;
				}
				else
				{
					matlCache.SetDefaultExt<AMProdMatl.inventorySource>(prodMatl);
					matlCache.SetStatus(prodMatl, PXEntryStatus.Held);
					prodMatl.ProjectID = amProdItem.ProjectID;
					if (matlCache.GetValuePending<AMProdMatl.taskID>(prodMatl) == null)
					{
						matlCache.SetValuePending<AMProdMatl.taskID>(prodMatl, PXCache.NotSetValue);
						matlCache.SetDefaultExt<AMProdMatl.taskID>(prodMatl);
					}
				}
				matlCache.Update(prodMatl);
			}
		}

		public static INLocation GetLocationSpecificProjectLocation(PXGraph graph, AMProdItem amProdItem)
		{
			var isNewReleaseProcess = InventoryHelper.IsNewReleaseProcess(graph);
			var cmd = new SelectFrom<INLocation>
				.Where<INLocation.siteID.IsEqual<@P.AsInt>
					.And<INLocation.projectID.IsEqual<@P.AsInt>
					.And<INLocation.taskID.IsEqual<@P.AsInt>
					.And<INLocation.productionValid.IsEqual<True>>>>>.View(graph);
			if (!isNewReleaseProcess)
			{
				cmd.WhereAnd<Where<INLocation.salesValid.IsEqual<True>>>();
			}
			var location = cmd.Select(amProdItem.SiteID, amProdItem.ProjectID, amProdItem.TaskID);
			if (location == null)
			{
				var cmd2 = new SelectFrom<INLocation>
								.Where<INLocation.projectID.IsEqual<@P.AsInt>
									.And<INLocation.taskID.IsEqual<@P.AsInt>
									.And<INLocation.productionValid.IsEqual<True>>>>.View(graph);
				if (!isNewReleaseProcess)
				{
					cmd.WhereAnd<Where<INLocation.salesValid.IsEqual<True>>>();
				}
				location = cmd2.Select(amProdItem.ProjectID, amProdItem.TaskID);
			}
			return location;
		}
    }
}
