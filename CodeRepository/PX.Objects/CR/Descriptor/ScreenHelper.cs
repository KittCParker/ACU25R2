using PX.Common;

namespace PX.Objects.CR
{
	[PXInternalUseOnly]
	public static class ScreenHelper
	{
		public static string UnmaskScreenID(string screenID)
		{
			return screenID?.Replace(".", "");
		}
	}
}
