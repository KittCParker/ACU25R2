#nullable enable
using System;

using Autofac;

using PX.Data;
using PX.Objects.AP.PaymentProcessor.Managers;

namespace PX.Objects.AP.PaymentProcessor
{
	internal class ServiceRegistration : Module
	{
		protected override void Load(ContainerBuilder builder)
		{
			builder.RegisterType<BillComManager>()
				.Named<PaymentProcessorManager>($"{nameof(PaymentProcessorManager)}_{APExternalPaymentPocessorType.BillCom}")
				.SingleInstance();
			builder.Register<Func<string, PaymentProcessorManager>>(c =>
			{
				var context = c.Resolve<IComponentContext>();
				return (string processorType) =>
				{
					var processorManager = context.ResolveNamed<PaymentProcessorManager>($"{nameof(PaymentProcessorManager)}_{processorType}");
					return processorManager == null ? throw new PXArgumentException(nameof(processorType)) : processorManager;
				};
			}).SingleInstance();
		}
	}
}
