using PX.Common;
using PX.Data;

namespace PX.Objects.CR
{
	[PXInternalUseOnly]
	public static class AccessInfoHelper
	{
		public static string GetNormalizedScreenID(this AccessInfo accessInfo)
		{
			return accessInfo.ScreenID?.Replace(".", "");
		}
	}
}
