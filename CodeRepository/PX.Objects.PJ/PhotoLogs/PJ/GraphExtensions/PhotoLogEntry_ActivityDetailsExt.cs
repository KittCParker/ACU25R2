using PX.Objects.CR.Extensions;
using PX.Objects.PJ.PhotoLogs.PJ.DAC;
using PX.Objects.PJ.PhotoLogs.PJ.Graphs;
using PX.Objects.PJ.ProjectManagement.PJ.Graphs;

namespace PX.Objects.PJ.PhotoLogs.PJ.GraphExtensions
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class PhotoLogEntry_ActivityDetailsExt_Actions : ActivityDetailsExt_Actions<PhotoLogEntry_ActivityDetailsExt, PhotoLogEntry, PhotoLog, PhotoLog.noteID> { }

	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public class PhotoLogEntry_ActivityDetailsExt : ProjectManagementActivityDetailsExt<PhotoLogEntry, PhotoLog, PhotoLog.noteID>
	{
	}
}
