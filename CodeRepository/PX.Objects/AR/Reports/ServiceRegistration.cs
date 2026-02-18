using Autofac;

namespace PX.Objects.AR
{
	public class ServiceRegistration : Module
	{
		protected override void Load(ContainerBuilder builder)
		{
			builder.
				RunOnApplicationStart(RegisterCustomFunctions.RegisterReportFunctions);
		}
	}

	public class RegisterCustomFunctions
	{
		public static void RegisterReportFunctions()
		{
			System.Type commonReportFunctionsType = typeof(PaymentReceiptReportFunctions);
			PX.Common.Parser.ExpressionContext.RegisterExternalObject("PaymentReceiptReportCustomFunctions", System.Activator.CreateInstance(commonReportFunctionsType));
		}
	}
}
