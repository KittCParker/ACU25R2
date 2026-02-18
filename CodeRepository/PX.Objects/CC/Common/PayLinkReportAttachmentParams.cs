using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Objects.CC.Common
{
	public class PayLinkReportAttachmentParams
	{
		public string ReportID { get; set; }
		public Dictionary<string, string> ReportParams { get; set; }
		public string FileName { get; set; }
	}
}
