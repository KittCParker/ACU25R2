using System;
using PX.Data;
using PX.Objects.CS;
using PX.Objects.IN;

namespace PX.Objects.SO.Models
{
	public class PostShipmentArgs
	{
		public PostShipmentArgs(INRegisterEntryBase docgraph, SOOrderShipment orderShipment, SOOrder order, DocumentList<INRegister> list, AR.ARInvoice invoice)
		{
			INRegisterEntry = docgraph;

			ShipmentType = orderShipment.ShipmentType;
			ShipmentNbr = orderShipment.ShipmentNbr;
			SiteID = orderShipment.SiteID;
			ShipDate = orderShipment.ShipDate;
			DefaultBranchID = order.BranchID;
			Confirmed = orderShipment.Confirmed;

			SourceDocType = order.OrderType;
			SourceDocNbr = order.OrderNbr;

			SourceDocEntry = new Lazy<PXGraph>(() => PXGraph.CreateInstance<SOOrderEntry>());
			Documents = list;
			Invoice = invoice;
		}

		public string ShipmentType { get; }

		public string ShipmentNbr { get; }

		public int? SiteID { get; }

		public DateTime? ShipDate { get; }

		public bool? Confirmed { get; }
		public int? DefaultBranchID { get; }

		public string SourceDocType { get; }
		public string SourceDocNbr { get; }

		public INRegisterEntryBase INRegisterEntry { get; }
		public DocumentList<INRegister> Documents { get; }
		public AR.ARInvoice Invoice { get; }

		public Lazy<PXGraph> SourceDocEntry { get; }
	}
}
