using PX.Objects.AM.Attributes;
using PX.Data;
using PX.Objects.CS;

namespace PX.Objects.AM.GraphExtensions
{
    /// <summary>
    /// Manufacturing extension on standard Acumatica Work Calendars
    /// </summary>
    public class CSCalendarMaintAMExtension : PXGraphExtension<CSCalendarMaint>
    {
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.manufacturing>();

        [PXMergeAttributes(Method = MergeMethod.Append)]
        [PXReferentialIntegrityCheck2]
		protected virtual void _(Events.CacheAttached<CSCalendar.calendarID> e)
        {
            // Add support for Referential Integrity check to prevent users from Deleting calendars that are used in Manufacturing
        }
    }
}
