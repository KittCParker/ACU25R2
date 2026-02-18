using PX.Objects.Common.Scopes;

namespace PX.Objects.AP.PaymentProcessor.Common
{
	public class OnboardingProcessScope : FlaggedModeScopeBase<OnboardingProcessScope, int>
	{
		public OnboardingProcessScope(int organizationId) : base(organizationId) { }
	}
}
