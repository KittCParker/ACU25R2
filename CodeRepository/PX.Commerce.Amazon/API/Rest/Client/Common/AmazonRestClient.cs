using Microsoft.Net.Http.Headers;
using Newtonsoft.Json;
using PX.Commerce.Core;
using PX.Commerce.Core.Logging;
using Serilog;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using PX.Common;
using PX.Data;
using PX.Commerce.Core.REST;
using Polly;

namespace PX.Commerce.Amazon.API.Rest.Client.Common
{
	public class AmazonRestClient : RetryCapableRESTClientBase<AmazonRestClient.HttpCallContext>, IAmazonRestClient
	{
		private const string AccessTokenHeaderName = "x-amz-access-token";
		private const string NextTokenParamName = "NextToken";
		private const string NextTokenLowerParamName = "nextToken";

		private const string PaginationToken = "paginationToken";

		private const string WWWAuthHeader = "WWW-Authenticate";
		private const string CommerceAmazonMaxAttempts = "CommerceAmazonMaxApiCallAttempts";

		private readonly IHttpClientFactory _httpClientFactory;
		private readonly IAmazonCloudServiceClient _cloudServiceClient;
		private readonly IEnumerable<HttpStatusCode> _httpStatusesForReauthorization;

		private static ConcurrentDictionary<string, LeakyController> _controllers;
		private readonly JsonSerializerSettings _serializerSettings;

		protected int MaximumNumberOfRepeatedRequest { get; }
		protected IRestOptions Options { get; set; }
		protected int MaximumApiCalls { get; }


		private readonly Serilog.ILogger _logger;

		protected readonly IReadOnlyList<HttpStatusCode> httpStatusesForReauthorization =
			[HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden];

		protected readonly IReadOnlyList<HttpStatusCode> httpStatusesForLogsSkipping =
			[HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden, HttpStatusCode.NotFound];

		public AmazonRestClient(IAmazonCloudServiceClient cloudServiceClient,
			IHttpClientFactory httpClientFactory,
			JsonSerializerSettings serializerSettings,
			IRestOptions options,
			Serilog.ILogger logger)
			: base(WebConfig.GetInt(CommerceAmazonMaxAttempts, 10))
		{
			_cloudServiceClient = cloudServiceClient;
			_httpStatusesForReauthorization = new List<HttpStatusCode> { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden };
			_controllers = new ConcurrentDictionary<string, LeakyController>();
			_httpClientFactory = httpClientFactory;
			_serializerSettings = serializerSettings;
			this.Options = options;
			this._logger = logger;
			MaximumApiCalls = WebConfig.GetInt(CommerceAmazonMaxAttempts, 11) + 1;
			this.MaximumNumberOfRepeatedRequest = WebConfig.GetInt(BCConstants.COMMERCE_RETRY_COUNT, 10);
		}

		public async IAsyncEnumerable<T> GetAll<T, TP, TR>(AmazonRequest request, string url, CreateRestrictedDataTokenRequest createRestrictedDataToken = null, CancellationToken cancellationToken = default)
			where T : class, new()
			where TP : class, IEntityPayloadResponse<TR>, new()
			where TR : class, IEntityListResponse<T>, new()
		{
			await foreach (T entity in GetListOfAllEntities<T, TP, TR>(request, url, createRestrictedDataToken, cancellationToken))
				yield return entity;
		}

		public async IAsyncEnumerable<T> GetAll<T, TP>(AmazonRequest request, string url, CreateRestrictedDataTokenRequest createRestrictedDataToken = null, CancellationToken cancellationToken = default)
			where T : class, new()
			where TP : class, IEntitiesResponse<T>, new()
		{
			await foreach (T entity in this.GetListOfAllEntities<T, TP>(request, url, createRestrictedDataToken, cancellationToken))
				yield return entity;
		}

