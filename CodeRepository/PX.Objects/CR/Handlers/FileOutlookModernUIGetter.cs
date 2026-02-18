using System;

namespace PX.Objects.CR.Handlers
{
	[Obsolete]
	public class FileOutlookModernUIGetter : FileOutlookGetterBase
	{
		[Obsolete]
		protected override string ResourceAddinManifest => "PX.Objects.CR.Handlers.AddinManifestModernUI.xml";
		[Obsolete]
		protected override string OutputFileName => "OutlookAddinModernUIManifest.xml";
	}
}