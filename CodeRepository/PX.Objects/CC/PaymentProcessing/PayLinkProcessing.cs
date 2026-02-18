using PX.Api.Webhooks.DAC;
using PX.CCProcessingBase.Interfaces.V2;
using PX.Common;
using PX.Data;
using PX.Objects.AR.CCPaymentProcessing;
using PX.Objects.AR.CCPaymentProcessing.Common;
using PX.Objects.AR.CCPaymentProcessing.Helpers;
using PX.Objects.AR.CCPaymentProcessing.Repositories;
using PX.Objects.AR.CCPaymentProcessing.Wrappers;
using PX.Objects.CA;
using PX.Objects.CC.PaymentProcessing.Helpers;
using PX.Objects.Extensions.PayLink;

using System;
using System.Collections.Generic;
using System.Linq;

using V2 = PX.CCProcessingBase.Interfaces.V2;

namespace PX.Objects.CC.PaymentProcessing
{
	public class PayLinkProcessing
	{
		private ICCPaymentProcessingRepository _repository;
		private PXGraph _graph;

		public PayLinkProcessing(ICCPaymentProcessingRepository repo)
		{
			_repository = repo;
			_graph = repo.Graph;
		}

		public void SetErrorStatus(Exception ex, CCPayLink payLink)
		{
			var message = ex.Message;
			if (ex is PXOuterException outerEx)
			{
				var innerMsgs = outerEx.InnerMessages;
				if (innerMsgs.Length > 0)
				{
					message = string.Join("\r\n", outerEx.InnerMessages);
				}
			}

			payLink.ActionStatus = PayLinkActionStatus.Error;
			payLink.ErrorMessage = ShrinkMessage(message);
			SetStatusDate(payLink);
			UpdatePayLink(payLink);
			Save();
		}

		public string CreateCustomerProfileId(int? baccountID, string procCenterID)
		{
			string customerPCID = CCCustomerInformationManager.CreateCustomerProfile(_repository.Graph, baccountID, procCenterID);

			using (var scope = new PXTransactionScope())
			{
				_repository.Graph.Caches[typeof(CustomerProcessingCenterID)].Insert(
					new CustomerProcessingCenterID
					{
						BAccountID = baccountID,
						CCProcessingCenterID = procCenterID,
						CustomerCCPID = customerPCID
					});
				_repository.Graph.Persist();
				scope.Complete();
			}

			return customerPCID;
		}

		public void CreateWebhook(CCProcessingCenter procCenter, WebHook webHook)
		{
			var context = new CCProcessingContext();
			context.processingCenter = procCenter;
			context.callerGraph = _repository.Graph;
			ICardProcessingReadersProvider provider = new CardProcessingReadersProvider(context);

			var processor = CreatePluginAndGetWebhookProcessor(procCenter, provider);

			var pcWebhook = new Webhook { Url = webHook.Url };
			processor.AddWebhook(pcWebhook);
		}

		public PayLinkData GetPayments(PayLinkDocument doc, CCPayLink payLink)
		{
			var procCenter = doc.ProcessingCenterID;
			var pc = GetProcessingCenter(procCenter);
			CheckProcessingCenter(pc);

			var context = new CCProcessingContext();
			context.processingCenter = pc;
			context.callerGraph = _repository.Graph;
			ICardProcessingReadersProvider provider = new CardProcessingReadersProvider(context);

			var processor = CreatePluginAndGetPayLinkProcessor(pc, provider);

			payLink.Action = PayLinkAction.Read;
			payLink.ActionStatus = PayLinkActionStatus.Open;
			payLink.ErrorMessage = null;
			SetStatusDate(payLink);
			payLink = UpdatePayLink(payLink);
			Save();

			var payLinkParams = new PayLinkSearchParams() { ExternalId = payLink.ExternalID };
			var res = SendRequestAndHandleError(() => processor.GetLinkWithTransactions(payLinkParams),
				payLink);

			UpdatePayLinkByData(payLink, res);
			return res;
		}

		//call this method only after the successful Payments processing
		public void SetLinkStatus(CCPayLink payLink, PayLinkData res)
		{
			if (res.StatusCode == V2.PayLinkStatus.Closed)
			{
				payLink.LinkStatus = PayLinkStatus.Closed;
				payLink.NeedSync = false;
				payLink.NeedReportSync = false;
				UpdatePayLink(payLink);
				Save();
			}
		}

