using PX.CS.Contracts.Interfaces;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.SO;
using System.Linq;

namespace PX.Objects.FS
{
    public class SM_SOOrderEntryExternalTax : PXGraphExtension<SOOrderEntryExternalTax, SOOrderEntry>
    {
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<FeaturesSet.serviceManagementModule>();
        }

        public delegate IAddressLocation GetFromAddressLineDelegate(SOOrder order, SOLine line);
        public delegate IAddressLocation GetToAddressLineDelegate(SOOrder order, SOLine line);

        /// Overrides <seealso cref="SOOrderEntryExternalTax.GetFromAddress(SOOrder, SOLine)"/>
        [PXOverride]
        public IAddressLocation GetFromAddress(SOOrder order, SOLine line,
            GetFromAddressLineDelegate base_GetFromAddress) // TODO: use generic delegate instead (Action<...> or Func<...>)
        {
            string srvOrderType;
            string refNbr;
            GetServiceOrderKeys(line, out srvOrderType, out refNbr);

            if (string.IsNullOrEmpty(refNbr) == false && line.SiteID == null)
            {
                IAddressLocation returnAddress = null;

                returnAddress = PXSelectJoin<FSAddress,
                                InnerJoin<
                                    FSBranchLocation,
                                    On<FSBranchLocation.branchLocationAddressID, Equal<FSAddress.addressID>>,
                                InnerJoin<FSServiceOrder, 
                                    On<FSServiceOrder.branchLocationID, Equal<FSBranchLocation.branchLocationID>>>>,
                                Where<
                                    FSServiceOrder.srvOrdType, Equal<Required<FSServiceOrder.srvOrdType>>,
                                    And<FSServiceOrder.refNbr, Equal<Required<FSServiceOrder.refNbr>>>>>
                                    .Select(Base, srvOrderType, refNbr)
                                    .RowCast<FSAddress>()
                                    .FirstOrDefault();
                
                return returnAddress;
            }

            return base_GetFromAddress(order, line);
        }

        /// Overrides <seealso cref="SOOrderEntryExternalTax.GetToAddress(SOOrder, SOLine)"/>
        [PXOverride]
        public IAddressLocation GetToAddress(SOOrder order, SOLine line,
            GetToAddressLineDelegate base_GetToAddress) // TODO: use generic delegate instead (Action<...> or Func<...>)
        {
            string srvOrderType;
            string refNbr;
            GetServiceOrderKeys(line, out srvOrderType, out refNbr);

            if (string.IsNullOrEmpty(refNbr) == false)
            {
                IAddressLocation returnAddress = null;

                returnAddress = PXSelectJoin<FSAddress,
                                InnerJoin<FSServiceOrder,
                                    On<FSServiceOrder.serviceOrderAddressID, Equal<FSAddress.addressID>>>,
                                Where<
                                    FSServiceOrder.srvOrdType, Equal<Required<FSServiceOrder.srvOrdType>>,
                                    And<FSServiceOrder.refNbr, Equal<Required<FSServiceOrder.refNbr>>>>>
                                    .Select(Base, srvOrderType, refNbr)
                                    .RowCast<FSAddress>()
                                    .FirstOrDefault();

                return returnAddress;
            }
            
            return base_GetToAddress(order, line);
        }

        protected void GetServiceOrderKeys(SOLine line, out string srvOrderType, out string refNbr)
        {
            FSxSOLine row = PXCache<SOLine>.GetExtension<FSxSOLine>(line);
            srvOrderType = row?.SrvOrdType;
            refNbr = row?.ServiceOrderRefNbr;
        }
    }
}
