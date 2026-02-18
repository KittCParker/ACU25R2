using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Core.Logging;
using PX.Data;
using PX.Objects.AR;
using System;
using System.Threading.Tasks;

namespace PX.Commerce.Objects
{
	/// <summary>
	/// Base class for payments processors.
	/// </summary>
	/// <typeparam name="TGraph">The type of the processor used during the synchronization of <typeparamref name="TPrimaryMapped"/>.</typeparam>
	/// <typeparam name="TEntityBucket">The type of the entity bucket used during the synchronization of <typeparamref name="TPrimaryMapped"/>.</typeparam>
	/// <typeparam name="TPrimaryMapped">The type of mapped entity being synchronized.</typeparam>
	public abstract class PaymentProcessorBase<TGraph, TEntityBucket, TPrimaryMapped> : BCProcessorSingleBase<TGraph, TEntityBucket, TPrimaryMapped>
		where TGraph : PXGraph
		where TEntityBucket : class, IEntityBucket, new()
		where TPrimaryMapped : class, IMappedEntity, new()
	{
		#region Common
		/// <summary>
		/// Voids the <paramref name="payment"/> if there is a <see cref="Payment.ProcessingCenterID"/>. Otherwise creates a new <see cref="VoidCardPayment"/>.
		/// </summary>
		/// <param name="mappedEntityLocal"></param>
		/// <param name="payment"></param>
		/// <param name="transactionNumber"></param>
		/// <returns>Updated payment.</returns>
		public virtual Payment VoidTransaction(IMappedEntityLocal<Payment> mappedEntityLocal, Payment payment, string transactionNumber)
		{
			Payment impl = string.IsNullOrEmpty(payment.ProcessingCenterID?.Value)
				? cbapi.InvokeWithReturn<Payment, VoidPayment>(null, payment.Id)
				: cbapi.InvokeWithReturn<Payment, VoidCardPayment>(null, payment.Id, action: new VoidCardPayment()
					{
						TranType = CCTranTypeCode.VoidTran.ValueField(),
						TranNbr = transactionNumber.ValueField()
					});

			mappedEntityLocal.AddLocal(null, mappedEntityLocal.LocalID, impl.SyncTime);

			return impl;
		}

		/// <summary>
		/// Performs capture as <see cref="CardOperation"/> for the given <paramref name="payment"/>.
		/// </summary>
		/// <param name="mappedEntityLocal"></param>
		/// <param name="payment"></param>
		/// <param name="transactionNumber"></param>
		/// <param name="amount"></param>
		/// <returns>Updated payment.</returns>
		public virtual Payment CapturePayment(IMappedEntityLocal<Payment> mappedEntityLocal, Payment payment, string transactionNumber, decimal amount)
		{
			payment = cbapi.InvokeWithReturn<Payment, CardOperation>(null, payment.Id, action: new CardOperation()
			{
				TranType = CCTranTypeCode.PriorAuthorizedCapture.ValueField(),
				Amount = amount.ValueField(),
				TranNbr = transactionNumber.ValueField(),
			});
			mappedEntityLocal.AddLocal(payment, mappedEntityLocal.LocalID, payment.SyncTime);

			return payment;
		}

		/// <summary>
		/// Creates or updates payment.
		/// </summary>
		/// <param name="mappedEntityLocal"></param>
		/// <param name="payment"></param>
		/// <returns>Updated Payment.</returns>
		public virtual Payment UpsertPayment(IMappedEntityLocal<Payment> mappedEntityLocal, Payment payment)
		{
			Payment responsePayment = cbapi.Put<Payment>(payment, mappedEntityLocal.LocalID);
			mappedEntityLocal.AddLocal(responsePayment, responsePayment?.SyncID, responsePayment?.SyncTime);
			return responsePayment;
		}

		/// <summary>
		/// Evaluates if <see cref="Payment.NeedRelease"/> in <paramref name="mappedEntityLocal"/> is true and <paramref name="payment"/> status is <see cref="PX.Objects.AR.Messages.Balanced"/>.
		/// If the evaluation is positive then releases <paramref name="payment"/>.
		/// </summary>
		/// <param name="mappedEntityLocal"></param>
		/// <param name="needRelease"></param>
		/// <param name="payment"></param>
		/// <remarks>This method uses its own transaction.</remarks>
		/// <returns>The updated payment or the provided payment</returns>
		public virtual async Task<Payment> ReleasePayment(IMappedEntityLocal<Payment> mappedEntityLocal, Payment payment, bool needRelease)
		{
			if (needRelease == false || payment?.Status?.Value != PX.Objects.AR.Messages.Balanced)
				return await Task.FromResult(payment);

			Payment responsePayment = payment;
			try
			{
				cbapi.Invoke<Payment, ReleasePayment>(null, payment.NoteID.Value);
				if (responsePayment != null)
				{
					//It is not allowed to change localID from obj and we have to update the sync time when we release voided payment.
					Guid? localID = (payment.Type?.Value == PX.Objects.AR.Messages.VoidPayment) ? mappedEntityLocal.LocalID : responsePayment.SyncID;
					mappedEntityLocal.AddLocal(null, localID, responsePayment.SyncTime);
				}
			}
			catch (Exception ex) { Logger.LogCommerceError(BCLogScopeFactory.ForMappedEntity(Operation, mappedEntityLocal), ex); }

			return await Task.FromResult(responsePayment);
		}
		#endregion
	}
}
