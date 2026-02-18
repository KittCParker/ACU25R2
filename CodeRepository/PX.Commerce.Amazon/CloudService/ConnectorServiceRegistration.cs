using Autofac;
using IdentityServer4.Models;
using Microsoft.Extensions.DependencyInjection;
using PX.CloudServices.Diagnostic;
using PX.Commerce.Core;
using PX.Owin;
using System;
using System.Net.Http;

namespace PX.Commerce.Amazon
{
	internal class ConnectorServiceRegistration : Autofac.Module
	{
		protected override void Load(ContainerBuilder builder)
		{
			builder.RegisterType<AmazonAuthenticationHandler>()
				 .As<IOwinConfigurationPart>().SingleInstance();

			//cloud service
			builder.RegisterType<AmazonCloudServiceClient>()
				.As<IAmazonCloudServiceClient>()
				.As<ICloudServiceClientWithDiagnostics>()
				.SingleInstance();

			Client amazonAppClient = AmazonAppConnectedApplication.AmazonAppClientForRegistration();

			builder
				.RegisterInstance(amazonAppClient)
					.Keyed<Client>(Guid.Parse(AmazonAppConnectedApplication.AmazonAppClientId));

			builder.RegisterType<BCLoginScopeFactory>()
				.As<IBCLoginScopeFactory>();

			builder.Register<IHttpClientFactory>(_ =>
			{
				var services = new ServiceCollection();
				services.AddHttpClient();
				var provider = services.BuildServiceProvider();

				return provider.GetRequiredService<IHttpClientFactory>();
			})
				.PreserveExistingDefaults();
		}
	}
}
