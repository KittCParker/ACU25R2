using Microsoft.AspNetCore.WebUtilities;
using Newtonsoft.Json;
using Polly;
using PX.Commerce.Core;
using PX.Commerce.Core.Logging;
using PX.Commerce.Core.REST;
using PX.Commerce.Core.Utilities;
using PX.Common;
using PX.Data;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.Shopify.API.REST
{
	public partial class SPRestClient : RetryCapableRESTClientBase<SPRestClient.HttpCallContext>, IShopifyRestClient
	{
		private const string HEADER_LIMIT = "X-Shopify-Shop-Api-Call-Limit";

		private readonly string _apiIdentifyId;
		private readonly int shopifyRetryCount = WebConfig.GetInt(ShopifyConstants.CommerceShopifyMaxAttempts, 1000);
		private readonly int delayApiCallTime = WebConfig.GetInt(ShopifyConstants.CommerceShopifyDelayTimeIfFailed, 500);
		private readonly int commerceRetryCount = WebConfig.GetInt(BCConstants.COMMERCE_RETRY_COUNT, 3);
		private readonly JsonSerializerSettings _serializerSettings;
		private readonly IHttpClientFactory _clientFactory;
		private readonly Serilog.ILogger _logger;

		protected int retryCount;
		protected string _baseUrl;

		public SPRestClient(IHttpClientFactory clientFactory, JsonSerializerSettings serializerSettings, IRestOptions options, Serilog.ILogger logger)
			: base(WebConfig.GetInt(BCConstants.COMMERCE_RETRY_COUNT, 3) + WebConfig.GetInt(ShopifyConstants.CommerceShopifyMaxAttempts, 1000))

		{
			_clientFactory = clientFactory;
			_serializerSettings = serializerSettings;
			_apiIdentifyId = options.ApiToken;
			_baseUrl = options.BaseUri;
			_logger = logger;
		}

		#region API Request

		public async Task<T> Post<T, TR>(HttpRequestMessage request, T obj, bool usingTRasBodyObj = true, CancellationToken cancellationToken = default)
			where T : class, new()
			where TR : class, IEntityResponse<T>, new()
		{
			request.Method = HttpMethod.Post;
			AddBody<T, TR>(request, obj, usingTRasBodyObj);
			var response = await ExecuteRequest<TR>(request, cancellationToken, HttpStatusCode.Created);
			T result = response.Data?.Data;
			if (result is BCAPIEntity entity) entity.JSON = response.Content;

			return result;
		}

		public async Task<bool> Post(HttpRequestMessage request, CancellationToken cancellationToken = default)
		{
			request.Method = HttpMethod.Post;
			await ExecuteRequest(request, cancellationToken, HttpStatusCode.Created);
			return true;
		}

		public async Task<T> Put<T, TR>(HttpRequestMessage request, T obj, bool usingTRasBodyObj = true, CancellationToken cancellationToken = default)
			where T : class, new() where TR : class, IEntityResponse<T>, new()
		{
			request.Method = HttpMethod.Put;
			AddBody<T, TR>(request, obj, usingTRasBodyObj);
			var response = await ExecuteRequest<TR>(request, cancellationToken, HttpStatusCode.Created);
			T result = response.Data?.Data;
			if (result is BCAPIEntity entity) entity.JSON = response.Content;

			return result;
		}

		private void AddBody<T, TR>(HttpRequestMessage request, T obj, bool usingTRasBodyObj)
			where T : class, new()
			where TR : class, IEntityResponse<T>, new()
		{
			object _obj = usingTRasBodyObj ? new TR() { Data = obj } : obj;
			request.Content = new StringContent(JsonConvert.SerializeObject(_obj, _serializerSettings));
			request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
		}

		public async Task<bool> Delete(HttpRequestMessage request, CancellationToken cancellationToken = default)
		{
			request.Method = HttpMethod.Delete;
			await ExecuteRequest(request, cancellationToken, HttpStatusCode.NotFound);
			return true;
		}

		public async Task<T> Get<T, TR>(HttpRequestMessage request, CancellationToken cancellationToken = default)
			where T : class, new() where TR : class, IEntityResponse<T>, new()
		{
			request.Method = HttpMethod.Get;
			var response = await ExecuteRequest<TR>(request, cancellationToken, HttpStatusCode.NotFound);

			T result = response.Data?.Data;
			if (result is BCAPIEntity entity) entity.JSON = response.Content;
			return result;
		}

		public async Task<(T, HttpResponseHeaders)> GetWithHeaders<T, TR>(HttpRequestMessage request, CancellationToken cancellationToken = default)
			where T : class, new() where TR : class, IEntityResponse<T>, new()
		{
			request.Method = HttpMethod.Get;
			var response = await ExecuteRequest<TR>(request, cancellationToken, HttpStatusCode.NotFound);
			T result = response.Data?.Data;

			return (result, response.Headers);
		}

		public async IAsyncEnumerable<T> GetAll<T, TR>(HttpRequestMessage request, CancellationToken cancellationToken = default) where T : class, new() where TR : class, IEntitiesResponse<T>, new()
		{
			request.Method = HttpMethod.Get;
			bool needGet = true;
			while (needGet)
			{
				cancellationToken.ThrowIfCancellationRequested();
				var response = await ExecuteRequest<TR>(request, cancellationToken, null);
				if (response.StatusCode == HttpStatusCode.OK)
				{
					var entities = response.Data?.Data;

					if (entities != null)
					{
						var any = false;
						foreach (T entity in entities)
						{
							any = true;
							yield return entity;

						}
						if (any && TryGetNextPageUrl(response.Headers, out _, out var nextUrl))
						{
							request = MakeHttpRequest(nextUrl);
							request.Method = HttpMethod.Get;
							needGet = true;
						}
						else
							needGet = false;
					}
					else
						yield break;
				}
				else
				{
					throw new RestException(response);
				}
			}
		}

		private bool TryGetNextPageUrl(HttpResponseHeaders header, out string previousUrl, out string nextUrl)
		{
			previousUrl = nextUrl = default;
			if (header == null || !header.Any()) return false;
			var linkStr = header.FirstOrDefault(x => string.Equals(x.Key, "Link", StringComparison.InvariantCultureIgnoreCase)).Value?.FirstOrDefault()?.ToString();
			if (linkStr == null || string.IsNullOrWhiteSpace(linkStr)) return false;

			Match previousMatch = Regex.Match(linkStr, $@"<{_baseUrl}([^\s]*)>;\s*rel=""previous""", RegexOptions.IgnoreCase);
			if (previousMatch.Success && !string.IsNullOrWhiteSpace(previousMatch.Groups[1].Value))
			{
				previousUrl = previousMatch.Groups[1].Value;
			}

			Match nextMatch = Regex.Match(linkStr, $@"<{_baseUrl}([^\s]*)>;\s*rel=""next""", RegexOptions.IgnoreCase);
			if (nextMatch.Success && !string.IsNullOrWhiteSpace(nextMatch.Groups[1].Value))
			{
				nextUrl = nextMatch.Groups[1].Value;
				if (Regex.IsMatch(nextUrl, $@"limit=\d+", RegexOptions.IgnoreCase))
					nextUrl = Regex.Replace(nextUrl, $@"limit=\d+", "limit=250", RegexOptions.IgnoreCase);
				else
					nextUrl += "&limit=250";
				return true;
			}
			return false;
		}
		#endregion

		public HttpRequestMessage MakeHttpRequest(string uri, Dictionary<string, string> urlSegments = null)
		{
			var request = new HttpRequestMessage();

			request.RequestUri = urlSegments != null ? new Uri(QueryHelpers.AddQueryString(Path.Combine(_baseUrl.ToString() + uri), urlSegments))
			: new Uri(Path.Combine(_baseUrl.ToString() + uri));
			return request;
		}

		private async ValueTask<HttpCallContext> PerformRequest(HttpCallContext context, CancellationToken cancellationToken)
		{
			context.Reset();
			cancellationToken.ThrowIfCancellationRequested();
			var (originalRequest, client, requestRateController, restResponse) = context;

			requestRateController.GrantAccess();
			var request = await originalRequest.CloneAsync();
			request.Headers.AddOrReplace(ShopifyConstants.XShopifyAccessToken, _apiIdentifyId);

			var response = context.Response = await client.SendAsync(request, cancellationToken);

			requestRateController.UpdateController(
				response.Headers
					?.FirstOrDefault(x => string.Equals(x.Key, HEADER_LIMIT, StringComparison.OrdinalIgnoreCase))
					.Value
					?.FirstOrDefault());

			restResponse.StatusCode = response.StatusCode;
			restResponse.Headers = response.Headers;
			var content = await response.Content.ReadAsStringAsync();
			restResponse.Content = content;
			restResponse.IsSuccessStatusCode = response.IsSuccessStatusCode;
			if (!response.IsSuccessStatusCode)
				restResponse.BCRestError = DeserializeJsonFromString<BCRestError>(content);

			return context;
		}

		/// <summary>
		/// Execute request with httpclient and returns deserialized object in BC restresponse
		/// </summary>
		/// <typeparam name="TR"></typeparam>
		/// <param name="request"></param>
		/// <param name="cancellationToken"></param>
		/// <param name="allowedStatus"></param>
		/// <returns></returns>
		/// <exception cref="PXException"></exception>
		protected async Task<BCRestResponse<TR>> ExecuteRequest<TR>(
			HttpRequestMessage request,
			CancellationToken cancellationToken,
			HttpStatusCode? allowedStatus) where TR : class, new()
		{
			var response = await ExecuteRequest(request, cancellationToken, allowedStatus);
			BCRestResponse<TR> restResponse = BCRestResponse<TR>.FromResponse(response);
			if (response.IsSuccessStatusCode)
			{
				try
				{
					restResponse.Data = DeserializeJsonFromString<TR>(restResponse.Content);

					_logger
						.ForContext(LogMessages.Content, restResponse.Data, true)
						.LogCommerceInfo(BCLogScopeFactory.ForAPIClient(GetType()),
							LogMessages.APIClientExecutedRequest,
							GetType().Name, request.Method, typeof(TR).Name);
				}
				catch
				{
					restResponse.Data = default(TR);
				}
			}

			return restResponse;
		}

		/// <summary>
		/// ExecuteRequest with httpclient and return Bcrestresponse
		/// </summary>
		/// <param name="originalRequest"></param>
		/// <param name="cancellationToken"></param>
		/// <returns></returns>
		/// <exception cref="Exception"></exception>
		protected async Task<IBCRestResponse> ExecuteRequest(
			HttpRequestMessage originalRequest,
			CancellationToken cancellationToken,
			HttpStatusCode? allowedStatus)
		{
			var requestRateController = RequestRateControllers.GetController(_apiIdentifyId);
			if (requestRateController == null) throw new PXException(ShopifyMessages.TooManyApiCalls);
			cancellationToken.ThrowIfCancellationRequested();

			var context = new HttpCallContext(
				originalRequest,
				_clientFactory.CreateClient(),
				_baseUrl,
				requestRateController,
				allowedStatus,
				commerceRetryCount,
				shopifyRetryCount);

			try
			{
				var result = await pipeline.ExecuteAsync(PerformRequest, context, cancellationToken);
				return result.BcResponse;
			}
			finally
			{
				context.Dispose();
			}
		}

		protected void CheckResponse(HttpResponseMessage response, string message)
		{
			if (!string.IsNullOrEmpty(response?.StatusCode.ToString()) && int.TryParse(response?.StatusCode.ToString(), out var intCode) && intCode == 429)
			{

				throw new RestShopifyApiCallLimitException(message);
			}
			else if (response?.StatusCode == default(System.Net.HttpStatusCode))
			{
				if (retryCount < commerceRetryCount)
				{
					retryCount++;
					Thread.Sleep(1000 * retryCount);
				}

				else
				{
					throw new PXException(BCMessages.RetryLimitIsExceeded, message);
				}
			}
		}

		private T DeserializeJsonFromString<T>(string content)
		{
			if (string.IsNullOrWhiteSpace(content)) return default;
			try
			{
				JsonSerializer _serializer = JsonSerializer.Create(_serializerSettings);
				return JsonConvert.DeserializeObject<T>(content, _serializerSettings);
			}
			catch (Exception ex)
			{
				throw new Exception($"{ex.Message}. Json data content: {content}", ex);
			}
		}

		/// <inheritdoc/>
		protected override ValueTask<TimeSpan?> GetDelay(HttpCallContext context, int attemptNumber) =>
			new(context.FailedWithRateLimitException
				? TimeSpan.FromMilliseconds(delayApiCallTime)
				: TimeSpan.FromSeconds(commerceRetryCount - context.LeftAttempts + 1));

		/// <inheritdoc/>
		protected override ValueTask HandleError(HttpCallContext ctx, int attemptNumber, int attempts)
		{
			_logger
				.ForContext(LogMessages.Content, ctx.Response.Content, true)
				.LogCommerceError(BCLogScopeFactory.ForAPIClient(GetType()),
					LogMessages.APIClientRequestFailed,
						GetType().Name, ctx.OriginalRequest.Method, ctx.Response.StatusCode);

			// invocation cancelled
			if (ctx.Response is null) return new();

			// non-expected success status
			if (ctx.BcResponse.BCRestError is null) return new();

			var response = ctx.Response;
			var message = ctx.BcResponse.BCRestError.Message;

			_logger.LogCommerceError(BCLogScopeFactory.ForAPIClient(GetType()),
				new RestException(ctx.BcResponse));

			if (ctx is { FailedWithRateLimitException: true, LeftRateLimitedAttempts: <= 0 })
				throw new PXException(ShopifyMessages.TooManyApiCalls);

			if (response?.StatusCode == default(HttpStatusCode) && ctx.LeftAttempts <= 0)
				throw new RestShopifyApiCallLimitException(message);

			if (ctx.LeftAttempts <= 0)
				throw new RestException(ctx.BcResponse);

			return new();
		}

		/// <inheritdoc/>
		protected override ValueTask<bool> IsFailure(Outcome<HttpCallContext> outcome, int attemptNumber, int attempts)
		{
			// the point is to propagate exception if one is observed
			if (outcome.Exception is not null) return new ValueTask<bool>(false);

			var response = outcome.Result!.Response;

			if (response is null) return new ValueTask<bool>(true);

			outcome.Result.FailedWithRateLimitException = response.StatusCode == (HttpStatusCode)429;

			if (outcome.Result.FailedWithRateLimitException)
				outcome.Result.LeftRateLimitedAttempts--;
			else
				outcome.Result.LeftAttempts--;

			return new ValueTask<bool>(!outcome.Result.AllowedStatuses.Contains(response.StatusCode));
		}

		public class HttpCallContext
		{
			/// <summary>
			/// Create context from all prerequisites
			/// </summary>
			/// <param name="originalRequest"></param>
			/// <param name="client"></param>
			/// <param name="baseUrl"></param>
			/// <param name="requestRateController"></param>
			/// <param name="allowedStatus">Additional status to be considered as successful.</param>
			public HttpCallContext(
				HttpRequestMessage originalRequest,
				HttpClient client,
				string baseUrl,
				RequestRateController requestRateController,
				HttpStatusCode? allowedStatus,
				int leftAttempts,
				int leftRateLimitedAttempts)
			{
				OriginalRequest = originalRequest;
				Client = client;
				RequestRateController = requestRateController;
				LeftAttempts = leftAttempts + 1;
				LeftRateLimitedAttempts = leftRateLimitedAttempts + 1;
				BcResponse = new BCRestResponse();
				AllowedStatuses = allowedStatus.HasValue ? [allowedStatus.Value, HttpStatusCode.OK] : [HttpStatusCode.OK];

				Client.BaseAddress = new Uri(baseUrl);
			}

			public HttpResponseMessage? Response { get; set; }

			public IBCRestResponse BcResponse { get; set; }

			public HttpRequestMessage OriginalRequest { get; set; }

			public HttpClient Client { get; }
			public RequestRateController RequestRateController { get; }
			public int LeftAttempts { get; set; }
			public int LeftRateLimitedAttempts { get; set; }

			public bool FailedWithRateLimitException { get; set; }

			public HttpStatusCode[] AllowedStatuses { get; set; }

			public void Deconstruct(
				out HttpRequestMessage originalRequest,
				out HttpClient client,
				out RequestRateController requestRateController,
				out IBCRestResponse bcResponse)
			{
				originalRequest = OriginalRequest;
				client = Client;
				requestRateController = RequestRateController;
				bcResponse = BcResponse;
			}

			/// <summary>
			/// Clean up internal state before repeated invocation
			/// </summary>
			public void Reset()
			{
				FailedWithRateLimitException = false;
				Response?.Dispose();
				Response = null;
				BcResponse = new BCRestResponse();
			}

			public void Dispose()
			{
				Client.Dispose();
			}
		}
	}
}