		private async IAsyncEnumerable<T> GetListOfAllEntities<T, TP>(AmazonRequest request, string url, CreateRestrictedDataTokenRequest createRestrictedDataToken, CancellationToken cancellationToken = default)
			where T : class, new()
			where TP : class, IEntitiesResponse<T>, new()
		{
			bool needGet = true;
			do
			{
				cancellationToken.ThrowIfCancellationRequested();

				var response = await ExecuteRequestAsync<TP>(request, url, cancellationToken, createRestrictedDataToken);
				var payload = response.Data?.Payload;

				if (payload is null && string.IsNullOrWhiteSpace(response.RestError?.Message))
					throw new ApiException(response);

				if (payload.Any())
				{
					foreach (var item in payload)
						yield return item;

					if (response.Data.Pagination?.NextToken != null)
					{
						request.QueryParameters[AmazonRestClient.PaginationToken] = response.Data.Pagination?.NextToken;
						request.ResetAttempts();
					}
					else
					{
						needGet = false;
					}
				}
				else
					needGet = false;

			} while (needGet);
		}

		private async IAsyncEnumerable<T> GetListOfAllEntities<T, TP, TR>(AmazonRequest request, string url, CreateRestrictedDataTokenRequest createRestrictedDataToken, CancellationToken cancellationToken = default)
			where T : class, new()
			where TP : class, IEntityPayloadResponse<TR>, new()
			where TR : class, IEntityListResponse<T>, new()
		{
			bool needGet = true;
			do
			{
				cancellationToken.ThrowIfCancellationRequested();
				AmazonRestResponse<TP> response = await this.ExecuteRequestAsync<TP>(request, url, cancellationToken, createRestrictedDataToken);

				var payload = response.Data?.Payload;

				if (payload.Data is null && string.IsNullOrWhiteSpace(response.RestError?.Message))
					throw new ApiException(response);

				if (payload?.Data != null)
				{
					foreach (var item in payload.Data)
						yield return item;

					if (payload.NextToken != null)
					{
						request.QueryParameters[GetNextTokenName(request.RequestUri)] = payload.NextToken;
						request.ResetAttempts();
					}
					else
					{
						needGet = false;
					}
				}
				else
					needGet = false;

			} while (needGet);
		}

		private string GetNextTokenName(string requestURI)
		{
			const string transactionRequestURI = "finances/2024-06-19/transactions";

			return requestURI.Equals(transactionRequestURI, StringComparison.OrdinalIgnoreCase)
				? AmazonRestClient.NextTokenLowerParamName
				: AmazonRestClient.NextTokenParamName;
		}



		protected async Task RefreshServiceURI(AmazonRequest request)
		{
			_logger.LogCommerceError(BCLogScopeFactory.ForType(GetType()), "Api call failed with code NotFound. Retry Count:{retry}", request.Attempts);
			request.BaseUri = (await _cloudServiceClient.RefreshServiceUrlAsync())?.ToString();
		}

		private HttpResponseMessage GetHttpResponseFromRestResponse(AmazonRestResponse restResponse)
		{
			var httpResponseMessage = new HttpResponseMessage(restResponse.StatusCode);
			httpResponseMessage.Headers.Add(WWWAuthHeader, restResponse.Headers.Where(x => x.Key == WWWAuthHeader).FirstOrDefault().Value?.ToString());
			return httpResponseMessage;
		}

		public async Task<T> Get<T, TR>(AmazonRequest request, string url, CreateRestrictedDataTokenRequest createRestrictedDataToken = null, CancellationToken cancellationToken = default)
			where T : class, new()
			where TR : class, IEntityResponse<T>, new()
		{
			// make the HTTP request
			var response = await ExecuteRequestAsync<TR>(request, url, cancellationToken, createRestrictedDataToken);
			T result = response.Data?.Payload;

			if (result is null && string.IsNullOrWhiteSpace(response.RestError?.Message))
				throw new ApiException(response);

			return result;
		}

