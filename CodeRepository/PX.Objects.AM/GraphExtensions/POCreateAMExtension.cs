using System;
using System.Collections.Generic;
using System.Linq;

using PX.Data;
using PX.Data.BQL;

using PX.Objects.AM.CacheExtensions;
using PX.Objects.CS;
using PX.Objects.PO;
using PX.Objects.SO.POCreateExt;

namespace PX.Objects.AM.GraphExtensions
{
    /// <summary>
    /// MFG Extension to Create Purchase Orders screen
    /// </summary>
    public class POCreateAMExtension : PXGraphExtension<POCreateSOExtension, POCreate>
    {
        public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.manufacturing>();

        public override void Initialize()
        {
            base.Initialize();

            Base.FixedDemand.Join<
                LeftJoin<AMProdMatlSplitPlan, On<AMProdMatlSplitPlan.planID.IsEqual<POFixedDemand.planID>>>>();
            Base.FixedDemand.WhereAnd<Where<
                Brackets<
                    AMProdMatlSplitPlan.orderType.IsEqual<POCreateFilterExt.aMOrderType.FromCurrent>.
                    Or<POCreateFilterExt.aMOrderType.FromCurrent.IsNull>>.
                And<
                    AMProdMatlSplitPlan.prodOrdID.IsEqual<POCreateFilterExt.prodOrdID.FromCurrent>.
                    Or<POCreateFilterExt.prodOrdID.FromCurrent.IsNull>>
            >>();
        }

        /// Overrides <seealso cref="POCreate.GetFixedDemandFieldScope"/>
        [PXOverride]
        public IEnumerable<Type> GetFixedDemandFieldScope(
            Func<IEnumerable<Type>> base_GetFixedDemandFieldScope)
        {
            return base_GetFixedDemandFieldScope().Concat(new[]
            {
                typeof(AMProdMatlSplitPlan) // quite small DAC
            });
        }

        /// Overrides <seealso cref="POCreate.EnumerateAndPrepareFixedDemandRow"/>
        [PXOverride]
        public void EnumerateAndPrepareFixedDemandRow(PXResult<POFixedDemand> rec,
            Action<PXResult<POFixedDemand>> base_EnumerateAndPrepareFixedDemandRow)
        {
            base_EnumerateAndPrepareFixedDemandRow(rec);

            var demand = PXResult.Unwrap<POFixedDemand>(rec);
            var split = PXResult.Unwrap<AMProdMatlSplitPlan>(rec);

            if (split?.SplitLineNbr != null)
                demand.NoteID = split.NoteID;
        }

		/// <summary>
		/// Creates purchase orders based on the provided list of fixed demands and purchase date.
		/// This method processes the demands through the POCreate graph, captures any processing messages (errors, warnings, or info),
		/// and sets corresponding statuses on the PXProcessing cache for SelectedProdMatl. If any errors or warnings are encountered,
		/// a PXException is thrown with the concatenated error messages. Additionally, if a redirect exception is returned from the
		/// POCreate graph, it is re-thrown to handle navigation.
		/// </summary>
		/// <param name="poCreateGraph">The POCreate graph instance used to create the purchase orders.</param>
		/// <param name="list">A list of POFixedDemand objects representing the demands to process into purchase orders.</param>
		/// <param name="purchaseDate">The optional purchase date to use for the orders; if null, defaults may apply.</param>
		/// <exception cref="PXException">Thrown if any processing errors or warnings are detected in the messages.</exception>
		public static void POCreatePOOrders(POCreate poCreateGraph, List<POFixedDemand> list, DateTime? purchaseDate)
		{
			var originalIndexMap = list
				.Select((demand, idx) => new { demand, idx })
				.ToDictionary(x => x.demand, x => x.idx);

			var poredirect = poCreateGraph.CreatePOOrders(list, new POCreate.POCreateFilter { PurchDate = purchaseDate });
			PXLongOperationHelper.TraceProcessingMessages<POFixedDemand>();

			var processingMessages = PXLongOperationHelper.GetProcessingInfoMessages<POFixedDemand>();
			var errorMessages = new List<string>();
			var warningMessages = new List<string>();

			for (int i = 0; i < list.Count; i++)
			{
				var message = processingMessages.ElementAtOrDefault(i);
				if (message == null) continue;

				int originalIndex = originalIndexMap[list[i]];

				if (message.ErrorLevel == PXErrorLevel.Error || message.ErrorLevel == PXErrorLevel.RowError)
				{
					errorMessages.Add(message.Message);
					PXProcessing<SelectedProdMatl>.SetError(originalIndex, message.Message);
				}
				else if (message.ErrorLevel == PXErrorLevel.Warning || message.ErrorLevel == PXErrorLevel.RowWarning)
				{
					warningMessages.Add(message.Message);
					PXProcessing<SelectedProdMatl>.SetWarning(originalIndex, message.Message);
				}
				else
				{
					PXProcessing<SelectedProdMatl>.SetInfo(originalIndex, message.Message);
				}
			}

			if (errorMessages.Any() || warningMessages.Any())
			{
				throw new PXException(string.Join(" ", errorMessages));
			}

			if (poredirect != null)
			{
				throw poredirect;
			}
		}

		/// <summary>
		/// Create a PO using manual numbering
		/// </summary>
		public static void POCreatePOOrders(POCreate poCreateGraph, List<POFixedDemand> list, DateTime? purchaseDate, string manualOrdNbr)
        {
            PXGraph.InstanceCreated.AddHandler<POOrderEntry>(graph =>
                graph.RowInserting.AddAbstractHandler<POOrder>(e =>
                    e.Row.OrderNbr = manualOrdNbr));

            POCreatePOOrders(poCreateGraph, list, purchaseDate);
        }

        public PXAction<POCreate.POCreateFilter> viewProdDocument;
        [PXUIField(DisplayName = "viewProdDocument", MapEnableRights = PXCacheRights.Select, MapViewRights = PXCacheRights.Select, Enabled = true)]
        [PXButton(ImageKey = PX.Web.UI.Sprite.Main.Inquiry)]
        protected virtual System.Collections.IEnumerable ViewProdDocument(PXAdapter adapter)
        {
            var graph = GetProductionGraph(Base.FixedDemand?.Current);
            if (graph != null)
            {
                PXRedirectHelper.TryRedirect(graph, PXRedirectHelper.WindowMode.NewWindow);
            }

            return adapter.Get();
        }

        protected virtual PXGraph GetProductionGraph(POFixedDemand fixedDemand)
        {
            if (fixedDemand?.PlanID == null)
            {
                return null;
            }

            var prodMatlSplit = (AMProdMatlSplitPlan)PXSelect<AMProdMatlSplitPlan,
                    Where<AMProdMatlSplitPlan.planID, Equal<Required<AMProdMatlSplitPlan.planID>>>>
                .Select(Base, fixedDemand.PlanID);

            if (prodMatlSplit?.ProdOrdID == null)
            {
                return null;
            }

            var graph = PXGraph.CreateInstance<ProdMaint>();
            graph.ProdMaintRecords.Current = graph.ProdMaintRecords.Search<AMProdItem.prodOrdID>(prodMatlSplit.ProdOrdID, prodMatlSplit.OrderType);
            if (graph.ProdMaintRecords.Current == null)
            {
                return null;
            }

            return graph;
        }
    }
}
