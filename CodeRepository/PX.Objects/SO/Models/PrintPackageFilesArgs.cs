using System;
using System.Collections.Generic;
using PX.Data;
using PX.SM;

namespace PX.Objects.SO
{
	public class PrintPackageFilesArgs
	{
		public List<SOShipment> Shipments { get; set; }
		public PXAdapter Adapter { get; set; }
		public PackageFileCategory Category { get; set; }

		public string PrintFormID { get; set; }

		public Dictionary<Guid, ShipmentRelatedReports> PrinterToReportsMap { get; set; }
		public PXReportRequiredException RedirectToReport { get; set; }
	}

	[Flags]
	public enum PackageFileCategory
	{
		None = 0,
		CarrierLabel = 0b0001,
		CommercialInvoice = 0b0010,

		All = CarrierLabel | CommercialInvoice
	}

	public class ShipmentRelatedReports
	{
		public List<string> LaserLabels { get; } = new List<string>();
		public List<FileInfo> LabelFiles { get; } = new List<FileInfo>();
		public PXReportRequiredException ReportRedirect { get; set; } = null;
	}
}
