#nullable enable
using System;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.AP.PaymentProcessor.DAC;
using PX.Objects.CA;
using PX.Objects.GL;

namespace PX.Objects.AP.PaymentProcessor.GraphExtensions
{
	public class ExternalPaymentProcessorHelper<TGraph> : PXGraphExtension<TGraph>
	where TGraph : PXGraph
	{
		public static bool IsActive()
		{
			return true;
		}

		public virtual APPaymentProcessorAccount GetExternalProcessorAccount(CashAccount? cashAccount, Branch? branch, APExternalPaymentProcessor? externalProcessor)
		{
			return SelectFrom<APPaymentProcessorAccount>
				.Where<APPaymentProcessorAccount.externalPaymentProcessorID.IsEqual<@P.AsString>
					.And<APPaymentProcessorAccount.organizationID.IsEqual<@P.AsInt>
					.And<APPaymentProcessorAccount.cashAccountID.IsEqual<@P.AsInt>>>>
				.View.Select(Base, externalProcessor?.ExternalPaymentProcessorID, branch?.OrganizationID, cashAccount?.CashAccountID);
		}

		public virtual APPaymentProcessorAccountUser GetExternalProcessorAccountUser(APExternalPaymentProcessor? externalProcessor,
			string? externalAccountID, string? externalUserID)
		{
			return SelectFrom<APPaymentProcessorAccountUser>
				.Where<APPaymentProcessorAccountUser.externalPaymentProcessorID.IsEqual<@P.AsString>
					.And<APPaymentProcessorAccountUser.externalAccountID.IsEqual<@P.AsString>
					.And<APPaymentProcessorAccountUser.externalUserID.IsEqual<@P.AsString>>>>
				.View.Select(Base, externalProcessor?.ExternalPaymentProcessorID, externalAccountID, externalUserID);
		}

		public virtual (APExternalPaymentProcessor, APPaymentProcessorOrganization) GetExternalProcessorWithOrganizationDetails(APPaymentProcessorAccount processorAccount)
		{
			var result = (PXResult<APExternalPaymentProcessor, APPaymentProcessorOrganization>)SelectFrom<APExternalPaymentProcessor>
					.InnerJoin<APPaymentProcessorOrganization>
						.On<APExternalPaymentProcessor.externalPaymentProcessorID.IsEqual<APPaymentProcessorOrganization.externalPaymentProcessorID>>
					.Where<APPaymentProcessorOrganization.externalPaymentProcessorID.IsEqual<@P.AsString>
						.And<APPaymentProcessorOrganization.organizationID.IsEqual<@P.AsInt>>>
					.View.Select(Base, processorAccount.ExternalPaymentProcessorID, processorAccount.OrganizationID);

			return ((APExternalPaymentProcessor)result, (APPaymentProcessorOrganization)result);
		}

		public virtual (APExternalPaymentProcessor, APPaymentProcessorOrganization) GetExternalProcessorWithOrganization(string externalProcessorId, int organizationId)
		{
			PXResult<APExternalPaymentProcessor, APPaymentProcessorOrganization> result
				= (PXResult<APExternalPaymentProcessor, APPaymentProcessorOrganization>)SelectFrom<APExternalPaymentProcessor>
					.InnerJoin<APPaymentProcessorOrganization>
						.On<APExternalPaymentProcessor.externalPaymentProcessorID.IsEqual<APPaymentProcessorOrganization.externalPaymentProcessorID>>
					.Where<APPaymentProcessorOrganization.externalPaymentProcessorID.IsEqual<@P.AsString>
						.And<APPaymentProcessorOrganization.organizationID.IsEqual<@P.AsInt>>>
					.View.Select(Base, externalProcessorId, organizationId);

			return ((APExternalPaymentProcessor)result, (APPaymentProcessorOrganization)result);
		}
	}
}
