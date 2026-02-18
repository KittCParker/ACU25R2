using PX.Data;
using System;

namespace PX.Objects.PM.ChangeRequest
{
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	[PXCacheName(Messages.ChangeRequest)]
	[PXPrimaryGraph(typeof(ChangeRequestEntry))]
	[Serializable]
	[PXEMailSource]
	public class PMChangeRequestExt : PXCacheExtension<PX.Objects.PM.PMChangeRequest>
	{
	}
}
