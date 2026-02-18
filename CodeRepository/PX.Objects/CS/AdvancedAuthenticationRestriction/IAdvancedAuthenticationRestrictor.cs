namespace PX.Objects.CS
{
	public interface IAdvancedAuthenticationRestrictor
	{
		bool IsAllowedProviderName(string name);
		bool IsDeprecatedProvider(string name);
	}
}
