using Autofac;
using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Amazon.API.Rest.Client.Factory;
using PX.Commerce.Amazon.API.Rest.Client.Interface;
using PX.Commerce.Amazon.API.Rest.Converters;
using PX.Commerce.Amazon.API.Rest.Interfaces;
using PX.Commerce.Amazon.Sync.Interfaces;
using PX.Commerce.Amazon.Sync.Utility;
using PX.Commerce.Core.Logging;
using System.Collections.Generic;

namespace PX.Commerce.Amazon.AmazonApp
{
	internal class AmazonAppRegistration : Module
	{
		protected override void Load(ContainerBuilder builder)
		{
			builder
				.RegisterType<CommerceLogProvider>()
				.As<ICommerceLogProvider>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<ShipmentEventDataProviderFactory>()
				.As<IShipmentEventDataProviderFactory>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<FeeComponentToNonOrderFeeConverter>()
				.As<IConverter<FeeComponent, NonOrderFee>>()
			.PreserveExistingDefaults();

			builder
				.RegisterType<ChargeComponentToNonOrderFeeConverter>()
				.As<IConverter<ChargeComponent, NonOrderFee>>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<StatementPeriodParser>()
				.As<IStatementPeriodParser>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<OrderDataProviderFactory>()
				.As<IOrderDataProviderFactory>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<ReportConverterCSVFactory>()
				.As<IAmazonReportConverterFactory>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<ReportReaderFactory>()
				.As<IAmazonReportReaderFactory>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<ReportDataProviderFactory>()
				.As<IReportDataProviderFactory>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<ReportRunnerFactory>()
				.As<IReportRunnerFactory>()
				.PreserveExistingDefaults();

			builder.RegisterType<JsonFeedDataProvider>()
				.As<IJsonFeedDataProvider>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<XmlFeedDataProvider>()
				.As<IXmlFeedDataProvider>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<ReportReader>()
				.As<IAmazonReportReader>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<InboundPlanDataProvider>()
				.As<IInboundPlanDataProvider>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<ReportDataProvider>()
				.As<IAmazonReportDataProvider>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<ReportReader>()
				.As<IAmazonReportReader>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<ReportConverterCSV>()
				.As<IAmazonReportConverter>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<AmazonOrderPaymentChargeService>()
				.As<IAmazonOrderPaymentChargeService>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<AmazonRefundPaymentChargeService>()
				.As<IAmazonRefundPaymentChargeService>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<AmazonPaymentMethodNonOrderFeeTypeService>()
				.As<IAmazonPaymentMethodNonOrderFeeTypeService>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<AmazonPaymentMethodOrderFeeTypeService>()
				.As<IAmazonPaymentMethodOrderFeeTypeService>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<AmazonPaymentMethodRefundFeeTypeService>()
				.As<IAmazonPaymentMethodRefundFeeTypeService>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<OrderDataProvider>()
				.As<IOrderDataProvider>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<NonOrderFinanceEventsDataProvider>()
				.As<INonOrderFinanceEventsDataProvider>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<OpenStatementPeriodParser>()
				.As<IOpenStatementPeriodParser>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<FinancialEventsToNonOrderFinancialEventConverter>()
				.As<IFinancialEventsToNonOrderFinancialEventConverter>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<AbsAmountFinancialEventsToNonOrderFinancialEventConverter>()
				.As<IAbsAmountFinancialEventsToNonOrderFinancialEventConverter>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<FinanceGroupDataProvider>()
				.As<IFinanceGroupDataProvider>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<NonOrderFeeGroupHandler>()
				.As<INonOrderFeeGroupHandler>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<PeriodIterator>()
				.As<IPeriodIterator>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<OrderFinanceEventsDataProvider>()
				.As<IOrderFinanceEventsDataProvider>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<ShipmentItemToOrderFinancialEventConverter>()
				.As<IConverter<ShipmentItem, IEnumerable<OrderFinancialEvent>>>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<ShipmentEventToOrderFinancialEventConverter>()
				.As<IConverter<ShipmentEvent, IEnumerable<OrderFinancialEvent>>>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<FinancialEventsToOrderFinancialEventConverter>()
				.As<IFinancialEventsToOrderFinancialEventConverter>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<FinancialEventsToRefundFinancialEventConverter>()
				.As<IFinancialEventsToRefundFinancialEventConverter>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<ShipmentEventToRefundFinancialEventConverter>()
				.As<IConverter<ShipmentEvent, IEnumerable<RefundFinancialEvent>>>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<ShipmentItemToRefundFinancialEventConverter>()
				.As<IConverter<ShipmentItem, IEnumerable<RefundFinancialEvent>>>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<PromotionToNonOrderFeeConverter>()
				.As<IConverter<Promotion, NonOrderFee>>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<ShipmentItemToNonOrderFeeConverter>()
				.As<IConverter<ShipmentItem, IEnumerable<NonOrderFee>>>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<AmazonNonOrderFinancialEventFeeTypeService>()
				.As<IAmazonNonOrderFinancialEventFeeTypeService>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<FinancialEventGroupsFilterProvider>()
				.As<IGetFinancialGroupFilter>()
				.PreserveExistingDefaults();

			builder
				.RegisterType<TransactionDataProvider>()
				.As<ITransactionDataProvider>()
				.PreserveExistingDefaults();
		}
	}
}
