using Autofac;
using PX.Objects.CA;

namespace PX.Objects.Localizations.GB.BACS
{
	internal class ServiceRegistration : Module
	{
		protected override void Load(ContainerBuilder builder)
		{
			builder
			.RegisterType<LloydsDirectDepositType>()
				.As<IDirectDepositType>();
		}
	}
}
