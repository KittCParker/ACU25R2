using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Commerce.Shopify.API.GraphQL;
using PX.Data;

namespace PX.Commerce.Shopify
{
	/// <summary>
	/// A container for objects necessary to synchronize Shopify location between local and external systems.
	/// </summary>
	public class SPLocationEntityBucket : EntityBucketBase, IEntityBucket
	{
		/// <inheritdoc/>
		public IMappedEntity Primary => Address;

		/// <inheritdoc/>
		public IMappedEntity[] Entities => [Address];

		public MappedLocation Address;
		public MappedCustomer Customer;
	}

	/// <summary>
	/// Represents a restrictor for Shopify location synchronization, determining whether a synchronized object is eligible for synchronization.
	/// </summary>
	public class SPLocationRestrictor : BCBaseRestrictor, IRestrictor
	{
		/// <inheritdoc/>
		public virtual FilterResult RestrictExport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			return base.Restrict(mapped, delegate (MappedLocation obj)
			{
				var result = PXSelectJoin<BCSyncStatus,
					InnerJoin<PX.Objects.AR.Customer, On<BCSyncStatus.localID, Equal<PX.Objects.AR.Customer.noteID>>>,
					Where<PX.Objects.AR.Customer.acctCD, Equal<Required<PX.Objects.AR.Customer.acctCD>>,
						And<BCSyncStatus.connectorType, Equal<Required<BCSyncStatus.connectorType>>,
						And<BCSyncStatus.bindingID, Equal<Required<BCSyncStatus.bindingID>>,
						And<BCSyncStatus.entityType, Equal<Required<BCSyncStatus.entityType>>>>>>>
					.Select((PXGraph)processor, obj.Local?.Customer?.Value?.Trim(), processor.Operation.ConnectorType, processor.Operation.Binding, BCEntitiesAttribute.Customer)
					.FirstOrDefault();
				var customerStatus = result?.GetItem<BCSyncStatus>();
				var customer = result?.GetItem<PX.Objects.AR.Customer>();

				if (customer?.GetExtension<CustomerExt>().IsGuestCustomer == true)
				{
					return new FilterResult(FilterStatus.Invalid,
						PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogLocationSkippedGuest, obj.Local?.LocationID?.Value ?? obj.Local?.SyncID.ToString(), obj.Local?.Customer?.Value));
				}
				if (customerStatus?.ExternID == null)
				{
					return new FilterResult(FilterStatus.Invalid,
						PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogLocationSkippedCustomerNotSynced, obj.Local?.LocationID?.Value ?? obj.Local?.SyncID.ToString(), obj.Local?.Customer?.Value));
				}

