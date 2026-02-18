using PX.Objects.Common.Scopes;

namespace PX.Objects.CC.Common
{
	public class SettlementProcessScope : FlaggedModeScopeBase<SettlementProcessScope, string>
	{
		public SettlementProcessScope(string tranStatus) : base(tranStatus) { }
	}
}
