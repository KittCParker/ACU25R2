using PX.CS.Contracts.Interfaces;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.CR;
using PX.Objects.IN;
using System.Linq;
using PX.Objects.AR;
using PX.Objects.FS.DAC;

namespace PX.Objects.FS
{
    public class SM_ARInvoiceEntryExternalTax : PXGraphExtension<ARInvoiceEntryExternalTax, ARInvoiceEntry>
    {
        public static bool IsActive()
        {
            return PXAccess.FeatureInstalled<FeaturesSet.serviceManagementModule>();
        }

        public delegate IAddressLocation GetFromAddressLineDelegate(ARInvoice invoice, ARTran tran);
        public delegate IAddressLocation GetToAddressLineDelegate(ARInvoice invoice, ARTran tran);

        /// Overrides <seealso cref="ARInvoiceEntryExternalTax.GetFromAddress(ARInvoice, ARTran)"/>
        [PXOverride]
        public IAddressLocation GetFromAddress(ARInvoice invoice, ARTran tran,
            GetFromAddressLineDelegate base_GetFromAddress) // TODO: use generic delegate instead (Action<...> or Func<...>)
        {
            string srvOrderType;
            string refNbr;
            GetServiceOrderKeys(tran, out srvOrderType, out refNbr);
            IAddressLocation returnAddress = null;

            if (string.IsNullOrEmpty(refNbr) == false && tran.SiteID == null)
            {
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
            }
            else if (string.IsNullOrEmpty(refNbr) == false && tran.SiteID != null)
            {
                returnAddress = PXSelectJoin<Address,
                                InnerJoin<INSite, On<Address.addressID, Equal<INSite.addressID>>>,
                                Where<
                                    INSite.siteID, Equal<Required<INSite.siteID>>>>
                                .Select(Base, tran.SiteID)
                                .RowCast<Address>()
                                .FirstOrDefault();
            }

            if (returnAddress != null)
            {
                return returnAddress;
            }
            else
            {
                return base_GetFromAddress(invoice, tran);
            }
        }

        /// Overrides <seealso cref="ARInvoiceEntryExternalTax.GetToAddress(ARInvoice, ARTran)"/>
        [PXOverride]
        public IAddressLocation GetToAddress(ARInvoice invoice, ARTran tran,
            GetToAddressLineDelegate base_GetToAddress) // TODO: use generic delegate instead (Action<...> or Func<...>)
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
            
            return base_GetToAddress(invoice, tran);
        }

        protected void GetServiceOrderKeys(ARTran tran, out string srvOrderType, out string refNbr)
        {
			FSxARTran fsxARTranRow = Base.Caches[typeof(ARTran)].GetExtension<FSxARTran>(tran); 

            srvOrderType = fsxARTranRow?.SrvOrdType;
            refNbr = fsxARTranRow?.ServiceOrderRefNbr;
        }
    }
}