		public async Task<T> Get<T>(AmazonRequest request, string url, CreateRestrictedDataTokenRequest createRestrictedDataToken = null, CancellationToken cancellationToken = default)
			where T : class, new()
		{
			var response = await ExecuteRequestAsync<T>(request, url, cancellationToken, createRestrictedDataToken);
			T result = response.Data;

			if (result is null && string.IsNullOrWhiteSpace(response.RestError?.Message))
				throw new ApiException(response);

			return result;
		}

		public async Task<string> GetExternalTime(AmazonRequest request, string url, CreateRestrictedDataTokenRequest createRestrictedDataToken = null, CancellationToken cancellationToken = default)
		{
			var response = await ExecuteRequestAsync(request, url, cancellationToken, createRestrictedDataToken);

			return response.Headers.FirstOrDefault(header => header.Key == "Date").Value.ToString();
		}

		protected async Task ReauthorizeRequestAsync(AmazonRequest request, AmazonRestResponse restResponse, CreateRestrictedDataTokenRequest createRestrictedDataToken, CancellationToken cancellationToken = default)
		{
			_logger.LogCommerceError(BCLogScopeFactory.ForType(GetType()), "Api call failed with Unauthorized Status code. Retry Count:{retry}", request.Attempts);

			System.Net.Http.Headers.AuthenticationHeaderValue cloudAuthentication;

			if (restResponse.Headers.Any(x => x.Key.Equals(WWWAuthHeader, StringComparison.OrdinalIgnoreCase)))
			{
				HttpResponseMessage httpResponseMessage = GetHttpResponseFromRestResponse(restResponse);
				cloudAuthentication = (await _cloudServiceClient.GetFreshAuthorizationHeaderAsync(httpResponseMessage));
			}
			else
				cloudAuthentication = (await _cloudServiceClient.GetServiceUrlAndHeader()).AuthenticationHeaderValue;

			request.Headers[HeaderNames.Authorization] = cloudAuthentication?.ToString();

			string accessToken = await GetAccessToken(createRestrictedDataToken, true, cancellationToken);
			request.Headers[AccessTokenHeaderName] = accessToken;
		}

		public async Task<AmazonRequest> PrepareRequest(
			string path,
			HttpMethod method,
			bool withAuthentication = true,
			List<(string, string)> queryParams = null,
			object postBody = null,
			Dictionary<string, string> pathParams = null,
			string contentType = ContentType.Json,
			CreateRestrictedDataTokenRequest createRestrictedDataToken = null,
			CancellationToken cancellationToken = default)
		{
			// add path parameter, if any
			if (pathParams != null)
			{
				foreach (var pathParam in pathParams)
					path = path.Replace("{" + pathParam.Key + "}", pathParam.Value);
			}

			var request = new AmazonRequest();
			request.Method = method;

			if (withAuthentication)
			{
				// Get Cloud Service Url and authorization header
				var service = await _cloudServiceClient.GetServiceUrlAndHeader();

				request.RequestUri = path.Trim('/');
				request.Headers[HeaderNames.Accept] = ContentType.Json;

				string accessToken = await GetAccessToken(createRestrictedDataToken, false, cancellationToken);

				request.Headers[AccessTokenHeaderName] = accessToken;

				//Add authorization  header, needed for cloud service
				request.Headers[HeaderNames.Authorization] = service.AuthenticationHeaderValue.ToString();

				request.BaseUri = AmazonUrlProvider.GetRegionBy(Options.BindingAmazon.Region).RegionURL.ToString();
			}
			else
			{
				request.BaseUri = path;
			}

			// add query parameter, if any
			if (queryParams != null)
			{
				foreach ((string Name, string Value) queryParameter in queryParams)
					request.QueryParameters[queryParameter.Name] = queryParameter.Value;
			}

			if (postBody != null) // http body (model or byte[]) parameter
			{
				request.Content = postBody;
				request.ContentType = contentType;
			}

			return request;
		}

