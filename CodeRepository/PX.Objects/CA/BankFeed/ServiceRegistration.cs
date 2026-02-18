using System;
using Autofac;
using PX.Data;

namespace PX.Objects.CA.BankFeed
{
	internal class ServiceRegistration : Module
	{
		protected override void Load(ContainerBuilder builder)
		{
			builder.RegisterType<MXBankFeedManager>()
				.Named<BankFeedManager>($"{nameof(BankFeedManager)}_{CABankFeedType.MX}")
				.SingleInstance();
			builder.RegisterType<PlaidBankFeedManager>()
				.Named<BankFeedManager>($"{nameof(BankFeedManager)}_{CABankFeedType.Plaid}")
				.SingleInstance();
			builder.RegisterType<PlaidBankFeedManager>()
				.Named<BankFeedManager>($"{nameof(BankFeedManager)}_{CABankFeedType.TestPlaid}")
				.SingleInstance();
			builder.RegisterType<BankFeedUserDataProvider>().SingleInstance().AsSelf();
			builder.RegisterType<CsvBankFeedManager>().AsSelf();
			builder.RegisterType<BaiBankFeedManager>().AsSelf();
			builder.Register<Func<string, BankFeedManager>>(c =>
			{
				var context = c.Resolve<IComponentContext>();
				return (string feedType) =>
				{
					var bankFeedManager = context.ResolveNamed<BankFeedManager>($"{nameof(BankFeedManager)}_{feedType}");
					if (bankFeedManager == null)
					{
						throw new PXArgumentException(nameof(feedType));
					}
					return bankFeedManager;

				};
			}).SingleInstance();
			builder.Register<Func<string, FileBankFeedManager>>(c =>
			{
				var context = c.Resolve<IComponentContext>();
				return (string fileFormat) =>
				{
					switch (fileFormat)
					{
						case CABankFeedFileFormat.Csv: return context.Resolve<CsvBankFeedManager>();
						case CABankFeedFileFormat.Bai: return context.Resolve<BaiBankFeedManager>();
						default: throw new PXArgumentException(nameof(fileFormat));
					}
				};

			}).SingleInstance();
		}
	}
}
