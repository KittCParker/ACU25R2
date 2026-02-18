#nullable enable

using PX.Commerce.Core;
using PX.Commerce.Shopify.API.GraphQL;
using PX.Data;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Text;
using System.Web;
using System;

namespace PX.Commerce.Shopify.Utilities;

/// <summary>
/// Provides a set of helper methods for performing basic operations and manipulations related to Shopify's webhooks.
/// </summary>
public class WebhookHelper
{
	/// <summary>
	/// Retrieves the collection of field names that should be serialized and sent in the <see cref="WebHookMessage"/>.
	/// </summary>
	/// <returns>A collection of fields names.</returns>
	public virtual IEnumerable<string> WebhookMessageFieldsToInclude { get; } = ["id", "order_id", "created_at", "updated_at"];

	/// <summary>
	/// Formats webhookURL to use ERP format.
	/// </summary>
	/// <param name="baseUrl">Initial format to perform the conversion.</param>
	/// <param name="hookDestination">The hook destination.</param>
	/// <param name="connectorType">The type of connector used.</param>
	/// <param name="bindingID">The binding ID to be used</param>
	/// <returns>The formatted URL.</returns>
	public virtual string FormatWebhookURL(string baseUrl, string hookDestination, string connectorType, string bindingID)
	{
		if (string.IsNullOrWhiteSpace(baseUrl)) throw new ArgumentNullException(nameof(baseUrl));
		if (string.IsNullOrWhiteSpace(hookDestination)) throw new ArgumentNullException(nameof(hookDestination));
		if (string.IsNullOrWhiteSpace(connectorType)) throw new ArgumentNullException(nameof(connectorType));
		if (string.IsNullOrWhiteSpace(bindingID)) throw new ArgumentNullException(nameof(bindingID));

		Uri uri = new(baseUrl, UriKind.RelativeOrAbsolute);
		NameValueCollection query = HttpUtility.ParseQueryString(uri.Query);
		query.Add("type", connectorType);
		query.Add("company", PXAccess.GetCompanyName() ?? string.Empty);
		query.Add("binding", bindingID);

		UriBuilder uriBuilder = new(uri)
		{
			Query = query.ToString(),
			Path = string.Equals(uri.AbsolutePath, BCConstants.Slash)
				? hookDestination
				: uri.AbsolutePath + hookDestination,
		};

		return uriBuilder.Uri.ToString();
	}

	/// <summary>
	/// Formats webhook topic response from push notification into a GraphQL topic.
	/// </summary>
	/// <param name="scopeResponse">Topic to be formatted.</param>
	/// <returns>Formatted string.</returns>
	public virtual string FormatTopicResponseFromPushMessage(string scopeResponse)
	{
		if (string.IsNullOrWhiteSpace(scopeResponse)) return string.Empty;
		char slash = BCConstants.Slash[0];

		StringBuilder stringBuilder = new(scopeResponse.Length);
		foreach (char ch in scopeResponse)
		{
			if (char.Equals(slash, ch))
				stringBuilder.Append(BCConstants.Underscore);
			else
				stringBuilder.Append(char.ToUpper(ch));
		}
		return stringBuilder.ToString();
	}

	/// <summary>
	/// Checks whether the provided <paramref name="externRealTimeInfo"/> has valid real-time information based on its supported status,
	/// webhook type, and the presence of a specified <paramref name="scope"/>.
	/// </summary>
	/// <param name="externRealTimeInfo">The entity's RealtimeInfo.</param>
	/// <param name="scope">The push notification scope to be checked.</param>
	/// <returns>True if the <paramref name="externRealTimeInfo"/> is a valid result, otherwise false.</returns>
	public virtual bool IsValidRealTimeInfo(ExternRealtimeInfo externRealTimeInfo, string scope)
		=> externRealTimeInfo.Supported && externRealTimeInfo.WebHookType is not null && externRealTimeInfo.WebHooks.Contains(scope);
}
