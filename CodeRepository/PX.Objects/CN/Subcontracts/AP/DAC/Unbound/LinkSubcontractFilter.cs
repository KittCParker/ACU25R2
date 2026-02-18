using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AP.InvoiceRecognition.DAC;
using PX.Objects.CN.Compliance.Descriptor;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PO;
using System;

namespace PX.Objects.CN.Subcontracts.AP
{
	[PXHidden]
	public partial class LinkSubcontractLineFilter : PXBqlTable, IBqlTable
	{
		#region SubcontractNbr
		public abstract class pOOrderNbr : PX.Data.BQL.BqlString.Field<pOOrderNbr> { }

		/// <summary>
		/// The subcontract number.
		/// </summary>
		[PXDBString(15, IsUnicode = true, InputMask = "")]
		[PXUIField(DisplayName = "Subcontract Nbr.")]
		[PXSelector(typeof(SelectFrom<POOrderRS>.
			InnerJoin<LinkLineOrder>.
				On<POOrderRS.orderNbr.IsEqual<LinkLineOrder.orderNbr>.
					And<POOrderRS.orderType.IsEqual<LinkLineOrder.orderType>.
						And<POOrderRS.orderType.IsEqual<POOrderType.regularSubcontract>>>>.
			Where<POOrderRS.vendorID.IsEqual<APRecognizedInvoice.vendorID.FromCurrent>.
				And<POOrderRS.vendorLocationID.IsEqual<APRecognizedInvoice.vendorLocationID.FromCurrent>>.
				And<Not<FeatureInstalled<FeaturesSet.vendorRelations>>>.
				Or<FeatureInstalled<FeaturesSet.vendorRelations>.
					And<POOrderRS.vendorID.IsEqual<APRecognizedInvoice.suppliedByVendorID.FromCurrent>>.
					And<POOrderRS.vendorLocationID.IsEqual<APRecognizedInvoice.suppliedByVendorLocationID.FromCurrent>>.
					And<POOrderRS.payToVendorID.IsEqual<APRecognizedInvoice.vendorID.FromCurrent>>>>.
			AggregateTo<GroupBy<POOrderRS.orderNbr>, GroupBy<POOrderRS.orderType>>.
			SearchFor<POOrderRS.orderNbr>),
			typeof(POOrder.orderNbr),
			typeof(POOrder.vendorID),
			typeof(POOrder.vendorLocationID),
			typeof(POOrder.orderDate),
			typeof(POOrder.status),
			typeof(POOrder.curyID),
			typeof(POOrder.vendorRefNbr),
			typeof(POOrder.curyOrderTotal),
			Headers = new[]
			{
				ComplianceLabels.Subcontract.SubcontractNumber,
				ComplianceLabels.Subcontract.Vendor,
				ComplianceLabels.Subcontract.Location,
				ComplianceLabels.Subcontract.Date,
				ComplianceLabels.Subcontract.Status,
				ComplianceLabels.Subcontract.Currency,
				ComplianceLabels.Subcontract.VendorReference,
				ComplianceLabels.Subcontract.SubcontractTotal
			})]
		public virtual string POOrderNbr { get; set; }
		#endregion

		#region InventoryID
		public abstract class inventoryID : PX.Data.BQL.BqlInt.Field<inventoryID> { }

		/// <summary>
		/// The inventory ID.
		/// </summary>
		[Inventory(Enabled = false)]
		public virtual Int32? InventoryID { get; set; }

		#endregion

		#region UOM
		
		public abstract class uOM : PX.Data.BQL.BqlString.Field<uOM> { }

		/// <summary>
		/// The unit of measure.
		/// </summary>
		[INUnit(typeof(inventoryID), Enabled = false)]
		public virtual String UOM { get; set; }

		#endregion
	}
}
