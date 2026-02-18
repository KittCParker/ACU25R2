using PX.CS.Contracts.Interfaces;
using PX.Data;
using PX.Objects.CS;
using System.Linq;
using PX.Objects.AP;

namespace PX.Objects.FS
{
    public class SM_APInvoiceEntryExternalTax : PXGraphExtension<APInvoiceEntryExternalTax, APInvoiceEntry>
    {
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<FeaturesSet.serviceManagementModule>();
        }

        public delegate IAddressLocation GetFromAddressLineDelegate(APInvoice invoice, APTran tran);
        public delegate IAddressLocation GetToAddressLineDelegate(APInvoice invoice, APTran tran);

        /// Overrides <seealso cref="APInvoiceEntryExternalTax.GetFromAddress(APInvoice, APTran)"/>
        [PXOverride]
        public IAddressLocation GetFromAddress(APInvoice invoice, APTran tran,
            GetFromAddressLineDelegate base_GetFromAddress) // TODO: use generic delegate instead (Action<...> or Func<...>)
        {
            string srvOrderType;
            string refNbr;
            GetServiceOrderKeys(tran, out srvOrderType, out refNbr);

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

            return base_GetFromAddress(invoice, tran);
        }

        /// Overrides <seealso cref="APInvoiceEntryExternalTax.GetToAddress(APInvoice, APTran)"/>
        [PXOverride]
        public IAddressLocation GetToAddress(APInvoice invoice, APTran tran,
            GetToAddressLineDelegate base_GetToAddress) // TODO: use generic delegate instead (Action<...> or Func<...>)
        {
            string srvOrderType;
            string refNbr;
            GetServiceOrderKeys(tran, out srvOrderType, out refNbr);

            if (string.IsNullOrEmpty(refNbr) == false)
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
            
            return base_GetToAddress(invoice, tran);
        }

        protected void GetServiceOrderKeys(APTran line, out string srvOrderType, out string refNbr)
        {
            FSxAPTran row = PXCache<APTran>.GetExtension<FSxAPTran>(line);
            srvOrderType = row?.SrvOrdType;
            refNbr = row?.ServiceOrderRefNbr;
        }
    }
}
