using Autofac;
using JetBrains.Annotations;
using PX.Data;

// ReSharper disable once CheckNamespace
namespace PX.Objects.WZ
{
	[UsedImplicitly]
	public class ServiceRegistration : Module
	{
		protected override void Load(ContainerBuilder builder)
		{
			builder
				.AddSiteMapProvider<PXWizardSiteMapProvider>();
		}
	}
}
