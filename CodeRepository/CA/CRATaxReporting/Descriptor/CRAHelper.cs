using PX.Data;
using PX.Objects.CS;
using PX.Web.Customization.Controls;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PX.Objects.Localizations.CA
{
	public static class CRAHelper
	{
		public const string SHOW_LAST_REVISION = "_T5018_SHOW_LAST_REVSION_";

		public class SlotWrapper
		{
			public CRAReport Value { get; set; }
			public SlotWrapper()
			{
				Value = null;
			}
		}

		public static void SetProcessingSlot(CRAReport table)
		{
			SlotWrapper wrapper = PXDatabase.GetSlot<SlotWrapper>(SHOW_LAST_REVISION);
			wrapper.Value = table;
		}

		public static bool CheckProcessingSlot(PXGraph graph, int? craReporType, int? orgId, string year, out string revision)
		{
			SlotWrapper wrapper = PXDatabase.GetSlot<SlotWrapper>(SHOW_LAST_REVISION);

			revision = null;
			if (wrapper == null || wrapper.Value == null) return false;

			CRAReport table = wrapper.Value;

			if (table.CRAReportType == craReporType 
				&& table.OrganizationID == orgId
				&& table.Year == year)
			{
				revision = table.Revision;
				return true;
			}

			return false;
		}

		public static void ResetProcessingSlot()
		{
			PXDatabase.ResetSlot<SlotWrapper>(SHOW_LAST_REVISION);
		}
	}
}
