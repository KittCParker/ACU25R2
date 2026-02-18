using PX.Objects.AR;
using PX.Objects.CS;
using PX.Objects.IN;
using PX.Objects.PO;

namespace PX.Objects.SO.Models
{
	public class PostReceiptArgs
	{
		public INIssueEntry INIssueGraph { get; set; }
		public SOOrderShipment SOOrderShipment { get; set; }
		public SOOrder SOOrder { get; set; }
		public ARInvoice Invoice { get; set; }
		public DocumentList<INRegister> CreatedDocuments { get; set; }
		public POReceipt Receipt { get; set; }
		public bool IsReversal { get; set; }

		public PostReceiptArgs(INIssueEntry INIssueGraph,
						 SOOrderShipment SOOrderShipment,
						 SOOrder SOOrder,
						 ARInvoice Invoice,
						 DocumentList<INRegister> CreatedDocuments,
						 POReceipt Receipt = null,
						 bool IsReversal = false)
		{
			this.INIssueGraph = INIssueGraph;
			this.SOOrderShipment = SOOrderShipment;
			this.SOOrder = SOOrder;
			this.Invoice = Invoice;
			this.CreatedDocuments = CreatedDocuments;
			this.Receipt = Receipt;
			this.IsReversal = IsReversal;
		}
	}
}