		public void UpdatePayLinkByData(CCPayLink payLink, PayLinkData res)
		{
			SetStatuses(payLink, res);
			if (payLink.LinkStatus == PayLinkStatus.Closed)
			{
				payLink.NeedSync = false;
				payLink.NeedReportSync = false;
			}
			UpdatePayLink(payLink);
			Save();
		}

		public void CloseLink(PayLinkDocument doc, CCPayLink payLink, PayLinkProcessingParams payLinkData)
		{
			var procCenter = doc.ProcessingCenterID;
			var pc = GetProcessingCenter(procCenter);
			CheckProcessingCenter(pc);

			var context = new CCProcessingContext();
			context.processingCenter = pc;
			context.callerGraph = _repository.Graph;

			ICardProcessingReadersProvider provider = new CardProcessingReadersProvider(context);
			var processor = CreatePluginAndGetPayLinkProcessor(pc, provider);

			payLink.Action = PayLinkAction.Close;
			payLink.ActionStatus = PayLinkActionStatus.Open;
			payLink.ErrorMessage = null;
			SetStatusDate(payLink);
			payLink = UpdatePayLink(payLink);
			Save();

			var link = SendRequestAndHandleError(() => processor.CloseLink(payLinkData), payLink);

			SetStatuses(payLink, link);
			payLink.NeedSync = false;
			payLink.NeedReportSync = false;
			UpdatePayLink(payLink);
			Save();
		}

		public void SyncLink(PayLinkDocument doc, CCPayLink payLink, PayLinkProcessingParams payLinkData)
		{
			var procCenter = doc.ProcessingCenterID;
			var pc = GetProcessingCenter(procCenter);
			CheckProcessingCenter(pc);

			var context = new CCProcessingContext();
			context.processingCenter = pc;
			context.callerGraph = _repository.Graph;

			ICardProcessingReadersProvider provider = new CardProcessingReadersProvider(context);
			var processor = CreatePluginAndGetPayLinkProcessor(pc, provider);

			if (doc.PayLinkID != null && payLink.PayLinkID == doc.PayLinkID)
			{
				payLink.Action = PayLinkAction.Update;
				payLink.ActionStatus = PayLinkActionStatus.Open;
				payLink.ErrorMessage = null;
				payLink.Amount = payLinkData.Amount;
				payLink.DeliveryMethod = doc.DeliveryMethod;
				payLink.DueDate = payLinkData.DueDate;
				SetStatusDate(payLink);

				payLink = UpdatePayLink(payLink);
				Save();

				var link = SendRequestAndHandleError(() => processor.UpdateLink(payLinkData), payLink);

				SetStatuses(payLink, link);
				payLink.NeedSync = false;
				payLink.NeedReportSync = false;
				payLink.ReportAttachmentID = link.Attachments?.ElementAtOrDefault(0)?.FileID;
				UpdatePayLink(payLink);
				Save();
			}
		}

		[Obsolete(PX.Objects.Common.Messages.MethodIsObsoleteRemoveInLaterAcumaticaVersions)]
		public void CreateLink(PayLinkDocument doc, PayLinkProcessingParams payLinkData)
		{
			CreateLinkInDB(doc, payLinkData);
		}

		public CCPayLink CreateLinkInDB(PayLinkDocument doc, PayLinkProcessingParams payLinkData)
		{
			CCPayLink oldPayLink = null;
			if (doc.PayLinkID != null)
			{
				oldPayLink = GetPayLinkById(doc.PayLinkID);
			}

			if (oldPayLink != null)
			{
				CheckPayLinkNotProcessed(oldPayLink, payLinkData);
			}

			CCPayLink payLink;
			if (oldPayLink != null && !PayLinkHelper.PayLinkCreated(oldPayLink))
			{
				CheckTimeOfAttemptToCreateLink(oldPayLink);
				payLink = oldPayLink;
			}
			else
			{
				payLink = new CCPayLink();
				payLink = InsertPayLink(payLink);
			}

			if (!PayLinkHelper.PayLinkCreated(payLink) && payLink.NoteID != null
				&& payLink.ActionStatus == PayLinkActionStatus.Error)
			{
				payLinkData.CheckLinkByGuid = true;
			}

			payLink.Action = PayLinkAction.Insert;
			payLink.Amount = payLinkData.Amount;
			payLink.DeliveryMethod = doc.DeliveryMethod;
			payLink.ProcessingCenterID = doc.ProcessingCenterID;
			payLink.CuryID = doc.CuryID;
			payLink.DueDate = payLinkData.DueDate;

			if (doc.OrderType != null)
			{
				payLink.OrderType = doc.OrderType;
				payLink.OrderNbr = doc.OrderNbr;
			}
			else
			{
				payLink.DocType = doc.DocType;
				payLink.RefNbr = doc.RefNbr;
			}

			payLink.NeedSync = false;
			payLink.NeedReportSync = false;
			payLink.ActionStatus = PayLinkActionStatus.Open;
			payLink.LinkStatus = PayLinkStatus.None;
			payLink.PaymentStatus = PayLinkPaymentStatus.None;
			payLink.ErrorMessage = null;
			SetStatusDate(payLink);
			payLink = UpdatePayLink(payLink);
			Save();
			payLinkData.LinkGuid = payLink.NoteID;
			doc.PayLinkID = payLink.PayLinkID;
			return payLink;
		}

