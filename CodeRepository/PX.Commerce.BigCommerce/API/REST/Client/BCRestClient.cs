using Microsoft.AspNetCore.WebUtilities;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Polly;
using PX.Commerce.Core;
using PX.Commerce.Core.Logging;
using PX.Commerce.Core.REST;
using PX.Commerce.Core.Utilities;
using PX.Common;
using PX.Data;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace PX.Commerce.BigCommerce.API.REST
{
	public class BCRestClient : RetryCapableRESTClientBase<BCRestClient.HttpCallContext>, IBigCommerceRestClient
	{
		private readonly IHttpClientFactory _clientFactory;
		private readonly JsonSerializerSettings _serializerSettings;
		private readonly IRestOptions _options;
		private readonly Serilog.ILogger _logger;
		protected readonly int commerceRetryCount = WebConfig.GetInt(BCConstants.COMMERCE_RETRY_COUNT, 3);

		public BCRestClient(IHttpClientFactory clientFactory, JsonSerializerSettings serializerSettings, IRestOptions options, Serilog.ILogger logger)
			: base(WebConfig.GetInt(BCConstants.COMMERCE_RETRY_COUNT, 3))
		{
			_clientFactory = clientFactory;
			_serializerSettings = serializerSettings;
			_options = options;
			_logger = logger;
		}

		#region API version 2
		public async Task<T> Post<T>(HttpRequestMessage request, T obj)
			where T : class, new()
		{
			request.Method = HttpMethod.Post;
			AddBody<T>(request, obj);
			var response = await Execute<T>(request);
			response.RequestBody = obj;
			if (response.StatusCode == HttpStatusCode.Created || response.StatusCode == HttpStatusCode.OK)
			{
				T result = response.Data;

				if (result != null && result is BCAPIEntity) (result as BCAPIEntity).JSON = response.Content;

				return result;
			}

			if (response.StatusCode == HttpStatusCode.Unauthorized)
			{
				throw new Exception($"Cannot insert {obj.GetType().Name}");
			}

			throw new RestException(response);
		}

		public async Task<T> Put<T>(HttpRequestMessage request, T obj)
			where T : class, new()
		{
			request.Method = HttpMethod.Put;
			AddBody<T>(request, obj);

			var response = await Execute<T>(request);
			response.RequestBody = obj;
			if (response.StatusCode == HttpStatusCode.Created || response.StatusCode == HttpStatusCode.OK || response.StatusCode == HttpStatusCode.NoContent)
			{
				T result = response.Data;

				if (result != null && result is BCAPIEntity) (result as BCAPIEntity).JSON = response.Content;

				return result;
			}

			if (response.StatusCode == HttpStatusCode.Unauthorized)
			{
				throw new Exception($"Cannot update {obj.GetType().Name}");
			}

			throw new RestException(response);
		}

		public async Task<bool> Delete(HttpRequestMessage request)
		{
			request.Method = HttpMethod.Delete;
			var response = await Execute(request);
			if (response.StatusCode == HttpStatusCode.OK || response.StatusCode == HttpStatusCode.NoContent || response.StatusCode == HttpStatusCode.NotFound)
			{
				return true;
			}

			throw new RestException(response);
		}

		public async Task<T> Get<T>(HttpRequestMessage request)
			where T : class, new()
		{
			request.Method = HttpMethod.Get;
			var response = await Execute<T>(request);

			if (response.StatusCode == HttpStatusCode.OK || response.StatusCode == HttpStatusCode.NoContent || response.StatusCode == HttpStatusCode.NotFound)
			{
				T result = response.Data;

				if (result != null && result is BCAPIEntity) (result as BCAPIEntity).JSON = response.Content;
				if (result != null && result is IEnumerable<BCAPIEntity>) (result as IEnumerable<BCAPIEntity>).ForEach(e => e.JSON = response.Content);

				return result;
			}

			if (response.StatusCode == HttpStatusCode.InternalServerError && string.IsNullOrEmpty(response.Content))
			{
				throw new Exception(BigCommerceMessages.InternalServerError);
			}
			throw new RestException(response);
		}
		#endregion

		#region API version 3
		public async Task<TE> Post<T, TE>(HttpRequestMessage request, T entity)
			where T : class, new()
			where TE : IEntityResponse<T>, new()
		{
			request.Method = HttpMethod.Post;
			AddBody<T>(request, entity);
			var response = await Execute<TE>(request);
			response.RequestBody = entity;
			if (response.StatusCode == HttpStatusCode.Created || response.StatusCode == HttpStatusCode.OK)
			{
				TE result = response.Data;

				if (result?.Data != null && result?.Data is BCAPIEntity) (result?.Data as BCAPIEntity).JSON = response.Content;

				return result;
			}

			throw new RestException(response);
		}
		public async Task<TE> Post<T, TE>(HttpRequestMessage request, List<T> entities)
			where T : class, new()
			where TE : IEntitiesResponse<T>, new()
		{
			request.Method = HttpMethod.Post;
			AddBody(request, entities);
			var response = await Execute<TE>(request);
			response.RequestBody = entities;
			if (response.StatusCode == HttpStatusCode.Created || response.StatusCode == HttpStatusCode.OK)
			{
				TE result = response.Data;

				if (result?.Data != null && result?.Data is IEnumerable<BCAPIEntity>) (result?.Data as IEnumerable<BCAPIEntity>).ForEach(e => e.JSON = response.Content);

				return result;
			}

			throw new RestException(response);
		}
		public async Task<TE> Post<T, TE>(HttpRequestMessage request, TE entity)
			where T : class, new()
			where TE : IEntityResponse<T>, new()
		{
			request.Method = HttpMethod.Post;
			AddBody(request, entity.Data);
			var response = await Execute<TE>(request);
			response.RequestBody = entity.Data;
			if (response.StatusCode == HttpStatusCode.Created || response.StatusCode == HttpStatusCode.OK)
			{
				TE result = response.Data;

				if (result?.Data != null && result?.Data is BCAPIEntity) (result?.Data as BCAPIEntity).JSON = response.Content;

				return result;
			}

			throw new RestException(response);
		}

		public async Task<TE> Put<T, TE>(HttpRequestMessage request, T entity)
			where T : class, new()
			where TE : IEntityResponse<T>, new()
		{
			request.Method = HttpMethod.Put;
			AddBody(request, entity);

			var response = await Execute<TE>(request);
			response.RequestBody = entity;
			if (response.StatusCode == HttpStatusCode.Created || response.StatusCode == HttpStatusCode.OK || response.StatusCode == HttpStatusCode.NoContent)
			{
				TE result = response.Data;

				if (result?.Data != null && result?.Data is BCAPIEntity) (result?.Data as BCAPIEntity).JSON = response.Content;

				return result;
			}

			throw new RestException(response);
		}
		public async Task<TE> Put<T, TE>(HttpRequestMessage request, List<T> entities)
			where T : class, new()
			where TE : IEntitiesResponse<T>, new()
		{
			request.Method = HttpMethod.Put;
			AddBody(request, entities);

			var response = await Execute<TE>(request);
			response.RequestBody = entities;
			if (response.StatusCode == HttpStatusCode.Created || response.StatusCode == HttpStatusCode.OK || response.StatusCode == HttpStatusCode.NoContent)
			{
				TE result = response.Data;

				if (result?.Data != null && result?.Data is IEnumerable<BCAPIEntity>) (result?.Data as IEnumerable<BCAPIEntity>).ForEach(e => e.JSON = response.Content);

				return result;
			}

			throw new RestException(response);
		}
		public async Task<TE> Put<T, TE>(HttpRequestMessage request, TE entity)
			where T : class, new()
			where TE : IEntityResponse<T>, new()
		{
			request.Method = HttpMethod.Put;
			AddBody(request, entity.Data);

			var response = await Execute<TE>(request);
			response.RequestBody = entity.Data;
			if (response.StatusCode == HttpStatusCode.Created || response.StatusCode == HttpStatusCode.OK || response.StatusCode == HttpStatusCode.NoContent)
			{
				TE result = response.Data;

				if (result?.Data != null && result?.Data is BCAPIEntity) (result?.Data as BCAPIEntity).JSON = response.Content;

				return result;
			}

			throw new RestException(response);
		}

		public async Task<Response> Put<Request, Response>(HttpRequestMessage request, Request body,
			CancellationToken cancellationToken)
			where Request : class
			where Response : class
		{
			request.Method = HttpMethod.Put;
			AddBody(request, body);

			var response = await Execute<Response>(request, cancellationToken);

			if (response.StatusCode is not (HttpStatusCode.Created or HttpStatusCode.OK or HttpStatusCode.NoContent))
				throw new RestException(response);

			Response result = response.Data;

			if (result is BCAPIEntity apiEntity) apiEntity.JSON = response.Content;

			return result;
		}

		public async Task<TE> PutList<T, TE>(HttpRequestMessage request, TE entity)
			where T : class, new()
			where TE : IEntitiesResponse<T>, new()
		{
			request.Method = HttpMethod.Put;
			AddBody(request, entity.Data);

			var response = await Execute<TE>(request);
			response.RequestBody = entity.Data;
			if (response.StatusCode == HttpStatusCode.Created || response.StatusCode == HttpStatusCode.OK || response.StatusCode == HttpStatusCode.NoContent)
			{
				TE result = response.Data;

				if (result != null && result is IEnumerable<BCAPIEntity>) (result as IEnumerable<BCAPIEntity>).ForEach(e => e.JSON = response.Content);

				return result;
			}

			throw new RestException(response);
		}

		public async Task<TE> Get<T, TE>(HttpRequestMessage request)
			where T : class, new()
			where TE : IEntityResponse<T>, new()
		{
			request.Method = HttpMethod.Get;
			var response = await Execute<TE>(request);

			if (response.StatusCode == HttpStatusCode.OK || response.StatusCode == HttpStatusCode.NoContent || response.StatusCode == HttpStatusCode.NotFound)
			{
				TE result = response.Data;

				if (result?.Data != null && result?.Data is BCAPIEntity) (result?.Data as BCAPIEntity).JSON = response.Content;

				return result;
			}

			throw new RestException(response);
		}
		public async Task<TE> GetList<T, TE>(HttpRequestMessage request)
			where T : class, new()
			where TE : IEntitiesResponse<T>, new()
		{
			request.Method = HttpMethod.Get;
			var response = await Execute<TE>(request);

			if (response.StatusCode == HttpStatusCode.OK || response.StatusCode == HttpStatusCode.NoContent)
			{
				TE result = response.Data;

				if (result != null && result is IEnumerable<BCAPIEntity>) (result as IEnumerable<BCAPIEntity>).ForEach(e => e.JSON = response.Content);

				return result;
			}

			throw new RestException(response);
		}

		private void AddBody<T>(HttpRequestMessage request, T obj)
			where T : class
		{
			request.Content = new StringContent(JsonConvert.SerializeObject(obj, _serializerSettings));
			request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
		}

		#endregion

		public async Task<BCRestResponse<T>> Execute<T>(HttpRequestMessage request, CancellationToken cancellationToken = default)
		{
			var response = await Execute(request, cancellationToken);
			BCRestResponse<T> restResponse = BCRestResponse<T>.FromResponse(response);
			if (restResponse.IsSuccessStatusCode)
			{
				try
				{
					restResponse.Data = DeserializeJsonFromString<T>(restResponse.Content);

					_logger
						.ForContext(LogMessages.Content, restResponse.Data, true)
						.LogCommerceInfo(BCLogScopeFactory.ForAPIClient(GetType()),
							LogMessages.APIClientExecutedRequest,
							GetType().Name, request.Method, typeof(T).Name);
				}
				catch
				{
					restResponse.Data = default(T);
				}
			}

			return restResponse;
		}

		public async Task<IBCRestResponse> Execute(HttpRequestMessage originalRequest, CancellationToken cancellationToken = default)
		{
			cancellationToken.ThrowIfCancellationRequested();
			using var client = _clientFactory.CreateClient();
			PrepareClient(client);

			var result = await pipeline.ExecuteAsync(
				async cancellation => await SendRequest(originalRequest, client, cancellation),
				cancellationToken);

			return result.Response;
		}

		private async Task<HttpCallContext> SendRequest(HttpRequestMessage originalRequest, HttpClient client, CancellationToken cancellationToken)
		{
			HttpRequestMessage request = await PrepareRequest(originalRequest);
			IBCRestResponse restResponse = new BCRestResponse();
			using var response = await client.SendAsync(request, cancellationToken);

			restResponse.StatusCode = response.StatusCode;
			restResponse.Headers = response.Headers;
			var content = await response.Content.ReadAsStringAsync();
			restResponse.Content = content;
			restResponse.IsSuccessStatusCode = response.IsSuccessStatusCode;

			SetError(restResponse);

			return new(restResponse, request, content);
		}

		/// <inheritdoc />
		protected override ValueTask<bool> IsFailure(Outcome<HttpCallContext> result, int attemptNumber, int attempts) =>
			new((result.Exception is not null
				 || (int)result.Result.Response.StatusCode is 429)
				&& attempts >= attemptNumber);

		/// <inheritdoc />
		protected override ValueTask HandleError(HttpCallContext ctx, int attemptNumber, int attempts)
		{
			_logger
				.ForContext(LogMessages.Content, ctx.Response.Content, true)
				.LogCommerceError(BCLogScopeFactory.ForAPIClient(GetType()),
					LogMessages.APIClientRequestFailed,
						GetType().Name, ctx.Request.Method, ctx.Response.StatusCode);

			if (attempts == attemptNumber)
				throw new PXException(BCMessages.RetryLimitIsExceeded);

			return new ValueTask();
		}

		private void SetError(IBCRestResponse response)
		{
			if (response.IsSuccessStatusCode || string.IsNullOrWhiteSpace(response.Content)) return;

			//sometimes json is array or object
			JToken token = JToken.Parse(response.Content);
			response.BCRestError = (token is JArray
					? (DeserializeJsonFromString<List<BcErrorResponse>>(response.Content)?.FirstOrDefault())
					: DeserializeJsonFromString<BcErrorResponse>(response.Content))
				?.ToError();
		}

		/// <inheritdoc />
		protected override ValueTask<TimeSpan?> GetDelay(HttpCallContext context, int attemptNumber)
		{
			if (context is null)
				return new(TimeSpan.FromSeconds(attemptNumber + 1));

			var response = context.Response;
			if ((int)response.StatusCode == 429)
			{
				if ((response.Headers.TryGetValues(BigCommerceConstants.Headers.RateLimitResetMs, out var values)
					 || response.Headers.TryGetValues(BigCommerceConstants.Headers.RateLimitWindowMs, out values))
					&& int.TryParse(values.FirstOrDefault(), out var delay))
					return new ValueTask<TimeSpan?>(TimeSpan.FromMilliseconds(delay));

				return new ValueTask<TimeSpan?>(TimeSpan.FromSeconds(attemptNumber + 1));
			}

			return new ValueTask<TimeSpan?>((TimeSpan?)null);
		}

		private void PrepareClient(HttpClient client)
		{
			client.DefaultRequestHeaders.AddOrReplace("Accept", "application/json");
			client.BaseAddress = new Uri(_options.BaseUri);
		}

		private async Task<HttpRequestMessage> PrepareRequest(HttpRequestMessage originalRequest)
		{
			HttpRequestMessage request = await originalRequest.CloneAsync();
			request.Headers.AddOrReplace(BigCommerceConstants.Headers.AuthClient, _options.XAuthClient);
			request.Headers.AddOrReplace(BigCommerceConstants.Headers.AuthToken, _options.XAuthTocken);
			return request;
		}

		public HttpRequestMessage MakeHttpRequest(string uri, Dictionary<string, string> urlSegments = null)
		{
			var request = new HttpRequestMessage();
			var url = Path.Combine(_options.BaseUri.ToString(), uri?.TrimStart(new char[] { '/' }));
			request.RequestUri = urlSegments != null ? new Uri(QueryHelpers.AddQueryString(url, urlSegments)) : new Uri(url);
			return request;
		}

		private T DeserializeJsonFromString<T>(string content)
		{
			if (string.IsNullOrWhiteSpace(content)) return default;
			try
			{
				return JsonConvert.DeserializeObject<T>(content, _serializerSettings);
			}
			catch (Exception ex)
			{
				// Acuminator disable once PX1050 HardcodedStringInLocalizationMethod
				throw new PXException($"{ex.Message}. Json data content: {content}", ex);
			}
		}

		public class HttpCallContext(IBCRestResponse Response, HttpRequestMessage Request, string Body)
		{
			public IBCRestResponse Response { get; } = Response;
			public HttpRequestMessage Request { get; } = Request;
			public string Body { get; } = Body;
		}

		private class BcErrorResponse
		{
			public BCRestError ToError() => new()
			{
				Message = $"{Status} {Title}",
				ExceptionMessage = $"Type = {Type}; Instance = {Instance}; Errors = {Errors}"
			};

			public int Status { get; set; }

			public string Title { get; set; }

			public string Type { get; set; }

			public string Instance { get; set; }

			public object Errors { get; set; }
		}
	}
}
