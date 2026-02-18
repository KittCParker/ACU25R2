using PX.Data;
using PX.SM;
using System.Collections.Generic;
using System.Threading;

namespace PX.Objects.Common
{
	public static class DeviceHubTools
	{
		public static async System.Threading.Tasks.Task PrintReportViaDeviceHub<TBAccount>(PXGraph graph, string reportID, Dictionary<string, string> reportParameters, string notificationSource, TBAccount baccount, CancellationToken cancellationToken)
			where TBAccount : CR.BAccount, new()
		{
			CR.NotificationUtility notificationUtility = new CR.NotificationUtility(graph);
			var reportsToPrint = SMPrintJobMaint.AssignPrintJobToPrinter(
				new Dictionary<PrintSettings, PXReportRequiredException>(),
				reportParameters,
				new PrintSettings { PrintWithDeviceHub = true, DefinePrinterManually = false },
				notificationUtility.SearchPrinter,
				notificationSource,
				reportID,
				baccount == null ? reportID : notificationUtility.SearchReport<TBAccount>(reportID, baccount.BAccountID, graph.Accessinfo.BranchID),
				graph.Accessinfo.BranchID);

			await SMPrintJobMaint.CreatePrintJobGroups(reportsToPrint, cancellationToken);
		}
	}
}
