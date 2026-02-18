using Autofac;
using PX.Data;

namespace SP.Objects
{
	public class ServiceRegistration : Module
	{
		protected override void Load(ContainerBuilder builder)
		{
			builder
				.RegisterType<SupportPortalWebAppType>()
				.As<WebAppType>()
				.SingleInstance();
		}
	}
}