		public async Task<T> Post<T>(AmazonRequest request, string url, CreateRestrictedDataTokenRequest createRestrictedDataToken = null, CancellationToken cancellationToken = default)
			 where T : class, new()
		{
			var response = await ExecuteRequestAsync<T>(request, url, cancellationToken, createRestrictedDataToken);
			T result = response.Data;

			if (result is null && string.IsNullOrWhiteSpace(response.RestError?.Message))
				throw new ApiException(response);

			return result;
		}

		public Task Put(AmazonRequest request, string url, CancellationToken cancellationToken = default) =>
			ExecuteRequestAsync(request, url, cancellationToken, null);

		private async Task<string> GetAccessToken(CreateRestrictedDataTokenRequest createRestrictedDataToken, bool forceNewToken, CancellationToken cancellationToken)
		{
			string accessToken = null;

			if (createRestrictedDataToken != null)
			{
				_logger.LogCommerceVerbose(BCLogScopeFactory.ForType(GetType()), "Adding RDT");
				accessToken = await TokenManager.GetRestrictedDataToken(Options.Binding, forceNewToken, GetRDTToken, createRestrictedDataToken, cancellationToken);
			}

			if (accessToken == null)
			{
				_logger.LogCommerceVerbose(BCLogScopeFactory.ForType(GetType()), "Adding an access token");
				accessToken = await TokenManager.GetAccessToken(Options.BindingAmazon, Options.Binding, _cloudServiceClient.GetAccessToken, forceNewToken, cancellationToken);
			}

			return accessToken;
		}

		private async Task<CreateRestrictedDataTokenResponse> GetRDTToken(CreateRestrictedDataTokenRequest tokenRequest, CancellationToken cancellationToken)
		{
			string rdtPath = "tokens/2021-03-01/restrictedDataToken";

			var request = await PrepareRequestForRDT(rdtPath, tokenRequest, cancellationToken);
			while (true)
			{
				var response = await this.ExecuteRequestAsync<CreateRestrictedDataTokenResponse>(request, rdtPath, cancellationToken, null);
				if (response.StatusCode == HttpStatusCode.OK)
					return response.Data;
				else if (response.StatusCode.IsIn(_httpStatusesForReauthorization) && request.Attempts < this.MaximumNumberOfRepeatedRequest)
				{
					await this.ReauthorizeRequestAsync(request, response, tokenRequest);
				}
				else if (response.StatusCode == HttpStatusCode.NotFound && request.Attempts < MaximumNumberOfRepeatedRequest)
				{
					await RefreshServiceURI(request);
				}
				else
				{
					if (request.Attempts >= this.MaximumNumberOfRepeatedRequest)
					{
						// when BadRequest code is returned it means API credentials are not authorized to obtain restricted data token
						if (response.StatusCode == HttpStatusCode.BadRequest)
							throw new RestrictedDataTokenNotAuthorizedException(response.RestError?.Message);
						else
							throw new ApiException(response);
					}
				}
			}
		}

		private async Task<AmazonRequest> PrepareRequestForRDT(string path, object postBody, CancellationToken cancellationToken = default)
		{
			if (string.IsNullOrWhiteSpace(path))
				throw new PXArgumentException(nameof(path), ErrorMessages.ArgumentException);

			if (postBody is null)
				throw new PXArgumentException(nameof(postBody), ErrorMessages.ArgumentNullException);

			var request = new AmazonRequest();
			request.Method = HttpMethod.Post;
			request.RequestUri = string.Format($"{"rdt"}/{Options.BindingAmazon.Region}");

			request.Headers[HeaderNames.Accept] = ContentType.Json;
			string accessToken = await this.GetAccessToken(null, false, cancellationToken);
			request.Headers[AmazonRestClient.AccessTokenHeaderName] = accessToken;

			var service = await _cloudServiceClient.GetServiceUrlAndHeader();
			request.Headers[HeaderNames.Authorization] = service.AuthenticationHeaderValue.ToString();
			request.BaseUri = service.Uri.OriginalString;

			request.Content = postBody;
			request.ContentType = ContentType.Json;

			return request;
		}