				return null;
			});
		}

		/// <inheritdoc/>
		public virtual FilterResult RestrictImport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			#region Locations
			return base.Restrict(mapped, delegate (MappedLocation obj)
			{
				#region Locations
				return base.Restrict<MappedLocation>(mapped, delegate (MappedLocation obj)
				{
					if (processor.SelectStatus(BCEntitiesAttribute.Customer, obj.Extern?.CustomerId?.ToString()) == null)
					{
						//Skip if customer not synced
						return new FilterResult(FilterStatus.Invalid,
							PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogLocationSkippedCustomerNotSynced, obj.Extern.GetNumericId(), obj.Extern?.CustomerId?.ToString()));
					}

					return null;
				});
				#endregion
			});
			#endregion
		}
	}

	/// <summary>
	/// Processes location in the Shopify connector.
	/// </summary>
	[BCProcessor(typeof(SPConnector), BCEntitiesAttribute.Address, BCCaptions.Address, 20,
		ParentEntity = BCEntitiesAttribute.Customer,
		IsInternal = false,
		Direction = SyncDirection.Bidirect,
		PrimaryDirection = SyncDirection.Bidirect,
		PrimarySystem = PrimarySystem.Extern,
		PrimaryGraph = typeof(PX.Objects.AR.CustomerLocationMaint),
		ExternTypes = [typeof(MailingAddress)],
		LocalTypes = [typeof(CustomerLocation)],
		AcumaticaPrimaryType = typeof(PX.Objects.CR.Location),
		URL = "customers/{0}",
		Requires = [BCEntitiesAttribute.Customer]
	)]
	public class SPLocationProcessor : SPLocationBaseProcessor<SPLocationProcessor, SPLocationEntityBucket, MappedLocation>
	{
		#region Constructor
		/// <inheritdoc/>
		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation, cancellationToken);
		}
		#endregion

		/// <inheritdoc/>
		public override async Task<MappedLocation> PullEntity(string externID, string externalInfo, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		/// <inheritdoc/>
		public override async Task<MappedLocation> PullEntity(Guid? localID, Dictionary<string, object> externalInfo, CancellationToken cancellationToken = default)
		{
			throw new NotImplementedException();
		}

		#region Import

		/// <inheritdoc/>
		public override async Task FetchBucketsForImport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
		}

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForImport(SPLocationEntityBucket bucket, BCSyncStatus syncstatus, CancellationToken cancellationToken = default)
		{
			CustomerDataGQL customerData = await CustomerGQLDataProvider.GetCustomerByIDAsync(syncstatus.ExternID.KeySplit(0), graphQLQueryOptions: GetCustomerQueryOptionsForImport());
			if (customerData == null) return EntityStatus.None;

			string customerId = customerData.GetNumericId();
			MappedCustomer customerObj = bucket.Customer = bucket.Customer.Set(customerData, customerId, customerData.Email, customerData.DateModifiedAt.ToDate(false));
			EntityStatus customerStatus = EnsureStatus(customerObj, SyncDirection.Import);

			MailingAddress mailingAddress = null;
			mailingAddress = customerData.Addresses.FirstOrDefault(x => x.GetNumericId() == syncstatus.ExternID.KeySplit(1));
			if (mailingAddress == null) return EntityStatus.None;

			mailingAddress.CustomerId = customerId;
			MappedLocation addressObj = bucket.Address = bucket.Address.Set(mailingAddress, GetHelper<SPHelper>().ConstructKey(customerData.GetNumericId(), mailingAddress.GetNumericId()), customerData.Email, mailingAddress.CalculateHash());
			EntityStatus status = EnsureStatus(addressObj, SyncDirection.Import);

			return status;
		}

		/// <inheritdoc/>
		public override async Task MapBucketImport(SPLocationEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			MappedLocation addressObj = bucket.Address;
			MappedCustomer customerObj = bucket.Customer;

			//Existing
			PX.Objects.AR.Customer customer = PXSelect<PX.Objects.AR.Customer,
				Where<PX.Objects.AR.Customer.noteID, Equal<Required<PX.Objects.AR.Customer.noteID>>>>.Select(this, customerObj.LocalID);
			if (customer == null) throw new PXException(BCMessages.NoCustomerForAddress, addressObj.ExternID);

			addressObj.Local = MapLocationImport(addressObj.Extern, customerObj);
			addressObj.Local.Customer = customer.AcctCD?.Trim().ValueField();
			addressObj.Local.Active = true.ValueField();
		}

		/// <inheritdoc/>
		public override async Task SaveBucketImport(SPLocationEntityBucket bucket, IMappedEntity existing, String operation, CancellationToken cancellationToken = default)
		{
			MappedLocation obj = bucket.Address;

			if (existing?.Local != null) obj.Local.Customer = ((CustomerLocation)existing.Local).Customer.Value.SearchField();
			if (existing?.Local != null) obj.Local.LocationID = ((CustomerLocation)existing.Local).LocationID.Value.SearchField();


			if (obj.LocalID == null)
			{
				PX.Objects.CR.Location location = PXSelectJoin<PX.Objects.CR.Location,
				InnerJoin<PX.Objects.CR.BAccount, On<PX.Objects.CR.Location.locationID, Equal<PX.Objects.CR.BAccount.defLocationID>>>,
				Where<PX.Objects.CR.BAccount.noteID, Equal<Required<PX.Objects.CR.BAccount.noteID>>>>.Select(this, bucket.Customer.LocalID);

				if (location != null && obj.Extern.Default == true)
				{
					obj.LocalID = location.NoteID; //if location already created
				}
				if (obj.LocalID == null)
				{
					obj.Local.ShipVia = location?.CCarrierID.ValueField();
				}
			}
			CustomerLocation addressImpl = cbapi.Put<CustomerLocation>(obj.Local, obj.LocalID);

			obj.AddLocal(addressImpl, addressImpl.SyncID, addressImpl.SyncTime);
			UpdateStatus(obj, operation);
		}
		#endregion

		#region Export
		/// <inheritdoc/>
		public override async Task FetchBucketsForExport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
		}

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForExport(SPLocationEntityBucket bucket, BCSyncStatus syncstatus, CancellationToken cancellationToken = default)
		{
			CustomerLocation addressImpl = cbapi.GetByID<CustomerLocation>(syncstatus.LocalID, GetCustomFieldsForExport());
			if (addressImpl == null) return EntityStatus.None;

			//Address
			MappedLocation addressObj = bucket.Address = bucket.Address.Set(addressImpl, addressImpl.SyncID, addressImpl.SyncTime);
			EntityStatus status = EnsureStatus(bucket.Address, SyncDirection.Export);

			//Customer
			PXResult<BCSyncStatus, PX.Objects.AR.Customer, PX.Objects.CR.Contact> customerResult = PXSelectJoin<BCSyncStatus,
				InnerJoin<PX.Objects.AR.Customer, On<BCSyncStatus.localID, Equal<PX.Objects.AR.Customer.noteID>>,
				LeftJoin<PX.Objects.CR.Contact, On<PX.Objects.AR.Customer.FK.PrimaryContact>>>,
				Where<PX.Objects.AR.Customer.acctCD, Equal<Required<PX.Objects.AR.Customer.acctCD>>,
					And<BCSyncStatus.connectorType, Equal<Required<BCSyncStatus.connectorType>>,
					And<BCSyncStatus.bindingID, Equal<Required<BCSyncStatus.bindingID>>,
					And<BCSyncStatus.entityType, Equal<Required<BCSyncStatus.entityType>>>>>>>
				.Select(this, addressObj.Local.Customer?.Value?.Trim(), syncstatus.ConnectorType, syncstatus.BindingID, BCEntitiesAttribute.Customer)
				.Cast<PXResult<BCSyncStatus, PX.Objects.AR.Customer, PX.Objects.CR.Contact>>().FirstOrDefault();
			BCSyncStatus customerStatus = customerResult?.GetItem<BCSyncStatus>();
			PX.Objects.AR.Customer customer = customerResult?.GetItem<PX.Objects.AR.Customer>();
			PX.Objects.CR.Contact contact = customerResult?.GetItem<PX.Objects.CR.Contact>();
			if (customerStatus == null) throw new PXException(BCMessages.CustomerNotSyncronized, addressImpl.Customer?.Value);

			MappedCustomer customerObj = bucket.Customer = bucket.Customer.Set(
			new Customer()
			{
				PrimaryContactID = customer?.PrimaryContactID?.ValueField(),
				PrimaryContact = new()
				{
					FirstName = contact.FirstName.ValueField(),
					LastName = contact.LastName.ValueField()
				}
			}, customerStatus.LocalID, customerStatus.LocalTS);

			customerObj.AddExtern(null, customerStatus.ExternID, null, customerStatus.ExternTS);
			addressObj.ParentID = customerStatus.SyncID;
			return status;
		}

		/// <inheritdoc/>
		public override async Task MapBucketExport(SPLocationEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			MappedLocation addressObj = bucket.Address;
			MappedCustomer customerObj = bucket.Customer;
			if (customerObj == null || customerObj.ExternID == null) throw new PXException(BCMessages.CustomerNotSyncronized, addressObj.Local.Customer.Value);
			addressObj.Extern = MapLocationExport(addressObj, customerObj);
			if (addressObj.ExternID == null)
				customerObj.Extern.Addresses.Add(addressObj.Extern);
			else
			{
				var existingAddress = customerObj.Extern.Addresses.FirstOrDefault(x => x.GetNumericId() == addressObj.ExternID?.KeySplit(1));
				int index = customerObj.Extern.Addresses.IndexOf(existingAddress);
				addressObj.Extern.Id = existingAddress.Id;
				customerObj.Extern.Addresses[index] = addressObj.Extern;
			}
		}

		/// <inheritdoc/>
		public override async Task SaveBucketExport(SPLocationEntityBucket bucket, IMappedEntity existing, String operation, CancellationToken cancellationToken = default)
		{
			MappedLocation obj = bucket.Address;

			CustomerDataGQL customerDataGQL;
			customerDataGQL = await CustomerGQLDataProvider.UpdateCustomerAsync(bucket.Customer.Extern, cancellationToken);

			if (obj.Local.Active?.Value == false)
			{
				obj.Local.Active = true.ValueField();
				CustomerLocation addressImpl = cbapi.Put(obj.Local, obj.LocalID);
			}

			foreach (MailingAddress addressData in customerDataGQL.Addresses)
			{
				string addressId = addressData.GetNumericId();
				bool extRefNbrMatched = string.Equals(addressId, APIHelper.ReferenceParse(obj.Local.ExtRefNbr.Value, GetBinding().BindingName), StringComparison.OrdinalIgnoreCase);
				if (extRefNbrMatched || CompareLocation(obj.Local, addressData, bucket.Customer.Local))
				{
					if (obj.Extern.Default == true)
						customerDataGQL = await CustomerGQLDataProvider.UpdateCustomerDefaultAddressAsync(customerDataGQL.Id, addressData.Id, cancellationToken);

					obj.AddExtern(addressData, new object[] { customerDataGQL.GetNumericId(), addressId }.KeyCombine(), bucket.Customer.Extern.Email, addressData.CalculateHash());
					UpdateStatus(obj, operation);
					break;
				}
			}
		}
		#endregion
	}
}