		public void SendCreateLinkRequest(CCPayLink payLink, PayLinkProcessingParams payLinkData)
		{
			var context = new CCProcessingContext();
			var pc = GetProcessingCenter(payLink.ProcessingCenterID);
			CheckProcessingCenter(pc);
			context.processingCenter = pc;
			context.callerGraph = _repository.Graph;
			ICardProcessingReadersProvider provider = new CardProcessingReadersProvider(context);

			var processor = CreatePluginAndGetPayLinkProcessor(pc, provider);

			PayLinkData link = TryToGetLinkByGuidIfNeeded(processor, payLinkData);

			if (link == null)
			{
				link = SendRequestAndHandleError(() => processor.CreateLink(payLinkData), payLink);
			}

			SetStatusDate(payLink);
			payLink.ActionStatus = PayLinkActionStatus.Success;
			payLink.LinkStatus = PayLinkStatus.Open;
			payLink.PaymentStatus = PayLinkPaymentStatus.Unpaid;
			payLink.Url = link.Url;
			payLink.ExternalID = link.Id;
			payLink.ReportAttachmentID = link.Attachments?.ElementAtOrDefault(0)?.FileID;
			
			UpdatePayLink(payLink);
			Save();
		}

		protected virtual ICCPayLinkProcessor CreatePluginAndGetPayLinkProcessor(CCProcessingCenter processingCenter, ICardProcessingReadersProvider provider)
		{
			if (processingCenter == null)
			{
				throw new PXException(AR.Messages.ERR_CCProcessingCenterNotFound);
			}

			var plugin = CreatePlugin(processingCenter);
			var processor = GetPayLinkProcessor(plugin, provider);
			return processor;
		}

		protected ICCWebhookProcessor CreatePluginAndGetWebhookProcessor(CCProcessingCenter processingCenter, ICardProcessingReadersProvider provider)
		{
			if (processingCenter == null)
			{
				throw new PXException(AR.Messages.ERR_CCProcessingCenterNotFound);
			}

			var plugin = CreatePlugin(processingCenter);
			var processor = GetWebhookProcessor(plugin, provider);
			return processor;
		}

		private PayLinkData TryToGetLinkByGuidIfNeeded(ICCPayLinkProcessor processor, PayLinkProcessingParams payLinkData)
		{
			//Sometimes it is not possible to receive and save an answer about the details of pay link,
			//so before creating a new link we need to try to get the previous one by guid.

			PayLinkData link = null;
			if (payLinkData.CheckLinkByGuid && payLinkData.LinkGuid != null)
			{
				try
				{
					link = processor.GetLink(new PayLinkSearchParams() { LinkGuid = payLinkData.LinkGuid });
				}
				catch
				{

				}
			}
			return link;
		}

		private void CheckTimeOfAttemptToCreateLink(CCPayLink payLink)
		{
			//Sometimes BE and a user through UI try to create a link almost at the same time.
			var res = DateTime.UtcNow.Subtract(payLink.StatusDate.Value).TotalMilliseconds;
			if (res <= 5000)
			{
				throw new PXException(ErrorMessages.PrevOperationNotCompleteYet);
			}
		}

		private object CreatePlugin(CCProcessingCenter processingCenter)
		{
			object plugin;
			try
			{
				plugin = CCPluginTypeHelper.CreatePluginInstance(processingCenter);
			}
			catch (PXException)
			{
				throw;
			}
			catch
			{
				throw new PXException(AR.Messages.ERR_ProcessingCenterTypeInstanceCreationFailed,
					processingCenter.ProcessingTypeName,
					processingCenter.ProcessingCenterID);
			}
			return plugin;
		}

		private void SetStatusDate(CCPayLink payLink)
		{
			payLink.StatusDate = PXTimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, LocaleInfo.GetTimeZone());
		}