		protected async Task<AmazonRestResponse> ExecuteRequestAsync(AmazonRequest request, string url, CancellationToken cancellationToken, CreateRestrictedDataTokenRequest createRestrictedDataToken) =>
			await ExecuteRequestAsync<object>(request, url, cancellationToken, createRestrictedDataToken);

		protected async Task<AmazonRestResponse<TR>> ExecuteRequestAsync<TR>(AmazonRequest request, string url, CancellationToken cancellationToken, CreateRestrictedDataTokenRequest createRestrictedDataToken)
			where TR : class, new()
		{
			// generates a key for a current store and API, since every API has it's own limits
			// for example, it can look like this "1_orders/v0/orders/{id}"
			string key = string.Concat(Options.Binding.BindingID, "_", url);

			// create an instance of a controller that will allow us to get an available slot and process a request
			var leakyController = _controllers.GetOrAdd(key, _ => new LeakyController());

			// while the context is disposable in essence, but having it implementing IDisposable
			// results in Polly attempting to dispose it, which leads to excessive semaphore freeing
			var callContext = await HttpCallContext.Init(key, request, leakyController, GetClient(request.BaseUri), createRestrictedDataToken);

			try
			{
				cancellationToken.ThrowIfCancellationRequested();

				var ctx = await pipeline.ExecuteAsync(
					async cancellation => await SendRequest<TR>(request, callContext, cancellation),
					cancellationToken);

				return ctx.Response as AmazonRestResponse<TR>;
			}
			finally
			{
				callContext.Dispose();
			}
		}

		private async Task<HttpCallContext> SendRequest<TR>(AmazonRequest request, HttpCallContext ctx, CancellationToken cancellationToken)
		{
			HttpRequestMessage httpRequestMessage = request.ToHttpRequestMessage();

			using var httpResponseMessage = await ctx.Client.SendAsync(httpRequestMessage, cancellationToken);
			var restResponse = await FillRestResponse<TR>(httpResponseMessage);

			ctx.LeakyController.UpdateRate(restResponse.Headers);

			ctx.Response = restResponse;

			return ctx;
		}

		private async Task<AmazonRestResponse<TR>> FillRestResponse<TR>(HttpResponseMessage httpResponseMessage)
		{
			var content = await httpResponseMessage.Content.ReadAsStringAsync();
			AmazonRestResponse<TR> restResponse = new();
			restResponse.StatusCode = httpResponseMessage.StatusCode;
			restResponse.Headers = httpResponseMessage.Headers;
			restResponse.Content = content;

			if (httpResponseMessage.IsSuccessStatusCode)
			{
				restResponse.Data = DeserializeJsonFromString<TR>(content);
				_logger
					.ForContext(LogMessages.Content, restResponse.Data, true)
					.LogCommerceInfo(BCLogScopeFactory.ForAPIClient(GetType()),
						LogMessages.APIClientExecutedRequest,
						GetType().Name, httpResponseMessage.RequestMessage.Method, typeof(TR).Name);

			}
			else
				restResponse.RestError = DeserializeError(restResponse);

			return restResponse;
		}

		private HttpClient GetClient(string baseUri)
		{
			var client = _httpClientFactory.CreateClient();
			client.BaseAddress = new Uri(baseUri);

			return client;
		}

		private AmazonRestError DeserializeError(IAmazonRestResponse response)
		{
			var restError = this.DeserializeJsonFromString<AmazonRestError>(response.Content);
			if (restError is null)
				return new AmazonRestError { Message = HttpWorkerRequest.GetStatusDescription((int)response.StatusCode) };
			
			response.RestError = restError;

			return restError;
		}

		private T DeserializeJsonFromString<T>(string content)
		{
			if (string.IsNullOrWhiteSpace(content))
				return default;

			try
			{
				return JsonConvert.DeserializeObject<T>(content, _serializerSettings);
			}
			catch (Exception exception)
			{
				this._logger.LogCommerceError(BCLogScopeFactory.ForType(GetType()), "{Description}, Content: {Content}", "Json deserialization error", content);

				return default;
			}
		}

