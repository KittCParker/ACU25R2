using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AP.PaymentProcessor.DAC;
using PX.Objects.AP.PaymentProcessor.Managers;
using PX.Objects.CS;
using PX.SM;
using System;

namespace PX.Objects.AP.PaymentProcessor.GraphExtensions
{
	public class EmployeeMaintEPPExt : PXGraphExtension<EP.EmployeeMaint>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.paymentProcessor>();
		}

		[InjectDependency]
		internal Func<string, PaymentProcessorManager> PaymentProcessorManagerProvider { get; set; } = null!;

		public SelectFrom<APPaymentProcessorUser>
			.InnerJoin<APExternalPaymentProcessor>
				.On<APExternalPaymentProcessor.externalPaymentProcessorID.IsEqual<APPaymentProcessorUser.externalPaymentProcessorID>>
			.InnerJoin<Users>
				.On<Users.pKID.IsEqual<APPaymentProcessorUser.userID>>
			.Where<APExternalPaymentProcessor.isActive.IsEqual<True>
				.And<APPaymentProcessorUser.userID.IsEqual<EP.EPEmployee.userID.FromCurrent>
				.And<APPaymentProcessorUser.status.IsEqual<UserStatus.onboarded>
				.And<Users.isApproved.IsEqual<True>
				.And<APPaymentProcessorUser.externalUserID.IsNotNull>>>>>
			.View PaymentProcessorUsers = null!;

		protected virtual void _(Events.RowUpdated<CR.Contact> e, PXRowUpdated baseHandler)
		{
			baseHandler?.Invoke(e.Cache, e.Args);

			if (e.Row is not CR.Contact contact) return;

			EP.EPEmployee employee = Base.Employee.Current;
			if (employee == null || employee.UserID == null) return;

			EPEmployeeEPPExt newdocExt = Base.Caches[typeof(EP.EPEmployee)].GetExtension<EPEmployeeEPPExt>(employee);

			if (!e.Cache.ObjectsEqual<CR.Contact.firstName, CR.Contact.lastName, CR.Contact.eMail>(e.Row, e.OldRow))
			{
				newdocExt.IsEmployeeUpdated = true;
			}
		}

		[PXOverride]
		public void Persist(Action base_Persist)
		{
			base_Persist();

			EP.EPEmployee employee = Base.Employee.Current;
			if (employee == null || employee.UserID == null) return;

			EPEmployeeEPPExt newdocExt = Base.Caches[typeof(EP.EPEmployee)].GetExtension<EPEmployeeEPPExt>(employee);

			if (newdocExt?.IsEmployeeUpdated == true)
			{
				UpdateUserInEPP(employee);
			}
		}

		protected virtual void UpdateUserInEPP(EP.EPEmployee currentUser)
		{
			Base.LongOperationManager.StartAsyncOperation(Base.UID, async cancellationToken =>
			{
				foreach (APPaymentProcessorUser ppUser in PaymentProcessorUsers.Select())
				{
					APExternalPaymentProcessor externalProcessor = APExternalPaymentProcessor.PK.Find(Base, ppUser?.ExternalPaymentProcessorID);

					if (externalProcessor == null) continue;
					PaymentProcessorManager manager = GetPaymentProcessorManager(externalProcessor.Type);

					Users user = Users.PK.Find(Base, ppUser.UserID);
					GL.DAC.Organization organization = GL.DAC.Organization.PK.Find(Base, ppUser?.OrganizationID);

					await manager.UpdateUserAsync(externalProcessor, organization, user);
				}
			});
		}

		protected virtual PaymentProcessorManager GetPaymentProcessorManager(string type)
		{
			return PaymentProcessorManagerProvider(type);
		}
	}
}
