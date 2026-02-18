using AutoMapper;
using AutoMapper.Configuration;
using Newtonsoft.Json;
using PX.Commerce.Core;
using PX.Commerce.Core.Logging;
using PX.Commerce.Objects;
using PX.Commerce.Shopify.API;
using PX.Commerce.Shopify.API.GraphQL;
using PX.Commerce.Shopify.API.REST;
using PX.Commerce.Shopify.Utilities;
using PX.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify
{
	#region SPConnectorFactory

	public class SPConnectorFactory : BaseConnectorFactory<SPConnector>, IConnectorFactory
	{
		/// <inheritdoc cref="IConnectorFactory.Type"/>
		public override string Type => SPConnector.TYPE;
		/// <inheritdoc cref="IConnectorFactory.Description"/>
		public override string Description => SPConnector.NAME;
		/// <inheritdoc cref="IConnectorFactory.Enabled"/>
		public override bool Enabled => CommerceFeaturesHelper.ShopifyConnector;


		public SPConnectorFactory(ProcessorFactory factory)
			: base(factory)
		{
		}

		/// <inheritdoc cref="IConnectorFactory.GenerateExternID(BCExternNotification)"/>
		public virtual Guid? GenerateExternID(BCExternNotification message)
		{
			WebhookHelper helper = new();
			string scope = helper.FormatTopicResponseFromPushMessage(message.AdditionalInfo["X-Shopify-Topic"]?.ToString());
			string bindingId = message.AdditionalInfo["bindingId"]?.ToString();

			EntityInfo info = CurrentCompanyEntityInfoList.FirstOrDefault(e => helper.IsValidRealTimeInfo(e.ExternRealtime,scope));
			WebHookMessage messageData = JsonConvert.DeserializeObject<WebHookMessage>(message.Json);
			String id = messageData.Id?.ToString();

			if (messageData == null || string.IsNullOrEmpty(id)) return null;

			Byte[] bytes = new Byte[16];
			BitConverter.GetBytes(SPConnector.TYPE.GetHashCode()).CopyTo(bytes, 0); //Connector
			BitConverter.GetBytes(info.EntityType.GetHashCode()).CopyTo(bytes, 4); //EntityType
			BitConverter.GetBytes(bindingId.GetHashCode()).CopyTo(bytes, 8); //Store
			BitConverter.GetBytes(id.GetHashCode()).CopyTo(bytes, 12); //ID

			return new Guid(bytes);
		}
	}
	#endregion

	/// <inheritdoc cref="IConnector"/>
	public class SPConnector : BCConnectorBase<SPConnector>
	{
		#region Factories
		/// <summary>
		/// Gets or sets a factory responsible for creating instances of <see cref="IShopifyRestClient"/>.
		/// </summary>
		[InjectDependency]
		public IShopifyRestClientFactory ShopifyRestClientFactory { get; set; }

		/// <summary>
		/// Gets or sets a factory responsible for creating instances of <see cref="IInventoryGQLDataProvider"/>.
		/// </summary>
		[InjectDependency]
		protected Func<IGraphQLAPIClient, IMapper, IInventoryGQLDataProvider> InventoryGQLDataProviderFactory { get; set; }

		/// <summary>
		/// Gets or sets a factory responsible for creating instances of <see cref="IShopGQLDataProvider"/>.
		/// </summary>
		[InjectDependency]
		protected Func<IGraphQLAPIClient, IMapper, IShopGQLDataProvider> ShopGQLProviderFactory { get; set; }

		/// <summary>
		/// Gets or sets a factory responsible for creating instances of <see cref="SPGraphQLAPIClient"/>.
		/// </summary>
		[InjectDependency]
		protected ISPGraphQLAPIClientFactory ShopifyGraphQLClientFactory { get; set; }

		/// <summary>
		/// Gets or sets a factory responsible for creating instances of <see cref="IWebHookGQLDataProvider"/>.
		/// </summary>
		[InjectDependency]
		protected Func<IGraphQLAPIClient, IMapper, IWebHookGQLDataProvider> WebhookDataProviderProviderFactory { get; set; }

		#endregion

		#region IConnector
		public const string TYPE = ShopifyConstants.ShopifyConnector;
		public const string NAME = ShopifyConstants.ShopifyName;

		/// <inheritdoc cref="IConnector.ConnectorType"/>
		public override string ConnectorType { get => TYPE; }
		/// <inheritdoc cref="IConnector.ConnectorName"/>
		public override string ConnectorName { get => NAME; }

		public class spConnectorType : PX.Data.BQL.BqlString.Constant<spConnectorType>
		{
			public spConnectorType() : base(TYPE) { }
		}

		[InjectDependency]
		public IShopifyRestClientFactory shopifyRestClientFactory { get; set; }

		/// <inheritdoc/>
		public override async Task<IEnumerable<TInfo>> GetExternalInfo<TInfo>(string infoType, int? bindingID, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrEmpty(infoType) || bindingID == null) return null;
			BCBindingShopify shopifyBinding = BCBindingShopify.PK.Find(this, bindingID);
			BCBindingExt store = BCBindingExt.PK.Find(this, bindingID);
			BCBinding binding = BCBinding.PK.Find(this, ConnectorType, bindingID);
			if (binding == null || shopifyBinding == null || store == null) return null;

			try
			{
				List<TInfo> result = new List<TInfo>();
				if (infoType == BCObjectsConstants.BCInventoryLocation)
				{
					IInventoryGQLDataProvider provider = InventoryGQLDataProviderFactory(ShopifyGraphQLClientFactory.GetClient(shopifyBinding), null);
					// to force the code to run asynchronously and keep UI responsive.
					//In some case it runs synchronously especially when using IAsyncEnumerable
					await Task.Yield();
					await foreach (var location in provider.GetAllActiveInventoryLocationsAsync(GraphQLQueryBuilderConfig.Default, EmptyFilter.Instance, cancellationToken))
					{
						result.Add(location as TInfo);
					}
				}
				else if(infoType == BCObjectsConstants.BCPaymentTerms)
				{
					List<PaymentTermsTemplateGQL> results = await GetPaymentTermsTemplates(shopifyBinding, cancellationToken);
					foreach (PaymentTermsTemplateGQL paymentTermsTemplate in results ?? [])
					{
						paymentTermsTemplate.Id = paymentTermsTemplate.GetNumericId();
						result.Add(paymentTermsTemplate as TInfo);
					}
				}
				return result;
			}
			catch (Exception ex)
			{
				Logger.LogCommerceError(BCLogScopeFactory.ForType(GetType()), ex);
			}

			return null;
		}

		/// <summary>
		/// Get the PaymentTermsTemplate data
		/// </summary>
		/// <param name="shopifyBinding">The instance of <see cref="BCBindingShopify"/> </param>
		/// <param name="cancellationToken">Cancellation token for the operation.</param>
		/// <returns></returns>
		protected virtual async Task<List<PaymentTermsTemplateGQL>> GetPaymentTermsTemplates(BCBindingShopify shopifyBinding, CancellationToken cancellationToken = default)
		{
			IShopGQLDataProvider provider = ShopGQLProviderFactory(ShopifyGraphQLClientFactory.GetClient(shopifyBinding), null);

			return await provider.GetPaymentTermsTemplateList(GraphQLQueryOptions.CreateOptions(), cancellationToken);
		}

		/// <inheritdoc/>
		public override async Task<List<Tuple<String, String, String>>> GetExternalFields(Int32? binding, String entity, CancellationToken cancellationToken = default)
		{
			List<Tuple<String, String, String>> fieldsList = new List<Tuple<string, string, string>>();
			if (entity != BCEntitiesAttribute.ProductAvailability || entity != BCEntitiesAttribute.Shipment) return fieldsList;

			BCBindingShopify bindingShopify = BCBindingShopify.PK.Find(this, binding);

			if (bindingShopify == null) return fieldsList;

			IInventoryGQLDataProvider provider = InventoryGQLDataProviderFactory(ShopifyGraphQLClientFactory.GetClient(bindingShopify), null);

			// to force the code to run asynchronously and keep UI responsive.
			//In some case it runs synchronously especially when using IAsyncEnumerable
			await Task.Yield();
			await foreach (var field in provider.GetAllActiveInventoryLocationsAsync(GraphQLQueryBuilderConfig.Default, EmptyFilter.Instance, cancellationToken))
			{
				fieldsList.Add(new Tuple<string, string, string>(entity, field.Id.ConvertGidToId(), field.Name));
			}

			return fieldsList;
		}

		/// <inheritdoc/>
		public override async Task<IEnumerable<TInfo>> GetDefaultShippingMethods<TInfo>(int? bindingID)
			where TInfo : class
		{
			BCBindingShopify shopifyBinding = BCBindingShopify.PK.Find(this, bindingID);
			BCBindingExt store = BCBindingExt.PK.Find(this, bindingID);
			BCBinding binding = BCBinding.PK.Find(this, ConnectorType, bindingID);
			if (binding == null || shopifyBinding == null || store == null) return null;

			try
			{
				List<TInfo> result = [];
				var shippingZones = new List<ShippingZoneData>();

				// retrieving default shipping methods from the database
				List<BCDefaultShippingMapping> defaultShippingMethods = PXSelect<BCDefaultShippingMapping,
					Where<BCDefaultShippingMapping.connectorType, Equal<Required<BCDefaultShippingMapping.connectorType>>>>
					.Select(this, ConnectorType).Select(x => x.GetItem<BCDefaultShippingMapping>()).ToList();

				foreach (BCDefaultShippingMapping method in defaultShippingMethods)
				{
					var currentShippingZone = shippingZones.FirstOrDefault(x => x.Name == method.ShippingZone);
					if (currentShippingZone == null)
					{
						currentShippingZone = new ShippingZoneData { Enabled = true, Name = method.ShippingZone, ShippingMethods = new List<IShippingMethod>() };
						shippingZones.Add(currentShippingZone);
					}

					var shippingMethod = new ShippingMethod() { Name = method.ShippingMethod, Type = ConnectorName, Enabled = true };
					currentShippingZone.ShippingMethods.Add(shippingMethod);
				}

				result = shippingZones.Cast<TInfo>().ToList();

				// to force the code to run asynchronously and keep UI responsive.
				//In some case it runs synchronously especially when using IAsyncEnumerable
				await Task.Yield();
				// retrieving existing shipping methods from the Shopify store
				var dataList = await (new StoreRestDataProvider(ShopifyRestClientFactory.GetRestClient(shopifyBinding))).GetShippingZones();
				foreach (var shippingZone in dataList ?? new List<ShippingZoneData>())
				{
					shippingZone.Enabled = true;
					List<IShippingMethod> methods = [];
					foreach (PriceBasedShippingRate priceBasedShippingRate in shippingZone.PriceBasedShippingRates ?? [])
					{
						if (!methods.Any(x => string.Equals(x.Name, priceBasedShippingRate.Name, StringComparison.OrdinalIgnoreCase)))
						{
							methods.Add(new ShippingMethod()
							{
								Id = priceBasedShippingRate.ShippingZoneId,
								Name = priceBasedShippingRate.Name,
								Type = ShopifyConstants.ShopifyName,
								Enabled = true,
							});
						}
					}

					foreach (WeightBasedShippingRate weightBasedShippingRate in shippingZone.WeightBasedShippingRates ?? [])
					{
						if (!methods.Any(x => string.Equals(x.Name, weightBasedShippingRate.Name, StringComparison.OrdinalIgnoreCase)))
						{
							methods.Add(new ShippingMethod()
							{
								Id = weightBasedShippingRate.ShippingZoneId,
								Name = weightBasedShippingRate.Name,
								Type = ShopifyConstants.ShopifyName,
								Enabled = true,
							});
						}
					}

					var shippingServiceByRates = shippingZone.CarrierShippingRates?.SelectMany(carrier => carrier?.GetService(), (parent, service) => (parent, service));
					foreach ((CarrierShippingRate carrierShippingRates, string carrierShippingService) in shippingServiceByRates ?? [])
					{
						if (!methods.Any(x => string.Equals(x.Name, carrierShippingService, StringComparison.OrdinalIgnoreCase)))
						{
							methods.Add(new ShippingMethod()
							{
								Id = carrierShippingRates.ShippingZoneId,
								Name = carrierShippingService,
								Type = ShopifyConstants.ShopifyCarrier,
								Enabled = true
							});
						}
					}

					shippingZone.ShippingMethods = methods;
					result.Add(shippingZone as TInfo);
				}

				return result;
			}
			catch (Exception ex)
			{
				Logger.LogCommerceError(BCLogScopeFactory.ForType(GetType()), ex);
			}

			return null;
		}

		/// <inheritdoc/>
		public override IEnumerable<TInfo> GetDefaultPaymentMethods<TInfo>(int? bindingID)
			where TInfo : class
		{
			BCBindingExt store = BCBindingExt.PK.Find(this, bindingID);
			BCBinding binding = BCBinding.PK.Find(this, ConnectorType, bindingID);
			if (binding == null || store == null) return null;
			try
			{
				List<TInfo> result = new List<TInfo>();
				var defaultCurrency = store.DefaultStoreCurrency ?? (binding.BranchID != null ? PX.Objects.GL.Branch.PK.Find(this, binding.BranchID)?.BaseCuryID : null);
				if (defaultCurrency != null)
				{
					List<BCDefaultPaymentMapping> defaultPaymentMethods = PXSelect<BCDefaultPaymentMapping,
						Where<BCDefaultPaymentMapping.connectorType, Equal<Required<BCDefaultPaymentMapping.connectorType>>>>
						.Select(this, ConnectorType).Select(x => x.GetItem<BCDefaultPaymentMapping>()).ToList();

					foreach (BCDefaultPaymentMapping method in defaultPaymentMethods)
					{
						object paymentItem = new PaymentMethod(method.StorePaymentMethod, defaultCurrency, method.CreatePaymentfromOrder ?? false);
						result.Add((TInfo)paymentItem);
					}
				}
				return result;
			}
			catch (Exception ex)
			{
				Logger.LogCommerceError(BCLogScopeFactory.ForType(GetType()), ex);
			}

			return null;
		}
		#endregion

		#region Navigation
		/// <inheritdoc/>
		public override void NavigateExtern(ISyncStatus status, ISyncDetail detail = null)
		{
			if (status?.ExternID == null) return;

			EntityInfo info = GetEntities().FirstOrDefault(e => e.EntityType == status.EntityType);
			BCBindingShopify binding = BCBindingShopify.PK.Find(this, status.BindingID);
			if (binding == null || string.IsNullOrEmpty(binding.ShopifyApiBaseUrl) || string.IsNullOrEmpty(info.URL)) return;


			string url = null;
			if (status.ExternID.Contains("gid://"))
			{
				var idNumber = status.ExternID.ConvertGidToId();
				url = string.Format(info.URL, idNumber);
			}
			else
			{
				string[] parts = status.ExternID.Split(new char[] { ';' });
				url = string.Format(info.URL, parts.Length > 2 ? parts.Take(2).ToArray() : parts);
			}

			string redirectUrl = binding.ShopifyApiBaseUrl.TrimEnd('/') + "/" + url;

			throw new PXRedirectToUrlException(redirectUrl, PXBaseRedirectException.WindowMode.New, string.Empty);

		}
		#endregion

		#region Process
		/// <inheritdoc/>
		public override async Task<ConnectorOperationResult> Process(ConnectorOperation operation, Int32?[] syncIDs = null, CancellationToken cancellationToken = default)
		{
			Logger.LogCommerceVerbose(BCLogScopeFactory.ForOperation(operation), LogMessages.LogConnectorStarted, NAME);

			EntityInfo info = GetEntities().FirstOrDefault(e => e.EntityType == operation.EntityType);
			using (IProcessor graph = (IProcessor)PXGraph.CreateInstance(info.ProcessorType))
			{
				await graph.Initialise(this, operation, cancellationToken);
				return await graph.Process(syncIDs, cancellationToken);
			}
		}

		/// <inheritdoc/>
		public override async Task<DateTime> GetSyncTime(ConnectorOperation operation)
		{
			BCBindingShopify bindingShopify = BCBindingShopify.PK.Find(this, operation.Binding);

			//Shopify Server Response Time
			IShopGQLDataProvider storeDataProvider = ShopGQLProviderFactory(
				ShopifyGraphQLClientFactory.GetClient(bindingShopify), new MapperConfiguration(new MapperConfigurationExpression()).CreateMapper());
			ShopGQL store = await storeDataProvider.GetShop(GraphQLQueryBuilderConfig.Default);
			DateTime shopifySyncTimeUTC = store.ResponseTime.ToUniversalTime();

			//Acumatica Time
			PXDatabase.SelectDate(out _, out DateTime UTCDate);
			DateTime baseDatetime = (shopifySyncTimeUTC > UTCDate) ? UTCDate : shopifySyncTimeUTC;

			return Common.PXTimeZoneInfo.ConvertTimeFromUtc(baseDatetime, Common.LocaleInfo.GetTimeZone());
		}
		#endregion

		#region Notifications
		/// <inheritdoc/>
		public override async Task StartWebHook(String baseUrl, BCWebHook hook, CancellationToken cancellationToken = default)
		{
			BCBinding store = BCBinding.PK.Find(this, hook.ConnectorType, hook.BindingID);
			BCBindingShopify storeShopify = BCBindingShopify.PK.Find(this, hook.BindingID);

			IWebHookGQLDataProvider webHookDataProvider = WebhookDataProviderProviderFactory(
				ShopifyGraphQLClientFactory.GetClient(storeShopify), new MapperConfiguration(new MapperConfigurationExpression()).CreateMapper());
			WebhookHelper webhookHelper = new();
			string url = webhookHelper.FormatWebhookURL(baseUrl, hook.Destination, hook.ConnectorType, store.BindingID.ToString());

			//Searching for the existing hook
			WebhookSubscriptionDataGQL matchingExistentWebhook = await GetMatchingWebhookAsync(hook, webHookDataProvider, url, cancellationToken);
			bool hasSameEndpointAndTopic = string.Equals(matchingExistentWebhook?.Endpoint?.WebhookHttpEndpoint?.CallbackUrl, url) == false
						|| string.Equals(matchingExistentWebhook.Topic, hook.Scope) == false;
			bool shouldCreateNewWebhook = matchingExistentWebhook == null;
			bool shouldUpdateExistentHook = shouldCreateNewWebhook == false && (hook.IsActive != true || hook.HookRef == null);

			if (shouldUpdateExistentHook && hasSameEndpointAndTopic)
			{
				SaveWebhookUpdates(hook, true, matchingExistentWebhook.Id.ConvertGidToId().ToLong(), storeShopify.StoreSharedSecret);
			}
			else if (shouldCreateNewWebhook == false && hasSameEndpointAndTopic == false)
			{
				await webHookDataProvider.DeleteWebhookAsync(hook.HookRef.Value.ToString(), GraphQLQueryBuilderConfig.WithSubFields, cancellationToken);
				shouldCreateNewWebhook = true;
			}

			if (shouldCreateNewWebhook)
			{
				WebhookSubscriptionDataGQL webhookSubscriptionDataGQL = new(hook.Scope, GraphQLConstants.ScalarType.JSON, url, webhookHelper.WebhookMessageFieldsToInclude);
				webhookSubscriptionDataGQL = await webHookDataProvider.CreateWebhookAsync(
					webhookSubscriptionDataGQL,
					GraphQLQueryBuilderConfig.WithSubFields | GraphQLQueryBuilderConfig.IncludedSubConnections,
					cancellationToken: cancellationToken);

				SaveWebhookUpdates(hook, true, webhookSubscriptionDataGQL.Id.ConvertGidToId().ToLong(), storeShopify.StoreSharedSecret);
			}
		}

		/// <summary>
		/// Get the matching <see cref="WebhookSubscriptionDataGQL"/> from Shopify.
		/// </summary>
		/// <param name="hook">The hook used to search for.</param>
		/// <param name="webHookDataProvider">The provider used to get the webhook.</param>
		/// <param name="callbackURL">Formatted Url used to find the url when there is no <see cref="BCWebHook.HookRef"/> in <paramref name="hook"/>.</param>
		/// <param name="cancellationToken">The cancellation token to be used in requests.</param>
		/// <returns>The matching webhook if found, otherwise returns null.</returns>
		public async virtual Task<WebhookSubscriptionDataGQL> GetMatchingWebhookAsync(BCWebHook hook, IWebHookGQLDataProvider webHookDataProvider, string callbackURL, CancellationToken cancellationToken)
		{
			if (hook == null) throw new ArgumentNullException(nameof(hook));
			if (webHookDataProvider == null) throw new ArgumentNullException(nameof(webHookDataProvider));

			if (hook.HookRef != null)
				return await webHookDataProvider.GetWebhookByIDAsync(hook.HookRef.ToString(), GraphQLQueryBuilderConfig.Default, cancellationToken: cancellationToken);

			IEnumerable<WebhookSubscriptionDataGQL> existentWebhooks = await webHookDataProvider.GetWebhooksAsync(GraphQLQueryBuilderConfig.Default, EmptyFilter.Instance, cancellationToken: cancellationToken);
			return existentWebhooks.FirstOrDefault(externWebhook =>
				string.Equals(externWebhook.Topic, hook.Scope)
				&& string.Equals(externWebhook?.Endpoint?.WebhookHttpEndpoint?.CallbackUrl, callbackURL));
		}

		/// <inheritdoc cref="SaveWebhookUpdates(BCWebHook, bool, long?, string)"/>
		protected virtual void SaveWebhookUpdates(BCWebHook hook) => SaveWebhookUpdates(hook, false, null, null);

		/// <summary>
		/// Updates <paramref name="hook"/> and save.
		/// </summary>
		/// <param name="hook">The hook to be updated and saved.</param>
		/// <param name="isHookEnabled">Indicates if the hook is enabled.</param>
		/// <param name="hookReferenceID">The hook reference ID in Shopify.</param>
		/// <param name="validationHash">The validation hash used to validate hooks.</param>
		protected virtual void SaveWebhookUpdates(BCWebHook hook, bool isHookEnabled, long? hookReferenceID, string validationHash)
		{
			hook.IsActive = isHookEnabled;
			hook.HookRef = hookReferenceID;
			hook.ValidationHash = validationHash;
			Hooks.Update(hook);
			Actions.PressSave();
		}

		/// <inheritdoc/>
		public override async Task StopWebHook(String baseUrl, BCWebHook hook, CancellationToken cancellationToken = default)
		{
			BCBindingShopify storeShopify = BCBindingShopify.PK.Find(this, hook.BindingID);
			IWebHookGQLDataProvider webHookDataProvider = WebhookDataProviderProviderFactory(
				ShopifyGraphQLClientFactory.GetClient(storeShopify), new MapperConfiguration(new MapperConfigurationExpression()).CreateMapper());

			if (hook?.HookRef?.ToString() is string hookRef)
			{
				WebhookSubscriptionDataGQL data = await webHookDataProvider.GetWebhookByIDAsync(hookRef, GraphQLQueryBuilderConfig.Default, cancellationToken: cancellationToken);
				if (data != null)
				{
					await webHookDataProvider.DeleteWebhookAsync(hookRef, GraphQLQueryBuilderConfig.WithSubFields, cancellationToken: cancellationToken);
				}
			}
			else if (baseUrl != null)
			{
				string url = new WebhookHelper().FormatWebhookURL(baseUrl, hook.Destination, hook.ConnectorType, storeShopify.BindingID.ToString());

				// to force the code to run asynchronously and keep UI responsive.
				//In some case it runs synchronously especially when using IAsyncEnumerable
				await Task.Yield();
				var existentWebhooks = await webHookDataProvider.GetWebhooksAsync(GraphQLQueryBuilderConfig.Default, EmptyFilter.Instance, cancellationToken: cancellationToken);
				foreach (WebhookSubscriptionDataGQL externWebhook in existentWebhooks ?? Enumerable.Empty<WebhookSubscriptionDataGQL>())
				{
					if (string.Equals(externWebhook.Topic, hook.Scope)
					&& string.Equals(externWebhook?.Endpoint?.WebhookHttpEndpoint?.CallbackUrl, url))
					{
						await webHookDataProvider.DeleteWebhookAsync(externWebhook.Id, GraphQLQueryBuilderConfig.WithSubFields, cancellationToken: cancellationToken);
					}
				}
			}

			SaveWebhookUpdates(hook);
		}

		/// <inheritdoc/>
		public override async Task ProcessHook(IEnumerable<BCExternQueueMessage> messages, CancellationToken cancellationToken = default)
		{
			WebhookHelper helper = new();
			Dictionary<RecordKey, RecordValue<String>> toProcess = new Dictionary<RecordKey, RecordValue<String>>();
			foreach (BCExternQueueMessage message in messages)
			{
				WebHookMessage messageData = JsonConvert.DeserializeObject<WebHookMessage>(message.Json);
				string scope = helper.FormatTopicResponseFromPushMessage(message.AdditionalInfo["X-Shopify-Topic"]?.ToString());
				string validation = message.AdditionalInfo["X-Shopify-Hmac-Sha256"]?.ToString();
				string storehash = message.AdditionalInfo["X-Shopify-Shop-Domain"]?.ToString();
				string bindingId = message.AdditionalInfo["bindingId"]?.ToString();

				DateTime? created = message.TimeStamp.ToDate();

				foreach (BCWebHook hook in PXSelect<BCWebHook,
					Where<BCWebHook.connectorType, Equal<SPConnector.spConnectorType>,
						And<BCWebHook.bindingID, Equal<Required<BCWebHook.bindingID>>,
						And<BCWebHook.scope, Equal<Required<BCWebHook.scope>>>>>>.Select(this, bindingId, scope))
				{
					HMACSHA256 code = new HMACSHA256(Encoding.UTF8.GetBytes(hook.ValidationHash));
					string hash = Convert.ToBase64String(code.ComputeHash(Encoding.UTF8.GetBytes(message.Json)));
					if (hash != validation)
					{
						Logger.LogCommerceError(BCLogScopeFactory.ForType(GetType()), new PXException(BCMessages.WrongValidationHash, storehash ?? "", scope));
						continue;
					}

					foreach (EntityInfo info in GetEntities()?.Where(e => helper.IsValidRealTimeInfo(e.ExternRealtime, scope)) ?? Enumerable.Empty<EntityInfo>())
					{
						BCBinding binding = BCBinding.PK.Find(this, TYPE, hook.BindingID.Value);
						BCEntity entity = BCEntity.PK.Find(this, TYPE, hook.BindingID.Value, info.EntityType);

						if (binding == null || !(binding.IsActive ?? false) || entity == null || !(entity.IsActive ?? false)
							|| entity?.ImportRealTimeStatus != BCRealtimeStatusAttribute.Run || entity.Direction == BCSyncDirectionAttribute.Export)
							continue;

						if (messageData == null || messageData.Id == null) continue;

						toProcess[new RecordKey(entity.ConnectorType, entity.BindingID, entity.EntityType, messageData.Id.ToString())]
							= new RecordValue<String>((entity.RealTimeMode == BCSyncModeAttribute.PrepareAndProcess), (DateTime)created, message.Json);
					}
				}
			}

			Dictionary<Int32, ConnectorOperation> toSync = new Dictionary<int, ConnectorOperation>();
			foreach (KeyValuePair<RecordKey, RecordValue<String>> pair in toProcess)
			{
				//Trigger Provider
				ConnectorOperation operation = new()
				{
					ConnectorType = pair.Key.ConnectorType,
					Binding = pair.Key.BindingID.Value,
					EntityType = pair.Key.EntityType,
					PrepareMode = PrepareMode.None,
					SyncMethod = SyncMode.Changed
				};

				Int32? syncID = null;
				EntityInfo info = this.GetEntities().FirstOrDefault(e => e.EntityType == pair.Key.EntityType);

				//Performance optimization - skip push if no value for that
				BCSyncStatus status = null;
				if (pair.Value.Timestamp != null)
				{
					status = BCSyncStatus.ExternIDIndex.Find(this, operation.ConnectorType, operation.Binding, operation.EntityType, pair.Key.RecordID);
					//Let the processor decide if deleted entries should resync - do not filter out deleted statuses
					if (status != null && (status.LastOperation == BCSyncOperationAttribute.Skipped
						|| (status.ExternTS != null && pair.Value.Timestamp <= status.ExternTS)))
						continue;
				}

				if (status == null || status.PendingSync == null || status.PendingSync != true)
				{
					using (IProcessor graph = (IProcessor)PXGraph.CreateInstance(info.ProcessorType))
					{						
						syncID = await graph.ProcessHook(this, operation, pair.Key.RecordID, pair.Value.Timestamp, pair.Value.ExternalInfo, status, cancellationToken);
					}
				}
				else if (status.SyncInProcess == false) syncID = status.SyncID;

				if (syncID != null && pair.Value.AutoSync) toSync[syncID.Value] = operation;
			}
			if (toSync.Count > 0)
			{

				foreach (KeyValuePair<Int32, ConnectorOperation> pair in toSync)
				{
					IConnector connector = ConnectorHelper.GetConnector(pair.Value.ConnectorType);
					try
					{
						await connector.Process(pair.Value, new Int32?[] { pair.Key }, cancellationToken);
					}
					catch (Exception ex)
					{
						Logger.LogCommerceError(BCLogScopeFactory.ForSyncRecord(pair.Value, pair.Key), ex);
					}
				}
			}

		}

		#endregion
	}
}
