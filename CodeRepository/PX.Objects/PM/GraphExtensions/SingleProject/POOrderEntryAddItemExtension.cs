#nullable enable

using System;

using PX.Data;
using PX.Objects.CS;
using PX.Objects.PO;
using PX.Objects.PO.GraphExtensions.POOrderEntryExt;

namespace PX.Objects.PM
{
	public class POOrderEntryAddItemExtension : PXGraphExtension<POOrderSiteStatusLookupExt, POOrderEntry>
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		/// Overrides <seealso cref="POOrderSiteStatusLookupExt.InitNewLine(POSiteStatusSelected, POLine)"/>
		[PXOverride]
		public POLine InitNewLine(POSiteStatusSelected line, POLine newLine,
			Func<POSiteStatusSelected, POLine, POLine> base_InitNewLine)
		{
			newLine = base_InitNewLine(line, newLine);

			var projectID = Base.Document.Current?.ProjectID;
			if (projectID != null && projectID != ProjectDefaultAttribute.NonProject())
				newLine.ProjectID = projectID;

			return newLine;
		}

		/// Overrides <seealso cref="POOrderSiteStatusLookupExt.CreateNewLine(POSiteStatusSelected)"/>
		[PXOverride]
		public POLine? CreateNewLine(POSiteStatusSelected? line,
			Func<POSiteStatusSelected?, POLine?> base_CreateNewLine)
		{
			var result = base_CreateNewLine(line);

			if (Base.Document.Current != null)
			{
				Base.Document.Cache.SetDefaultExt<POOrder.taxZoneID>(Base.Document.Current);
			}

			return result;
		}
	}
}
