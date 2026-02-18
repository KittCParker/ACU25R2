using PX.Data.Config;

namespace PX.Objects.Common.ModernUiScreenWhitelists
{
	class FinancialModernUiScreenWhitelist : IModernUiScreenWhitelist
	{
		public string[] AllowedScreens { get; } =
			new string[]
			{
				// example, do not remove until actual completed screens are added
				// "AR301000",
			};
	}
}
