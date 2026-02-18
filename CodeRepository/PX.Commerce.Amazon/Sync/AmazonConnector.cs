using CommonServiceLocator;
using Newtonsoft.Json;
using PX.Async;
using PX.CloudServices;
using PX.Commerce.Amazon.API.Rest;
using PX.Commerce.Amazon.API.Rest.Client.Common;
using PX.Commerce.Core;
using PX.Commerce.Core.Logging;
using PX.Commerce.Objects;
using PX.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Amazon
{
	#region AmazonConnectorFactory
	public class AmazonConnectorFactory : BaseConnectorFactory<AmazonConnector>, IConnectorFactory
	{
		public override string Type => AmazonConnector.TYPE;
		public override string Description => AmazonConnector.NAME;
		public override bool Enabled => PXAccess.FeatureInstalled("PX.Objects.CS.FeaturesSet+AmazonIntegration");
		public AmazonConnectorFactory(ProcessorFactory processors)
			: base(processors)
		{
		}

		public Guid? GenerateExternID(BCExternNotification message)
		{
			throw new NotImplementedException();
		}
	}
	#endregion

	public class AmazonConnector : BCConnectorBase<AmazonConnector>
	{
		public const string TYPE = "AZC";
		public const string NAME = "Amazon";

		[InjectDependency]
		private IAmazonCloudServiceClient CloudServiceClient { get; set; }

		[InjectDependency]
		private IHttpClientFactory HttpClientFactory { get; set; }

		[InjectDependency]
		private ICommerceLogProvider CommerceLogProvider { get; set; }

		public override string ConnectorType { get => TYPE; }
		public override string ConnectorName { get => NAME; }


		public class azConnectorType : PX.Data.BQL.BqlString.Constant<azConnectorType>
		{
			public azConnectorType() : base(TYPE) { }
		}

		public IAmazonRestClient GetRestClient(BCBindingAmazon bindingAmazon, BCBinding binding)
		{
			var serializer = new JsonSerializerSettings
			{
				MissingMemberHandling = MissingMemberHandling.Ignore,
				DateFormatHandling = DateFormatHandling.IsoDateFormat,
				DateTimeZoneHandling = DateTimeZoneHandling.Unspecified,
				Formatting = Formatting.Indented,
				ContractResolver = new Core.REST.GetOnlyContractResolver(),
				ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
				NullValueHandling = NullValueHandling.Ignore
			};

			var options = new RestOptions(bindingAmazon, binding);

			return new AmazonRestClient(this.CloudServiceClient, this.HttpClientFactory, serializer, options, CommerceLogProvider.GetLogger());
		}

		public async Task<DateTime> GetSyncTimeAsync(ConnectorOperation operation)
		{
			//used .result as core method is not async
			SellerDataProvider sellerDataProvider = new SellerDataProvider(GetRestClient(BCBindingAmazon.PK.Find(this, operation.Binding), BCBinding.PK.Find(this, ConnectorType, operation.Binding)));
			PXDatabase.SelectDate(out DateTime dtLocal, out DateTime dtUtc);
			if (!DateTime.TryParse(await sellerDataProvider.GetServerTime(), out DateTime syncTime))
				return PX.Common.PXTimeZoneInfo.ConvertTimeFromUtc(dtUtc, PX.Common.LocaleInfo.GetTimeZone());
			else
			{
				syncTime = syncTime.ToUniversalTime();
				if (syncTime > dtUtc)
					syncTime = PX.Common.PXTimeZoneInfo.ConvertTimeFromUtc(dtUtc, PX.Common.LocaleInfo.GetTimeZone());
				else
					syncTime = PX.Common.PXTimeZoneInfo.ConvertTimeFromUtc(syncTime, PX.Common.LocaleInfo.GetTimeZone());

				return syncTime;
			}
		}

		public override async Task<DateTime> GetSyncTime(ConnectorOperation operation)
		{
			SellerDataProvider sellerDataProvider = new SellerDataProvider(GetRestClient(BCBindingAmazon.PK.Find(this, operation.Binding), BCBinding.PK.Find(this, ConnectorType, operation.Binding)));
			PXDatabase.SelectDate(out DateTime dtLocal, out DateTime dtUtc);
			if (!DateTime.TryParse(await sellerDataProvider.GetServerTime(), out DateTime syncTime))
				return PX.Common.PXTimeZoneInfo.ConvertTimeFromUtc(dtUtc, PX.Common.LocaleInfo.GetTimeZone());
			else
			{
				syncTime = syncTime.ToUniversalTime();
				if (syncTime > dtUtc)
					syncTime = PX.Common.PXTimeZoneInfo.ConvertTimeFromUtc(dtUtc, PX.Common.LocaleInfo.GetTimeZone());
				else
					syncTime = PX.Common.PXTimeZoneInfo.ConvertTimeFromUtc(syncTime, PX.Common.LocaleInfo.GetTimeZone());

				return syncTime;
			}
		}

		public override void NavigateExtern(ISyncStatus status, ISyncDetail detail = null)
		{
			if (status?.ExternID == null) return;

			EntityInfo info = GetEntities().FirstOrDefault(e => e.EntityType == status.EntityType);

			//Call processor first to run the designed logic
			using (IProcessor graph = (IProcessor)PXGraph.CreateInstance(info.ProcessorType))
			{
				graph.NavigateExtern((IConnector)this, status, detail);
			}

			BCBindingAmazon binding = BCBindingAmazon.PK.Find(this, status.BindingID);

			if (binding == null || string.IsNullOrEmpty(binding.Marketplace) || string.IsNullOrEmpty(binding.Region) || string.IsNullOrEmpty(info.URL)) return;
			//if (AmazonUrlProvider.TryGetRegion(binding.Region, out Region region))
			{
				string marketplaceURL = AmazonUrlProvider
					.GetRegionBy(binding.Region)
					.GetMarketplace(binding.Marketplace)
					.MarketplaceUrl.ToString();

				string[] parts = status.ExternID.Split(new char[] { ';' });
				string url = string.Format(info.URL, parts.Length > 2 ? parts.Take(2).ToArray() : parts);
				string redirectUrl = marketplaceURL.TrimEnd('/') + "/" + url;

				throw new PXRedirectToUrlException(redirectUrl, PXBaseRedirectException.WindowMode.New, string.Empty);
			}
		}

		public override async Task<ConnectorOperationResult> Process(ConnectorOperation operation, int?[] syncIDs = null, CancellationToken cancellationToken = default)
		{
			// Acuminator disable once PX1051 NonLocalizableString [Used only for logs]
			Logger.LogCommerceVerbose(BCLogScopeFactory.ForOperation(operation), LogMessages.LogConnectorStarted, PXMessages.LocalizeNoPrefix(NAME));

			EntityInfo info = GetEntities().FirstOrDefault(e => e.EntityType == operation.EntityType);
			using (IProcessor graph = (IProcessor)PXGraph.CreateInstance(info.ProcessorType))
			{
				await graph.Initialise(this, operation);
				return await graph.Process(syncIDs);
			}
		}

		public override async Task StartWebHook(string baseUrl, BCWebHook hook, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		public override async Task StopWebHook(string baseUrl, BCWebHook hook, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		public override Task ProcessHook(IEnumerable<BCExternQueueMessage> messages, CancellationToken cancellationToken)
		{
			throw new NotImplementedException();
		}
	}
}