		private void SetStatuses(CCPayLink payLink, PayLinkData payLinkData)
		{
			if (payLink.Action == PayLinkAction.Close
				&& payLinkData.StatusCode == V2.PayLinkStatus.Closed)
			{
				payLink.LinkStatus = PayLinkStatus.Closed;
			}
			if (payLinkData.PaymentStatusCode == V2.PayLinkPaymentStatus.Unpaid)
			{
				payLink.PaymentStatus = PayLinkPaymentStatus.Unpaid;
			}
			else if (payLinkData.PaymentStatusCode == V2.PayLinkPaymentStatus.Paid)
			{
				payLink.PaymentStatus = PayLinkPaymentStatus.Paid;
			}
			else if (payLinkData.PaymentStatusCode == V2.PayLinkPaymentStatus.PartiallyPaid)
			{
				payLink.PaymentStatus = PayLinkPaymentStatus.Incomplete;
			}
			payLink.ActionStatus = PayLinkActionStatus.Success;
			SetStatusDate(payLink);
		}

		private ICCPayLinkProcessor GetPayLinkProcessor(object pluginObject, ICardProcessingReadersProvider provider)
		{
			var v2Interface = CCProcessingHelper.IsV2ProcessingInterface(pluginObject);

			V2SettingsGenerator seetingsGen = new V2SettingsGenerator(provider);
			ICCPayLinkProcessor processor = v2Interface.CreateProcessor<ICCPayLinkProcessor>(seetingsGen.GetSettings());
			if (processor == null)
			{
				CreateAndThrowException(CCProcessingFeature.PayLink);
			}
			return processor;
		}

		private ICCWebhookProcessor GetWebhookProcessor(object pluginObject, ICardProcessingReadersProvider provider)
		{
			var v2Interface = CCProcessingHelper.IsV2ProcessingInterface(pluginObject);
			V2SettingsGenerator seetingsGen = new V2SettingsGenerator(provider);
			ICCWebhookProcessor processor = v2Interface.CreateProcessor<ICCWebhookProcessor>(seetingsGen.GetSettings());
			if (processor == null)
			{
				CreateAndThrowException(CCProcessingFeature.WebhookManagement);
			}
			return processor;
		}

		private void CreateAndThrowException(CCProcessingFeature feature)
		{
			string errorMessage = PXMessages.LocalizeFormatNoPrefixNLA(AR.Messages.FeatureNotSupportedByProcessing, feature);
			throw new PXException(errorMessage);
		}

		private CCProcessingCenter GetProcessingCenter(string procCenterId)
		{
			return _repository.GetProcessingCenterByID(procCenterId);
		}

		private void CheckProcessingCenter(CCProcessingCenter procCenter)
		{
			if (procCenter == null)
			{
				throw new PXArgumentException(nameof(procCenter), ErrorMessages.ArgumentNullException);
			}
			if (procCenter.IsActive == false)
			{
				throw new PXException(AR.Messages.ERR_CCProcessingIsInactive, procCenter.ProcessingCenterID);
			}
		}

		private string ShrinkMessage(string message)
		{
			const int maxMessageLength = 500;
			return message?.Length > maxMessageLength ? message.Substring(0, maxMessageLength) : message;
		}

		private void CheckPayLinkNotProcessed(CCPayLink payLink, PayLinkProcessingParams payLinkData)
		{
			if (!PayLinkHelper.PayLinkWasProcessed(payLink)
				&& PayLinkHelper.PayLinkCreated(payLink))
			{
				var docType = payLinkData.DocumentData.DocType;
				var refNbr = payLinkData.DocumentData.DocRefNbr;
				throw new PXException(Messages.DocumentHasActivePayLink, docType, refNbr);
			}
		}

		private CCPayLink InsertPayLink(CCPayLink payLink)
		{
			return _graph.Caches[typeof(CCPayLink)].Insert(payLink) as CCPayLink;
		}

		private CCPayLink UpdatePayLink(CCPayLink payLink)
		{
			return _graph.Caches[typeof(CCPayLink)].Update(payLink) as CCPayLink;
		}

		private CCPayLink GetPayLinkById(int? payLinkId)
		{
			return CCPayLink.PK.Find(_graph, payLinkId);
		}

		private void Save()
		{
			var action = _graph.Actions["Save"];
			if (action != null)
			{
				action.Press();
			}
			else
			{
				_graph.Actions.PressSave();
			}
		}

		private T SendRequestAndHandleError<T>(Func<T> func, CCPayLink payLink)
		{
			try
			{
				return func();
			}
			catch (Exception ex)
			{
				SetErrorStatus(ex, payLink);
				throw;
			}
		}
	}
}
