using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AP.PaymentProcessor.DAC;
using PX.Objects.AP.PaymentProcessor.Managers;
using PX.Objects.CS;
using PX.Objects.GL.DAC;
using PX.SM;
using System;

namespace PX.Objects.AP.PaymentProcessor.GraphExtensions
{
	public class AccessUsersEPPExt : PXGraphExtension<AccessUsers>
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
			.Where<APExternalPaymentProcessor.isActive.IsEqual<True>
				.And<APPaymentProcessorUser.userID.IsEqual<Users.pKID.FromCurrent>
				.And<APPaymentProcessorUser.status.IsEqual<UserStatus.onboarded>
				.And<APPaymentProcessorUser.externalUserID.IsNotNull>>>>
			.View PaymentProcessorUsers = null!;


		#region Events
		protected virtual void _(Events.RowUpdated<Users> e, PXRowUpdated baseHandler)
		{
			baseHandler?.Invoke(e.Cache, e.Args);

			if (e.Row is not Users user) return;
			UsersEPPExt newdocExt = Base.Caches[typeof(Users)].GetExtension<UsersEPPExt>(user);

			if (!e.Cache.ObjectsEqual<Users.firstName, Users.lastName, Users.email>(e.Row, e.OldRow))
			{
				if (user.IsApproved == true)
				{
					newdocExt.IsUserUpdated = true;
				}
			}

			if (!e.Cache.ObjectsEqual<Users.isApproved>(e.Row, e.OldRow))
			{
				if (user.IsApproved == false)
				{
					newdocExt.IsUserDisable = true;
				}
			}
		}

		#endregion

		/// Overrides <seealso cref="AccessUsers.Persist"/>
		[PXOverride]
		public void Persist(Action base_Persist)
		{
			base_Persist();

			Users currentUser = Base.UserListCurrent.Current;
			if (currentUser == null) return;

			UsersEPPExt newdocExt = Base.Caches[typeof(Users)].GetExtension<UsersEPPExt>(currentUser);

			if (newdocExt?.IsUserDisable == true)
			{
				ArchiveUserInEPP(currentUser);
			}
			else if (newdocExt?.IsUserUpdated == true)
			{
				UpdateUserInEPP(currentUser);
			}
		}

		#region Methods
		protected virtual void ArchiveUserInEPP(Users currentUser)
		{
			Base.LongOperationManager.StartAsyncOperation(Base.UID, async cancellationToken =>
			{
				foreach (APPaymentProcessorUser ppUser in PaymentProcessorUsers.Select())
				{
					APExternalPaymentProcessor externalProcessor = APExternalPaymentProcessor.PK.Find(Base, ppUser?.ExternalPaymentProcessorID);

					if (externalProcessor == null) continue;
					PaymentProcessorManager manager = GetPaymentProcessorManager(externalProcessor.Type);

					OrganizationUserData organizationUserData = new()
					{
						OrganizationId = ppUser.OrganizationID,
						UserId = ppUser.UserID
					};

					await manager.ArchiveUserAsync(externalProcessor, organizationUserData);
				}
			});
		}

		protected virtual void UpdateUserInEPP(Users currentUser)
		{
			Base.LongOperationManager.StartAsyncOperation(Base.UID,async cancellationToken =>
			{
				foreach (APPaymentProcessorUser ppUser in PaymentProcessorUsers.Select())
				{
					APExternalPaymentProcessor externalProcessor = APExternalPaymentProcessor.PK.Find(Base, ppUser?.ExternalPaymentProcessorID);

					if (externalProcessor == null) continue;
					PaymentProcessorManager manager = GetPaymentProcessorManager(externalProcessor.Type);

					Users user = Users.PK.Find(Base, ppUser.UserID);
					Organization organization = Organization.PK.Find(Base, ppUser?.OrganizationID);

					await manager.UpdateUserAsync(externalProcessor, organization, user);
				}
			});
		}

		protected virtual PaymentProcessorManager GetPaymentProcessorManager(string type)
		{
			return PaymentProcessorManagerProvider(type);
		}
		#endregion
	}
}
