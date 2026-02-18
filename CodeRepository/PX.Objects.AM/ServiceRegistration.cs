
using Autofac;
using PX.Objects.AM.EndpointAdapters.WorkflowAdapters;

namespace PX.Objects.AM
{
	public class ServiceRegistration : Module
	{
		protected override void Load(ContainerBuilder builder)
		{
			builder.RegisterType<ProductionOrderAdapter>().AsSelf();
			base.Load(builder);
			builder.RegisterType<PrimaryBomIDManager>().As<IPrimaryBOMIDManager>();
			builder.RegisterType<ConfigurationIDManager>().As<IConfigurationIDManager>();
			builder.RegisterType<CalendarHelper>().As<ICalendarHelper>();
			builder.RegisterType<CommonProvider>().As<ICommon>();
		}
	}
}
