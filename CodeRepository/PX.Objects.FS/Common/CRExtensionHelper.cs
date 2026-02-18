using PX.Data;
using PX.Objects.EP;

namespace PX.Objects.FS
{
    public static class CRExtensionHelper
    {
		public static void LaunchEmployeeBoard(PXGraph graph, string refNbr, string srvOrdType)
		{
			if (refNbr == null)
			{
				return;
			}

			ServiceOrderEntry graphServiceOrder = PXGraph.CreateInstance<ServiceOrderEntry>();

			graphServiceOrder.ServiceOrderRecords.Current = graphServiceOrder.ServiceOrderRecords
							.Search<FSServiceOrder.refNbr>(refNbr, srvOrdType);

			graphServiceOrder.OpenEmployeeBoard();
		}

		public static void LaunchServiceOrderScreen(PXGraph graph, string refNbr, string srvOrdType)
		{
			if (refNbr == null)
			{
				return;
			}

			ServiceOrderEntry graphServiceOrder = PXGraph.CreateInstance<ServiceOrderEntry>();

			graphServiceOrder.ServiceOrderRecords.Current = graphServiceOrder.ServiceOrderRecords
							.Search<FSServiceOrder.refNbr>(refNbr, srvOrdType);

			throw new PXRedirectRequiredException(graphServiceOrder, null) { Mode = PXBaseRedirectException.WindowMode.NewWindow };
		}

        public static FSSrvOrdType GetServiceOrderType(PXGraph graph, string srvOrdType)
        {
            if (string.IsNullOrEmpty(srvOrdType))
            {
                return null;
            }

            return PXSelect<FSSrvOrdType,
                   Where<
                       FSSrvOrdType.srvOrdType, Equal<Required<FSSrvOrdType.srvOrdType>>>>
                   .Select(graph, srvOrdType);
        }

        public static int? GetSalesPersonID(PXGraph graph, int? ownerID)
        {
            EPEmployee epeEmployeeRow = PXSelect<EPEmployee,
                                        Where<
                                            EPEmployee.defContactID, Equal<Required<EPEmployee.defContactID>>>>
                                        .Select(graph, ownerID);

            if (epeEmployeeRow != null)
            {
                return epeEmployeeRow.SalesPersonID;
            }

            return null;
        }

        public static FSServiceOrder InitNewServiceOrder(string srvOrdType, string sourceType)
        {
            FSServiceOrder fsServiceOrderRow = new FSServiceOrder();
            fsServiceOrderRow.SrvOrdType = srvOrdType;
            fsServiceOrderRow.SourceType = sourceType;

            return fsServiceOrderRow;
        }

        public static FSServiceOrder GetRelatedServiceOrder(PXGraph graph, PXCache chache, IBqlTable crTable, string refNbr, string srvOrdType)
        {
            FSServiceOrder fsServiceOrderRow = null;

            if (refNbr != null && chache.GetStatus(crTable) != PXEntryStatus.Inserted)
            {
                fsServiceOrderRow = PXSelect<FSServiceOrder,
                                    Where<
                                        FSServiceOrder.refNbr, Equal<Required<FSServiceOrder.refNbr>>,
										And<FSServiceOrder.srvOrdType, Equal<Required<FSServiceOrder.srvOrdType>>>>>
                                    .Select(graph, refNbr, srvOrdType);
            }

            return fsServiceOrderRow;
        }
    }
}
