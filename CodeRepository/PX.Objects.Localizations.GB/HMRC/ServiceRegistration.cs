using Autofac;
using PX.CloudServices.Diagnostic;
using PX.Objects.Localizations.GB.HMRC.Model;

namespace PX.Objects.Localizations.GB.HMRC
{
	internal class ServiceRegistration : Module
	{
		protected override void Load(ContainerBuilder builder)
		{
			builder.BindFromConfiguration<MtdOptions>("hmrc-mtd");

			builder
				.RegisterType<MTDCloudServiceClient>()
				.SingleInstance()
				.As<IMTDCloudServiceClient>()
				.As<ICloudServiceClientWithDiagnostics>()
				;
		}
	}
}
