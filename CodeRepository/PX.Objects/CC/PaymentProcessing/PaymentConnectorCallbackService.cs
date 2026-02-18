using System;
using System.Web;
using JetBrains.Annotations;
using PX.Common;

namespace PX.Objects.CC.PaymentProcessing
{
	internal class PaymentConnectorCallbackService
	{
		public const string CancelParamName = "__CLOSECCHFORM";
		public const string TransactionIdParamName = "__TRANID";

		public PaymentConnectorCallbackParams FromCCPaymentPanelCallback(bool includeCacheForSearching = false, Func<string, string> getFullKey = null)
		{
			var result = new PaymentConnectorCallbackParams();
			var cancelStr = GetStringFromRequestOrCache(CancelParamName,
				getFullKey == null ? CancelParamName : getFullKey(CancelParamName),
				includeCacheForSearching);
			if (bool.TryParse(cancelStr, out var isCancelled))
			{
				result.IsCancelled = isCancelled;
			}

			var tranId = GetStringFromRequestOrCache(TransactionIdParamName,
				getFullKey == null ? TransactionIdParamName : getFullKey(TransactionIdParamName),
				includeCacheForSearching);
			if (!string.IsNullOrEmpty(tranId))
			{
				result.TransactionId = tranId;
			}

			return result;
		}

		public PaymentConnectorCallbackParams FromCommandArguments(string commandArguments)
		{
			var result = new PaymentConnectorCallbackParams();
			if (!string.IsNullOrEmpty(commandArguments))
			{
				if (commandArguments == PaymentConnectorCallbackService.CancelParamName)
					result.IsCancelled = true;
				else
					result.TransactionId = commandArguments;
			}

			return result;
		}

		private string GetStringFromRequestOrCache(string key, string fullNameKey, bool includeCacheForSearching = false)
		{
			var request = HttpContext.Current?.Request;
			return request != null
				? (request.Form.Get(key) ?? request.Headers.Get(key))
				: includeCacheForSearching ? PXContext.GetSlot<string>(fullNameKey) : null;
		}
	}

	public class PaymentConnectorCallbackParams
	{
		public bool? IsCancelled { get; set; }
		[CanBeNull] public string TransactionId { get; set; }
	}
}
