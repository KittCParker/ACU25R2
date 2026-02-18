using Autofac;
using PX.SP;

namespace PX.Objects.Portals
{
	public class ServiceRegistration : Module
	{
		protected override void Load(ContainerBuilder builder)
		{
			builder
				.RegisterType<PortalDescriptor>()
				.As<IPortalDescriptor>()
				.SingleInstance();
		}
	}
}