		protected override ValueTask<TimeSpan?> GetDelay(HttpCallContext ctx, int attemptNumber)
		{
			if (ctx.Response.StatusCode == (HttpStatusCode)429)
			{
				var delayTime = ctx.LeakyController.GetDelayTime(ctx.Request.Attempts);

				return new ValueTask<TimeSpan?>(delayTime);
			}

			return new ValueTask<TimeSpan?>(TimeSpan.FromSeconds(ctx.Request.Attempts));
		}

		/// <returns>true if the operation should not be retried (i.e., the loop can be exited)</returns>
		protected override async ValueTask HandleError(HttpCallContext ctx, int attemptNumber, int attempts)
		{
			_logger
				.ForContext(LogMessages.Content, ctx.Response.Content, true)
				.LogCommerceError(BCLogScopeFactory.ForAPIClient(GetType()),
					LogMessages.APIClientRequestFailed,
						GetType().Name, ctx.Request.Method, ctx.Response.StatusCode);

			if (ctx.Request.Attempts == MaximumApiCalls)
				throw new PXException(BCMessages.RetryLimitIsExceeded, ctx.Response.RestError?.Message);

			if (ctx.Request.Attempts > MaximumNumberOfRepeatedRequest)
			{
				if (ctx.Response.StatusCode == HttpStatusCode.BadRequest
					&& ctx.Request.RequestUri.EndsWith("tokens/2021-03-01/restrictedDataToken"))
					throw new RestrictedDataTokenNotAuthorizedException(ctx.Response.RestError?.Message);
			}

			if (ctx.Response.StatusCode == (HttpStatusCode)429)
			{
				var delayTime = ctx.LeakyController.GetDelayTime(ctx.Request.Attempts);

				_logger.LogCommerceWarning(BCLogScopeFactory.ForType(GetType()),
					"Limits for {0} have been exceeded. Awaiting time is {1} seconds. Attempt {2}.",
						ctx.Key, delayTime.TotalSeconds, ctx.Request.Attempts);
			}
			else if (ctx.Response.StatusCode.IsIn(httpStatusesForReauthorization))
			{
				await ReauthorizeRequestAsync(ctx.Request, ctx.Response, ctx.RestrictedDataToken);
			}
			else if (ctx.Response.StatusCode == HttpStatusCode.NotFound)
			{
				await RefreshServiceURI(ctx.Request);
			}
			else if (ctx.Response.StatusCode == HttpStatusCode.BadRequest)
			{
				throw new ApiException(ctx.Response);
			}
		}

		protected override ValueTask<bool> IsFailure(Outcome<HttpCallContext> outcome, int attemptNumber, int attempts) =>
					new(attempts >= attemptNumber
						&& outcome.Result?.Response?.StatusCode is not (HttpStatusCode.OK or HttpStatusCode.Accepted or HttpStatusCode.Created));

		public class HttpCallContext
		{
			public string Key { get; }
			public AmazonRequest Request { get; }
			public LeakyController LeakyController { get; }
			public HttpClient Client { get; }
			public CreateRestrictedDataTokenRequest RestrictedDataToken { get; }

			public AmazonRestResponse Response { get; set; }

			private HttpCallContext(string key, AmazonRequest request, LeakyController controller, HttpClient client,
				CreateRestrictedDataTokenRequest restrictedDataToken)
			{
				Key = key;
				Request = request;
				LeakyController = controller;
				Client = client;
				RestrictedDataToken = restrictedDataToken;
			}

			public static async Task<HttpCallContext> Init(string key, AmazonRequest request,
				LeakyController controller, HttpClient client, CreateRestrictedDataTokenRequest restrictedDataToken)
			{
				await controller.GetSlotAsync();
				return new(key, request, controller, client, restrictedDataToken);
			}

			public void Dispose()
			{
				LeakyController.ReleaseSlot();
			}
		}
	}
}
