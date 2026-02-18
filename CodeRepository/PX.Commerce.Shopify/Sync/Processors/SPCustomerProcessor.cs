using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Commerce.Shopify.API;
using PX.Commerce.Shopify.API.GraphQL;
using PX.Common;
using PX.Data;
using PX.Objects.CR;
using PX.Api.ContractBased.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using System.Threading.Tasks;
using System.Threading;
using Location = PX.Objects.CR.Standalone.Location;
using PX.Commerce.Core.Logging;
using AutoMapper;

namespace PX.Commerce.Shopify
{
	/// <summary>
	/// A container for objects necessary to synchronize Shopify customer between local and external systems.
	/// </summary>
	public class SPCustomerEntityBucket : EntityBucketBase, IEntityBucket
	{
		/// <inheritdoc/>
		public IMappedEntity Primary { get => Customer; }

		/// <inheritdoc/>
		public IMappedEntity[] Entities => [Customer];
		public CustomerLocation ConnectorGeneratedAddress;
		public MappedCustomer Customer;

		/// <summary>
		/// Represents a list of mappedLocations for a customer.
		/// </summary>
		public List<MappedLocation> MappedLocations;

		/// <summary>
		/// Represents the primary mapped mailing address for a customer.
		/// </summary>
		public MappedLocation MappedLocation;

	}

	/// <summary>
	/// Represents a restrictor for Shopify customer synchronization, determining whether a synchronized object is eligible for synchronization.
	/// </summary>
	public class SPCustomerRestrictor : BCBaseRestrictor, IRestrictor
	{
		/// <inheritdoc/>
		public virtual FilterResult RestrictExport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			return base.Restrict(mapped, delegate (MappedCustomer obj)
			{
				BCBindingExt bindingExt = processor.GetBindingExt<BCBindingExt>();

				var customer = obj.Local;

				//Confirm it is not a guest customer
				if (customer != null && (customer.IsGuestCustomer?.Value == true || bindingExt.GuestCustomerID == customer.BAccountID?.Value))
				{
					return new FilterResult(FilterStatus.Invalid,
							PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.LogCustomerSkippedGuest, customer.CustomerID?.Value ?? obj.Local.SyncID.ToString()));
				}

				//Ignore organization customer category,
				if (customer != null && BCCustomerCategoryAttribute.IsOrganization(customer.CustomerCategory?.Value))
				{
					return new FilterResult(FilterStatus.Ignore);
				}

				return null;
			});
		}

		/// <inheritdoc/>
		public virtual FilterResult RestrictImport(IProcessor processor, IMappedEntity mapped, FilterMode mode)
		{
			return base.Restrict(mapped, delegate (MappedCustomer obj)
			{
				CustomerDataGQL data = obj.Extern;
				if (data != null && string.IsNullOrEmpty(data.FirstName) && string.IsNullOrEmpty(data.LastName))
				{
					return new FilterResult(FilterStatus.Ignore,
						PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.CustomerNameIsEmpty, data.Id));
				}

				BCBindingShopify shopifyBinding = processor.GetBindingExt<BCBindingShopify>();
				Customer existingCustomer = obj.Local;

				if (shopifyBinding.ImportCompanyContactsAsCustomers == true
					|| existingCustomer is not null
					|| processor is not SPCustomerProcessor customerProcessor
					|| customerProcessor.Operation.Nested)
					return null;

				if(data.CompanyContacts?.FirstOrDefault() is CompanyContactProfile companyContactProfile)
				{
					return new FilterResult(FilterStatus.Filtered,
						PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.CustomerIsACompanyContact, data.DisplayName, data.GetNumericId(), companyContactProfile.Company?.Name));
				}

				return null;
			});
		}
	}

	[BCProcessor(typeof(SPConnector), BCEntitiesAttribute.Customer, BCCaptions.Customer, 10,
		IsInternal = false,
		Direction = SyncDirection.Bidirect,
		PrimaryDirection = SyncDirection.Import,
		PrimarySystem = PrimarySystem.Extern,
		PrimaryGraph = typeof(PX.Objects.AR.CustomerMaint),
		ExternTypes = [typeof(CustomerDataGQL)],
		LocalTypes = [typeof(Customer)],
		AcumaticaPrimaryType = typeof(PX.Objects.AR.Customer),
		AcumaticaPrimarySelect = typeof(PX.Objects.AR.Customer.acctCD),
		URL = "customers/{0}"
	)]
	[BCProcessorRealtime(PushSupported = true, HookSupported = true, Hidden = true,
		PushSources = ["BC-PUSH-Customers", "BC-PUSH-Locations"], PushDestination = BCConstants.PushNotificationDestination,
		WebHookType = typeof(WebHookMessage),
		WebHooks =
		[
			WebhooksTopics.CustomersCreate,
			WebhooksTopics.CustomersUpdate,
			WebhooksTopics.CustomersDelete,
			WebhooksTopics.CustomersDisable,
			WebhooksTopics.CustomersEnable,
		])]
	[BCProcessorExternCustomField(BCConstants.ShopifyMetaFields, ShopifyCaptions.Metafields, nameof(CustomerDataGQL.Metafields), typeof(CustomerDataGQL))]
	public class SPCustomerProcessor : SPLocationBaseProcessor<SPCustomerProcessor, SPCustomerEntityBucket, MappedCustomer>
	{
		bool isLocationActive;
		/// <summary>
		/// Provider for metafields
		/// </summary>
		protected IMetafieldsGQLDataProvider MetafieldDataGQLProvider;

		/// <summary>
		/// Provider for metifield service
		/// </summary>
		protected ISPMetafieldsMappingService MetafieldsMappingService;

		/// <summary>
		/// Factory for creating instances of <see cref="IMetafieldsGQLDataProvider"/>.
		/// </summary>
		[InjectDependency]
		public Func<IGraphQLAPIClient, IMapper, IMetafieldsGQLDataProvider> MetafieldGrahQLDataProviderFactory { get; set; }

		/// <summary>
		/// Factory for creating instances of <see cref="ISPMetafieldsMappingService"/>.
		/// </summary>
		[InjectDependency]
		public Func<IMetafieldsGQLDataProvider, ISPMetafieldsMappingService> MetafieldsMappingServiceFactory { get; set; }

		#region Initialization
		/// <inheritdoc/>
		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation, cancellationToken);
			isLocationActive = GetEntity(BCEntitiesAttribute.Address)?.IsActive ?? false;
			if (isLocationActive)
			{
				LocationProcessor = PXGraph.CreateInstance<SPLocationProcessor>();
				await LocationProcessor.Initialise(iconnector, operation.Clone().With(_ => { _.EntityType = BCEntitiesAttribute.Address; return _; }));
			}

			var graphQLClient = ShopifyGraphQLClientFactory.GetClient(GetBindingExt<BCBindingShopify>());
			MetafieldDataGQLProvider = MetafieldGrahQLDataProviderFactory(graphQLClient, this.Mapper);
			MetafieldsMappingService = MetafieldsMappingServiceFactory(MetafieldDataGQLProvider);
		}
		#endregion

		#region Common

		/// <inheritdoc/>
		public override List<(string fieldName, string fieldValue)> GetExternCustomFieldList(BCEntity entity, ExternCustomFieldInfo customFieldInfo)
		{
			List<(string fieldName, string fieldValue)> fieldsList = new List<(string fieldName, string fieldValue)>() { (BCConstants.MetafieldFormat, BCConstants.MetafieldFormat) };
			return fieldsList;
		}

		/// <inheritdoc/>
		public override void ValidateExternCustomField(BCEntity entity, ExternCustomFieldInfo customFieldInfo, string sourceObject, string sourceField, string targetObject, string targetField, EntityOperationType direction)
		{
			//Skip formula expression
			if (direction == EntityOperationType.ImportMapping && sourceField.StartsWith("="))
				return;
			//Validate the field format
			var fieldStrGroup = direction == EntityOperationType.ImportMapping ? sourceField.Split('.') : targetField.Split('.');
			if (fieldStrGroup.Length == 2)
			{
				var keyFieldName = fieldStrGroup[0].Replace("[", "").Replace("]", "").Replace(" ", "");
				if (!string.IsNullOrWhiteSpace(keyFieldName) && string.Equals(keyFieldName, BCConstants.MetafieldFormat, StringComparison.OrdinalIgnoreCase) == false)
					return;
			}
			throw new PXException(BCMessages.InvalidFilter, direction == EntityOperationType.ImportMapping ? "Source" : "Target", BCConstants.MetafieldFormat);
		}

		/// <inheritdoc/>
		public override object GetExternCustomFieldValue(SPCustomerEntityBucket entity, ExternCustomFieldInfo customFieldInfo, object sourceData, string sourceObject, string sourceField, out string displayName)
		{
			var sourceinfo = sourceField.Split('.');
			var metafields = GetPropertyValue(sourceData, sourceObject.Replace(" -> ", "."), out displayName);
			if (metafields != null && (metafields.GetType().IsGenericType && (metafields.GetType().GetGenericTypeDefinition() == typeof(List<>) || metafields.GetType().GetGenericTypeDefinition() == typeof(IList<>))))
			{
				var metafieldsList = (System.Collections.IList)metafields;
				if (sourceinfo.Length == 2)
				{
					var nameSpaceField = sourceinfo[0].Replace("[", "").Replace("]", "")?.Trim();
					var keyField = sourceinfo[1].Replace("[", "").Replace("]", "")?.Trim();
					foreach (object metaItem in metafieldsList)
					{
						if (metaItem is MetafieldGQL)
						{
							var metaField = metaItem as MetafieldGQL;
							if (metaField != null && string.Equals(metaField.Namespace, nameSpaceField, StringComparison.OrdinalIgnoreCase) && string.Equals(metaField.Key, keyField, StringComparison.OrdinalIgnoreCase))
							{
								return metaField.Value;
							}
						}
					}

				}
			}

			return null;
		}

		/// <inheritdoc/>
		public override void SetExternCustomFieldValue(SPCustomerEntityBucket entity, ExternCustomFieldInfo customFieldInfo, object targetData, string targetObject, string targetField, string sourceObject, object value, IMappedEntity existing)
		{
			if (value != PXCache.NotSetValue && value != null)
			{
				var targetinfo = targetField?.Split('.');
				if (targetinfo.Length == 2)
				{
					var nameSpaceField = targetinfo[0].Replace("[", "").Replace("]", "")?.Trim();
					var keyField = targetinfo[1].Replace("[", "").Replace("]", "")?.Trim();
					CustomerDataGQL data = (CustomerDataGQL)entity.Primary.Extern;
					CustomerDataGQL existingCustomer = existing?.Extern as CustomerDataGQL;
					var metaFieldList = data.Metafields;

					var entityType = ShopifyGraphQLConstants.OWNERTYPE_CUSTOMER;

					//Correct the metafield name - metafield names are case sensitive. But if we submit the same metafield name with different case, Shopify will raise an error
					//thus, we must check whethe the metafield exists or not and correct the name if needed
					var correctedName = MetafieldsMappingService.CorrectMetafieldName(entityType, nameSpaceField, keyField, existingCustomer?.Metafields);
					nameSpaceField = correctedName.Item1;
					keyField = correctedName.Item2;

					var metafieldValue = MetafieldsMappingService.GetFormattedMetafieldValue(entityType, nameSpaceField, keyField, Convert.ToString(value));

					var newMetaField = new MetafieldGQL()
					{
						Namespace = nameSpaceField,
						Key = keyField,
						Value = metafieldValue.Value,
						Type = metafieldValue.GetShopifyType()
					};
					if (existingCustomer != null && existingCustomer.Metafields?.Count > 0)
					{
						var existedMetaField = existingCustomer.Metafields.FirstOrDefault(x => string.Equals(x.Namespace, nameSpaceField, StringComparison.OrdinalIgnoreCase) && string.Equals(x.Key, keyField, StringComparison.OrdinalIgnoreCase));
						newMetaField.Id = existedMetaField?.Id;
					}
					var matchedData = metaFieldList.FirstOrDefault(x => string.Equals(x.Namespace, nameSpaceField, StringComparison.OrdinalIgnoreCase) && string.Equals(x.Key, keyField, StringComparison.OrdinalIgnoreCase));
					if (matchedData != null)
					{
						matchedData = newMetaField;
					}
					else
						metaFieldList.Add(newMetaField);

					data.Metafields = metaFieldList; // to call setter
				}

			}
		}

		/// <inheritdoc/>
		public override async Task<MappedCustomer> PullEntity(Guid? localID, Dictionary<string, object> externalInfo, CancellationToken cancellationToken = default)
		{
			Customer impl = cbapi.GetByID(localID,
				new Customer()
				{
					ReturnBehavior = ReturnBehavior.OnlySpecified,
					Attributes = new List<AttributeValue>() { new AttributeValue() },
					BillingContact = new Core.API.Contact(),
					CreditVerificationRules = new CreditVerificationRules(),
					MainContact = new Core.API.Contact(),
					PrimaryContact = new Core.API.Contact(),
					ShippingContact = new Core.API.Contact()
				});

			if (impl == null || !BCCustomerCategoryAttribute.IsIndividual(impl.CustomerCategory?.Value)) return null;
			MappedCustomer obj = new MappedCustomer(impl, impl.SyncID, impl.SyncTime);

			return obj;
		}

		/// <inheritdoc/>
		public override async Task<MappedCustomer> PullEntity(String externID, String externalInfo, CancellationToken cancellationToken = default)
		{
			CustomerDataGQL data = await CustomerGQLDataProvider.GetCustomerByIDAsync(externID, graphQLQueryOptions: GetCustomerQueryOptionsForImport());
			if (data == null) return null;

			MappedCustomer obj = new MappedCustomer(data, data.GetNumericId(), data.Email, data.DateModifiedAt.ToDate(false));
			return obj;
		}

		/// <inheritdoc/>
		public override async Task<PullSimilarResult<MappedCustomer>> PullSimilar(IExternEntity entity, CancellationToken cancellationToken = default)
		{
			CustomerDataGQL externCustomer = (CustomerDataGQL)entity;
			bool fetchByEmail = string.IsNullOrEmpty(externCustomer?.Email) == false;
			string uniqueField = fetchByEmail ? externCustomer?.Email : externCustomer?.Phone;
			List<MappedCustomer> result = new List<MappedCustomer>();

			PXResultset<PX.Objects.AR.Customer> listOfCustomers = fetchByEmail
								? GetHelper<SPHelper>().CustomerByEmail.Select(uniqueField)
								: string.IsNullOrWhiteSpace(externCustomer?.Phone) == false
									? GetHelper<SPHelper>().CustomerByPhone.Select(uniqueField, uniqueField)
									: new PXResultset<PX.Objects.AR.Customer>();


			foreach (PX.Objects.AR.Customer localCustomer in listOfCustomers)
			{
				if (BCCustomerCategoryAttribute.IsIndividual(localCustomer.GetExtension<CustomerExt>()?.CustomerCategory))
				{
					Customer data = new Customer()
					{
						SyncID = localCustomer.NoteID,
						CustomerClass = localCustomer.CustomerClassID.ValueField(),
						SendInvoicesbyEmail = localCustomer.MailInvoices.ValueField(),
						SendDunningLettersbyEmail = localCustomer.MailDunningLetters.ValueField(),
						SendStatementsbyEmail = localCustomer.SendStatementByEmail.ValueField(),
						PrintDunningLetters = localCustomer.PrintDunningLetters.ValueField(),
						LastModifiedDateTime = localCustomer.LastModifiedDateTime.ValueField(),
						SyncTime = localCustomer.LastModifiedDateTime
					};
					result.Add(new MappedCustomer(data, data.SyncID, data.SyncTime));
					BCExtensions.SetSharedSlot<Customer>(this.GetType(), data.SyncID?.ToString(), data);
				}
			}

			if (result == null || result?.Count == 0) return null;

			return new PullSimilarResult<MappedCustomer>() { UniqueField = uniqueField, Entities = result };
		}

		/// <inheritdoc/>
		public override async Task<PullSimilarResult<MappedCustomer>> PullSimilar(ILocalEntity entity, CancellationToken cancellationToken = default)
		{
			CustomersQueryFilter filter = null;
			var uniqueField = ((Customer)entity)?.MainContact?.Email?.Value;

			if (!string.IsNullOrEmpty(uniqueField))
			{
				filter = new() { Email = FilterArgument<string>.New(uniqueField) };
			}
			else if (string.IsNullOrEmpty(uniqueField) && !string.IsNullOrWhiteSpace(((Customer)entity)?.MainContact?.Phone1?.Value))
			{
				uniqueField = ((Customer)entity)?.MainContact?.Phone1?.Value;
				filter = new() { Phone = FilterArgument<string>.New(uniqueField) };
			}
			else
				return null;

			List<MappedCustomer> mappedList = new List<MappedCustomer>();

			// to force the code to run asynchronously and keep UI responsive.
			//In some case it runs synchronously especially when using IAsyncEnumerable
			await Task.Yield();

			await foreach (var data in CustomerGQLDataProvider.GetCustomersAsync(filter, graphQLQueryOptions: GetCustomerQueryOptionsForImport(), cancellationToken: cancellationToken))
				mappedList.Add(new MappedCustomer(data, data.GetNumericId(), data.Email, data.DateModifiedAt.ToDate(false)));
			if (mappedList.IsNullOrEmpty()) return null;

			return new PullSimilarResult<MappedCustomer>() { UniqueField = uniqueField, Entities = mappedList };
		}

		#endregion

		#region Import
		/// <inheritdoc/>
		public override async Task FetchBucketsForImport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
			int countNum = 0;
			List<IMappedEntity> mappedList = new List<IMappedEntity>();
			IGQLFilter dateFilter = GetHelper<SPHelper>().PrepareDateFilter(minDateTime, maxDateTime, GetBindingExt<BCBindingExt>().SyncOrdersFrom, withCreatedAt: false);
			GraphQLQueryOptions graphQLQuery = GetCustomerQueryOptionsForImport();

			try
			{
				// to force the code to run asynchronously and keep UI responsive.
				//In some case it runs synchronously especially when using IAsyncEnumerable
				await Task.Yield();

				await foreach (CustomerDataGQL data in CustomerGQLDataProvider.GetCustomersAsync(dateFilter, graphQLQueryOptions: graphQLQuery, cancellationToken: cancellationToken))
				{
					IMappedEntity obj = new MappedCustomer(data, data.GetNumericId(), data.Email, data.DateModifiedAt.ToDate(false));
					mappedList.Add(obj);
					countNum++;
					if (countNum % BatchFetchCount == 0)
					{
						ProcessMappedListForImport(mappedList, true);
					}
				}
			}
			finally
			{
				if (mappedList.Any())
				{
					ProcessMappedListForImport(mappedList, true);
				}
			}
		}

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForImport(SPCustomerEntityBucket bucket, BCSyncStatus bcstatus, CancellationToken cancellationToken = default)
		{
			CustomerDataGQL data = BCExtensions.GetSharedSlot<CustomerDataGQL>(bcstatus.ExternID)
				?? await CustomerGQLDataProvider.GetCustomerByIDAsync(bcstatus.ExternID, true, GetCustomerQueryOptionsForImport(), cancellationToken);
			if (data == null) return EntityStatus.None;

			MappedCustomer obj = bucket.Customer = bucket.Customer.Set(data, data.GetNumericId(), data.Email, data.DateModifiedAt.ToDate(false));
			EntityStatus status = EnsureStatus(obj, SyncDirection.Import);

			return status;
		}

		

		/// <inheritdoc/>
		public override async Task MapBucketImport(SPCustomerEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			MappedCustomer customerObj = bucket.Customer;
			Customer customerImpl = customerObj.Local = new Customer();
			customerImpl.Custom = GetCustomFieldsForImport();
			Customer presented = existing?.Local != null ? existing?.Local as Customer : null;

			//Existing
			PX.Objects.AR.Customer customer = PXSelect<PX.Objects.AR.Customer, Where<PX.Objects.AR.Customer.noteID, Equal<Required<PX.Objects.AR.Customer.noteID>>>>.Select(this, customerObj.LocalID);

			string customerClassID = presented?.CustomerClass?.Value ?? GetBindingExt<BCBindingExt>()?.CustomerClassID;
			PX.Objects.AR.CustomerClass customerClass = SelectFrom<PX.Objects.AR.CustomerClass>
					.Where<PX.Objects.AR.CustomerClass.customerClassID.IsEqual<P.AsString>>
					.View.Select(this, customerClassID);

			//General Info
			string firstLastName = (customerObj.Extern.FirstName?.Equals(customerObj.Extern.LastName, StringComparison.OrdinalIgnoreCase)) == false ?
				(String.Concat(customerObj.Extern.FirstName ?? string.Empty, " ", customerObj.Extern.LastName ?? string.Empty)).Trim() : customerObj.Extern.FirstName ?? string.Empty;
			bool useCustomerClassValues = presented == null || presented.LastModifiedDateTime.Value < customerClass.LastModifiedDateTime;
			customerImpl.AccountRef = APIHelper.ReferenceMake(customerObj.Extern.GetNumericId(), CurrentBinding.BindingName).ValueField();
			customerImpl.CustomerClass = customerClassID.ValueField();
			customerImpl.CustomerCategory = BCCustomerCategoryAttribute.IndividualValue.ValueField();
			customerImpl.PriceClassID = (useCustomerClassValues)
				? customerClass?.PriceClassID.ValueField() ?? new StringValue() { Value = null }
				: presented?.PriceClassID ?? new StringValue() { Value = null };

			//Primary Contact
			customerImpl.PrimaryContact = new Core.API.Contact();
			customerImpl.PrimaryContact.LastName = (string.IsNullOrWhiteSpace(customerObj.Extern.LastName) ? customerObj.Extern.FirstName : customerObj.Extern.LastName).ValueField();
			if (!string.Equals(customerImpl.PrimaryContact.LastName?.Value, customerObj.Extern.FirstName, StringComparison.OrdinalIgnoreCase))
				customerImpl.PrimaryContact.FirstName = customerObj.Extern.FirstName.ValueField();

			//Main Contact
			Core.API.Contact contactImpl = customerImpl.MainContact = new Core.API.Contact();
			bool hasEmail = !string.IsNullOrWhiteSpace(customerObj.Extern.Email);

			contactImpl.FirstName = customerObj.Extern.FirstName.ValueField();
			contactImpl.LastName = customerObj.Extern.LastName.ValueField();
			contactImpl.Attention = firstLastName.ValueField();
			contactImpl.Email = customerObj.Extern.Email.ValueField();
			contactImpl.Phone1 = customerObj.Extern.Phone.ValueField();
			contactImpl.Note = customerObj.Extern.Note;
			contactImpl.Active = true.ValueField();
			contactImpl.DoNotEmail = (hasEmail == false).ValueField();
			if (hasEmail)
			{
				customerImpl.SendDunningLettersbyEmail = (useCustomerClassValues)
					? customerClass?.MailDunningLetters.ValueField() ?? false.ValueField()
					: presented?.SendDunningLettersbyEmail ?? false.ValueField();
				customerImpl.SendInvoicesbyEmail = (useCustomerClassValues)
					? customerClass?.MailInvoices.ValueField() ?? false.ValueField()
					: presented?.SendInvoicesbyEmail ?? false.ValueField();
				customerImpl.SendStatementsbyEmail = (useCustomerClassValues)
					? customerClass?.SendStatementByEmail.ValueField() ?? false.ValueField()
					: presented?.SendStatementsbyEmail ?? false.ValueField();
			}
			else
			{
				customerImpl.SendDunningLettersbyEmail = false.ValueField();
				customerImpl.SendInvoicesbyEmail = false.ValueField();
				customerImpl.SendStatementsbyEmail = false.ValueField();
			}

			customerImpl.PrintDunningLetters = (useCustomerClassValues)
				? customerClass?.PrintDunningLetters.ValueField() ?? false.ValueField()
				: presented?.PrintDunningLetters ?? false.ValueField();
			customerImpl.PrintInvoices = (useCustomerClassValues)
				? customerClass?.PrintInvoices.ValueField() ?? false.ValueField()
				: presented?.PrintInvoices ?? false.ValueField();
			customerImpl.PrintStatements = (useCustomerClassValues)
				? customerClass?.PrintStatements.ValueField() ?? false.ValueField()
				: presented?.PrintStatements ?? false.ValueField();

			//Address
			Core.API.Address addressImpl = contactImpl.Address = new Core.API.Address();
			bucket.MappedLocations = new List<MappedLocation>();
			StringValue shipVia = null;
			string countryCodeFromCustomerClass = null;
			BCBindingExt bindingExt = GetBindingExt<BCBindingExt>();
			if (customerClass != null)
			{
				countryCodeFromCustomerClass = customerClass.CountryID; // no address is present then set country from customer class
				shipVia = customerClass.ShipVia.ValueField();
				if (customerClass.OrgBAccountID != null)
					customerImpl.RestrictVisibilityTo = BAccount.PK.Find(this, customerClass.OrgBAccountID)?.AcctCD?.ValueField();
			}
			MailingAddress addressObj = null;

			if (customerObj.Extern.Addresses?.Count() > 0)
			{
				// get address from default_address
				addressObj = customerObj.Extern.DefaultAddress;

				if (string.IsNullOrWhiteSpace(customerObj.Extern.Phone) && !string.IsNullOrWhiteSpace(addressObj.Phone))
				{
					contactImpl.Phone1 = addressObj.Phone.ValueField();
					contactImpl.Phone2 = string.Empty.ValueField();
				}
				else if (!string.IsNullOrWhiteSpace(addressObj.Phone) && !addressObj.Phone.Equals(customerObj.Extern.Phone, StringComparison.OrdinalIgnoreCase))
				{
					contactImpl.Phone1 = customerObj.Extern.Phone.ValueField();
					contactImpl.Phone2 = addressObj.Phone.ValueField();
				}
				else if (string.IsNullOrWhiteSpace(customerObj.Extern.Phone) && string.IsNullOrWhiteSpace(addressObj.Phone))
				{
					contactImpl.Phone1 = string.Empty.ValueField();
					contactImpl.Phone2 = string.Empty.ValueField();
				}
				addressImpl.AddressLine1 = addressObj.Address1.ValueField() ?? string.Empty.ValueField();
				addressImpl.AddressLine2 = addressObj.Address2.ValueField() ?? string.Empty.ValueField();
				addressImpl.City = addressObj.City.ValueField();
				addressImpl.Country = (string.IsNullOrEmpty(addressObj.CountryCode) ? countryCodeFromCustomerClass : addressObj.CountryCode).ValueField();
				if (!string.IsNullOrEmpty(addressObj.ProvinceCode))
				{
					addressImpl.State = GetHelper<SPHelper>().GetSubstituteLocalByExtern(BCSubstitute.GetValue(Operation.ConnectorType, BCSubstitute.State), addressObj.ProvinceCode, addressObj.ProvinceCode)?.ValueField();
				}
				else
					addressImpl.State = string.Empty.ValueField();
				addressImpl.PostalCode = addressObj.Zip?.ToUpperInvariant()?.ValueField();

				if (isLocationActive)
				{
					var addressStatus = SelectStatusChildren(customerObj.SyncID).Where(s => s.EntityType == BCEntitiesAttribute.Address)?.ToList();

					List<PXResult<Location, PX.Objects.CR.Address, PX.Objects.CR.Contact, BAccount>> pXResult = null;
					if (existing != null)// merge locations for clearsync or if no sync status hystory exists for existing customer /Locations
					{
						pXResult = PXSelectJoin<Location, InnerJoin<PX.Objects.CR.Address, On<Location.defAddressID, Equal<PX.Objects.CR.Address.addressID>>,
						   InnerJoin<PX.Objects.CR.Contact, On<Location.defContactID, Equal<PX.Objects.CR.Contact.contactID>>,
						   InnerJoin<BAccount, On<Location.bAccountID, Equal<BAccount.bAccountID>>>>>
						   , Where<BAccount.noteID, Equal<Required<BAccount.noteID>>>>.
						   Select(this, existing?.LocalID).AsEnumerable().
						   Cast<PXResult<Location, PX.Objects.CR.Address, PX.Objects.CR.Contact, BAccount>>().ToList();
					}

					foreach (MailingAddress externLocation in customerObj.Extern.Addresses)
					{
						MappedLocation mappedLocation = new MappedLocation(externLocation, GetHelper<SPHelper>().ConstructKey(customerObj.Extern.GetNumericId(), externLocation.GetNumericId()), customerObj.Extern.Email, externLocation.CalculateHash(), customerObj.SyncID);

						mappedLocation.Local = MapLocationImport(externLocation, customerObj);
						externLocation.CustomerId = customerObj.ExternID;
						//Assign the country code from customer class if it's empty in external system
						if (string.IsNullOrEmpty(mappedLocation.Local.LocationContact.Address.Country?.Value) && countryCodeFromCustomerClass != null)
							mappedLocation.Local.LocationContact.Address.Country = countryCodeFromCustomerClass.ValueField();

						BCSyncStatus matchedSyncStatus = addressStatus.FirstOrDefault(y => y.ExternID.KeySplit(1, y.ExternID) == externLocation.Id.ToString());
						if (addressObj.Id == externLocation.Id)
						{
							externLocation.Default = true;
							if (matchedSyncStatus != null && !string.IsNullOrWhiteSpace(presented?.ShipVia?.Value))
								mappedLocation.Local.ShipVia = presented.ShipVia;
						}

						await LocationProcessor.RemapBucketImport(new SPLocationEntityBucket() { Address = mappedLocation }, null);

						if (pXResult?.Any() == true)
						{
							Guid? localID = null;
							if (matchedSyncStatus?.LocalID.HasValue == true)
							{
								var matchedLocation = pXResult.Select(result => result.GetItem<Location>()).FirstOrDefault(loc => loc.NoteID == matchedSyncStatus.LocalID.Value);
								if (matchedLocation != null)
								{
									localID = matchedLocation.NoteID;
								}
							}

							if (localID == null)
							{
								localID = CheckIfExists(mappedLocation.Extern, pXResult, bucket.MappedLocations);
								if (matchedSyncStatus?.LocalID.HasValue == true && localID.HasValue && matchedSyncStatus.LocalID.Value != localID.Value)
								{
									throw new PXException(ShopifyMessages.CannotMatchLocationExtRefNbrWithExternID, externLocation.Name, externLocation.GetNumericId());
								}
							}

							mappedLocation.LocalID = localID;
						}

						bucket.MappedLocations.Add(mappedLocation);
					}

				}
			}
			else if (existing == null)
			{
				bucket.ConnectorGeneratedAddress = new CustomerLocation();
				bucket.ConnectorGeneratedAddress.ShipVia = shipVia;
				bucket.ConnectorGeneratedAddress.ContactOverride = true.ValueField();
				bucket.ConnectorGeneratedAddress.AddressOverride = true.ValueField();
			}
			customerImpl.CustomerName = (firstLastName ?? addressObj?.Company ?? customerObj.ExternID.ToString()).ValueField();
			contactImpl.CompanyName = contactImpl.FullName = string.IsNullOrWhiteSpace(addressObj?.Company) ? customerImpl.CustomerName : addressObj?.Company?.ValueField();
		}

		/// <inheritdoc/>
		public override async Task SaveBucketImport(SPCustomerEntityBucket bucket, IMappedEntity existing, String operation, CancellationToken cancellationToken = default)
		{
			MappedCustomer obj = bucket.Customer;
			Customer impl = null;
			impl = cbapi.Put<Customer>(obj.Local, obj.LocalID);
			obj.AddLocal(impl, impl.SyncID, impl.SyncTime);
			UpdateStatus(obj, operation);

			Location location = PXSelectJoin<Location,
			InnerJoin<BAccount, On<Location.locationID, Equal<BAccount.defLocationID>>>,
			Where<BAccount.noteID, Equal<Required<PX.Objects.CR.BAccount.noteID>>>>.Select(this, impl.SyncID);

			if (bucket.ConnectorGeneratedAddress != null)
			{
				CustomerLocation addressImpl = cbapi.Put<CustomerLocation>(bucket.ConnectorGeneratedAddress, location.NoteID);
			}

			if (!isLocationActive) return;

			bool lastmodifiedUpdated = false;
			PX.Objects.AR.CustomerMaint graph;
			List<Location> locations;
			graph = PXGraph.CreateInstance<PX.Objects.AR.CustomerMaint>();
			graph.BAccount.Current = PXSelect<PX.Objects.AR.Customer, Where<PX.Objects.AR.Customer.acctCD,
									 Equal<Required<PX.Objects.AR.Customer.acctCD>>>>.Select(graph, impl.CustomerID.Value);

			locations = graph.GetExtension<PX.Objects.AR.CustomerMaint.LocationDetailsExt>().Locations.Select().RowCast<Location>().ToList();
			//create/update other address and create status line(including Main)
			var alladdresses = SelectStatusChildren(obj.SyncID).Where(s => s.EntityType == BCEntitiesAttribute.Address)?.ToList();

			if (bucket.MappedLocations.Count > 0)
			{
				if (alladdresses.Count == 0)// we copy into main if its first location
				{
					var main = bucket.MappedLocations.FirstOrDefault(x => x.Extern.Default == true);

					if (location != null && main.LocalID == null)
					{
						main.LocalID = location.NoteID; //if location already created
					}
				}
			}

			foreach (var loc in bucket.MappedLocations)
			{
				try
				{
					loc.Local.Customer = impl.CustomerID;
					var status = EnsureStatus(loc, SyncDirection.Import, conditions: Conditions.DoNotPersist);
					if (loc.LocalID == null)
					{
						loc.Local.ShipVia = location.CCarrierID.ValueField();
					}
					else if (loc.LocalID != null && !locations.Any(x => x.NoteID == loc.LocalID))
					{
						continue; // means deletd location
					}

					if (status == EntityStatus.Pending || Operation.SyncMethod == SyncMode.Force)
					{
						lastmodifiedUpdated = true;
						CustomerLocation addressImpl = cbapi.Put<CustomerLocation>(loc.Local, loc.LocalID);

						loc.AddLocal(addressImpl, addressImpl.SyncID, addressImpl.SyncTime);
						UpdateStatus(loc, operation);
					}
				}
				catch (Exception ex)
				{
					Logger.LogCommerceError(BCLogScopeFactory.ForMappedEntity(Operation, loc), ex);
					UpdateStatus(loc, BCSyncOperationAttribute.LocalFailed, message: ex.Message);
				}

			}
			DateTime? date = null;
			bool updated = UpdateDefault(bucket, locations, graph);
			if (lastmodifiedUpdated || updated)
			{
				date = GetHelper<SPHelper>().GetUpdatedDate(impl.CustomerID?.Value, date);
			}
			obj.AddLocal(impl, impl.SyncID, date ?? graph.BAccount.Current?.LastModifiedDateTime ?? impl.SyncTime);
			UpdateStatus(obj, operation);
		}

		/// <summary>
		/// Updates the default customer address in ERP.
		/// </summary>
		/// <param name="bucket"></param>
		/// <param name="locations">List to retrieve a <see cref="Location"/></param>
		/// <param name="graph">A <see cref="PX.Objects.AR.CustomerMaint"/> graph.</param>
		/// <returns>A boolean indicating if the default address was updated.</returns>
		protected virtual bool UpdateDefault(SPCustomerEntityBucket bucket, List<Location> locations, PX.Objects.AR.CustomerMaint graph)
		{
			MappedCustomer mappedCustomer = bucket.Customer;
			bool updated = false;
			if (mappedCustomer.LocalID == null) return updated;

			List<MappedLocation> customerLocations = bucket.MappedLocations;
			var addressesSyncStatus = SelectStatusChildren(mappedCustomer.SyncID).Where(status => status.EntityType == BCEntitiesAttribute.Address && status.Deleted == false)?.ToList();
			var deletedSyncStatuses = addressesSyncStatus?.Where(x => customerLocations.All(y => x.ExternID != y.ExternID)).ToList();

			int? previousDefault = null;
			Guid? currentDefaultNoteID = locations.FirstOrDefault(location => location.LocationID == graph.BAccount.Current.DefLocationID)?.NoteID;
			if (ShouldUpdateDefaultAddress(customerLocations, deletedSyncStatuses, currentDefaultNoteID))
			{
				var mappedDefault = customerLocations.FirstOrDefault(x => x.Extern.Default == true); // get new default mapped address
				previousDefault = GetHelper<SPHelper>().SetDefaultLocation(mappedDefault?.LocalID, locations, graph, ref updated);
			}

			//mark status for address as deleted for addresses deleted at BC
			if (deletedSyncStatuses != null && deletedSyncStatuses.Count > 0)
			{
				var locGraph = PXGraph.CreateInstance<PX.Objects.AR.CustomerLocationMaint>();

				foreach (BCSyncStatus bcSyncStatus in deletedSyncStatuses)
				{
					DeleteStatus(bcSyncStatus, BCSyncOperationAttribute.ExternDelete, BCMessages.RecordDeletedInExternalSystem);
					GetHelper<SPHelper>().DeactivateLocation(graph, previousDefault, locGraph, bcSyncStatus);
				}

				updated = true;
			}

			return updated;
		}

		/// <summary>
		/// Decides if the provided location should be updated locally.
		/// </summary>
		/// <param name="mappedLocations"></param>
		/// <param name="deletedSyncStatuses">List of deleted sync statuses.</param>
		/// <param name="defaultLocationNoteID">The current default location noted ID.</param>
		/// <returns>A boolean indicating if the value should be updated or not.</returns>
		public virtual bool ShouldUpdateDefaultAddress(List<MappedLocation> mappedLocations, List<BCSyncStatus> deletedSyncStatuses, Guid? defaultLocationNoteID)
		{
			bool isNew = defaultLocationNoteID.HasValue == false;
			bool wasDefaultDeleted = defaultLocationNoteID.HasValue & deletedSyncStatuses.Any(syncStatus => syncStatus.LocalID == defaultLocationNoteID);

			string primarySystem = GetEntity().PrimarySystem;
			string syncDirection = GetEntity().Direction;
			bool hasModifications = mappedLocations.Any(mappedLocation => mappedLocation.Local.Default?.Value != mappedLocation.Extern.Default);
			bool shouldBeUpdated = hasModifications && syncDirection != BCSyncDirectionAttribute.Export && primarySystem == BCSyncSystemAttribute.External;

			return isNew || wasDefaultDeleted || shouldBeUpdated;
		}

		/// <summary>
		/// check if location alreday exists if yes return erp guid 
		/// </summary>
		/// <param name="mailingAddress"> mailing address object</param>
		/// <param name="pXResults"> location query result</param>
		/// <param name="mappedLocations">mapped location object</param>
		/// <returns>Guid of location in erp</returns>
		/// <exception cref="PXException"></exception>
		protected Guid? CheckIfExists(MailingAddress mailingAddress, List<PXResult<Location, PX.Objects.CR.Address, PX.Objects.CR.Contact, BAccount>> pXResults, List<MappedLocation> mappedLocations)
		{
			string addressId = mailingAddress.GetNumericId();
			string extRefNbrStr = APIHelper.ReferenceMake(addressId, GetBinding().BindingName);
			IEnumerable<Location> locations = pXResults.Select(result => result.GetItem<Location>());
			if (locations?.Any() != true)
				return null;

			List<Location> matchedLocations = locations.Where(loc => loc != null && string.Equals(loc.ExtRefNbr, extRefNbrStr, StringComparison.OrdinalIgnoreCase)).ToList();
			if (matchedLocations?.Count() > 1)
			{
				throw new PXException(ShopifyMessages.MultipleLocationsWithSameExtRefNbr, mailingAddress.Name, addressId,
						string.Join(",", matchedLocations.Select(loc => $"{loc.LocationCD.Trim()} - {loc.Descr}")));
			}

			Location matchedLocation = matchedLocations.FirstOrDefault();
			if (matchedLocation is not null)
				return matchedLocation.NoteID;

			foreach (PXResult<Location, PX.Objects.CR.Address, PX.Objects.CR.Contact, BAccount> loc in pXResults)
			{
				Location location = loc.GetItem<Location>();
				PX.Objects.CR.Address address = loc.GetItem<PX.Objects.CR.Address>();
				PX.Objects.CR.Contact contact = loc.GetItem<PX.Objects.CR.Contact>();
				BAccount account = loc.GetItem<BAccount>();

				if (CompareLocation(mailingAddress, address, contact, account.AcctName))
				{
					if (string.IsNullOrEmpty(location.ExtRefNbr) && !mappedLocations.Any(x => x.LocalID == location.NoteID))
						return location.NoteID;
				}
			}

			return null;
		}

		/// <summary>
		/// Compares location during import
		/// </summary>
		/// <param name="mailingAddress">Mailing address object</param>
		/// <param name="address">Erp address object</param>
		/// <param name="contact">Erp contact object</param>
		/// <param name="accountName">customer account name</param>
		/// <returns>result of comparision</returns>
		protected virtual bool CompareLocation(MailingAddress mailingAddress, PX.Objects.CR.Address address, PX.Objects.CR.Contact contact, string accountName)
		{
			SPHelper helper = GetHelper<SPHelper>();
			return helper.CompareStrings(mailingAddress.City, address.City)
											&& helper.CompareStrings(mailingAddress.CountryCode, address.CountryID)
											&& (helper.CompareStrings(mailingAddress.Phone, contact.Phone1)
											|| GetHelper<SPHelper>().CompareStrings(mailingAddress.Phone, contact.Phone2))
											&& helper.CompareStrings(mailingAddress.ProvinceCode, address.State)
											&& (helper.CompareStrings(mailingAddress.Name, contact.Attention)
											|| GetHelper<SPHelper>().CompareStrings(mailingAddress.Name, accountName))
											&& helper.CompareStrings(mailingAddress.Address1, address.AddressLine1)
											&& helper.CompareStrings(mailingAddress.Address2, address.AddressLine2)
											&& helper.CompareStrings(mailingAddress.Zip, address.PostalCode)
											&& helper.CompareStrings(mailingAddress.Company, contact.FullName);
		}

		#endregion

		#region Export
		/// <inheritdoc/>
		public override async Task FetchBucketsForExport(DateTime? minDateTime, DateTime? maxDateTime, PXFilterRow[] filters, CancellationToken cancellationToken = default)
		{
			IEnumerable<Core.API.Customer> impls = cbapi.GetAll<Core.API.Customer>(
					new Core.API.Customer
					{
						CustomerID = new StringReturn(),
						BAccountID = new IntReturn(),
						IsGuestCustomer = new BooleanReturn(),
						CustomerCategory = new StringSearch { Value = BCCustomerCategoryAttribute.IndividualValue }
					},
				minDateTime, maxDateTime, filters, cancellationToken: cancellationToken);

			int countNum = 0;
			List<IMappedEntity> mappedList = new List<IMappedEntity>();
			foreach (Customer impl in impls)
			{
				IMappedEntity obj = new MappedCustomer(impl, impl.SyncID, impl.SyncTime);

				mappedList.Add(obj);
				countNum++;
				if (countNum % BatchFetchCount == 0)
				{
					ProcessMappedListForExport(mappedList);
				}
			}
			if (mappedList.Any())
			{
				ProcessMappedListForExport(mappedList);
			}
		}

		/// <inheritdoc/>
		public override async Task<EntityStatus> GetBucketForExport(SPCustomerEntityBucket bucket, BCSyncStatus bcstatus, CancellationToken cancellationToken = default)
		{
			Customer impl = BCExtensions.GetSharedSlot<Customer>(bcstatus.LocalID.ToString()) ?? cbapi.GetByID(bcstatus.LocalID,
				new Customer()
				{
					ReturnBehavior = ReturnBehavior.OnlySpecified,
					Attributes = new List<AttributeValue>() { new AttributeValue() },
					BillingContact = new Core.API.Contact(),
					CreditVerificationRules = new CreditVerificationRules(),
					MainContact = new Core.API.Contact(),
					PrimaryContact = new Core.API.Contact(),
					ShippingContact = new Core.API.Contact()
				}, GetCustomFieldsForExport());
			if (impl == null) return EntityStatus.None;

			//Ensure that the entity is a customer and not a company (if the user changed it after the sync)
			if (impl == null || !BCCustomerCategoryAttribute.IsIndividual(impl?.CustomerCategory?.Value))
				return EntityStatus.Deleted;

			MappedCustomer obj = bucket.Customer = bucket.Customer.Set(impl, impl.SyncID, impl.SyncTime);
			EntityStatus status = EnsureStatus(bucket.Customer, SyncDirection.Export);

			return status;
		}

		/// <inheritdoc/>
		public override async Task MapBucketExport(SPCustomerEntityBucket bucket, IMappedEntity existing, CancellationToken cancellationToken = default)
		{
			MappedCustomer customerObj = bucket.Customer;
			MappedLocation addressObj = bucket.MappedLocation;

			Customer customerImpl = customerObj.Local;
			Core.API.Contact contactImpl = customerImpl.MainContact;
			Core.API.Contact primaryContact = customerImpl.PrimaryContact;
			Core.API.Address addressImpl = contactImpl.Address;
			CustomerDataGQL customerData = customerObj.Extern = new CustomerDataGQL();

			//Customer
			customerData.Id = customerObj.ExternID.ConvertIdToGid(ShopifyGraphQLConstants.Objects.Customer);

			//Contact			
			customerData.FirstName = primaryContact?.FirstName?.Value ?? primaryContact?.LastName?.Value ?? customerImpl.CustomerName?.Value.FieldsSplit(0, customerImpl.CustomerName?.Value);
			customerData.LastName = primaryContact?.LastName?.Value ?? primaryContact?.FirstName?.Value ?? customerImpl.CustomerName?.Value.FieldsSplit(1, customerImpl.CustomerName?.Value);
			customerData.Email = contactImpl.Email?.Value;
			customerData.Phone = contactImpl.Phone1?.Value ?? contactImpl.Phone2?.Value;

			if (!isLocationActive)
				return;

			//Address
			bucket.MappedLocations = new List<MappedLocation>();
			var addressReference = SelectStatusChildren(customerObj.SyncID).Where(s => s.EntityType == BCEntitiesAttribute.Address)?.ToList();

			var customerLocations = cbapi.GetAll(new CustomerLocation()
			{
				Customer = new StringSearch() { Value = customerObj.Local.CustomerID.Value },
				Active = new BooleanReturn(),
				LocationName = new StringReturn(),
				ExtRefNbr = new StringReturn(),
				ReturnBehavior = ReturnBehavior.OnlySpecified,
				LocationContact = new Core.API.Contact()
				{
					ReturnBehavior = ReturnBehavior.OnlySpecified,
					Phone1 = new StringReturn(),
					Phone2 = new StringReturn(),
					FullName = new StringReturn(),
					Attention = new StringReturn(),
					Address = new Core.API.Address() { ReturnBehavior = ReturnBehavior.All }
				},
			}, cancellationToken: cancellationToken);

			customerData.Addresses = new();
			foreach (CustomerLocation customerLocation in customerLocations)
			{
				var mapped = addressReference.FirstOrDefault(x => x.LocalID == customerLocation.NoteID.Value);
				if ((mapped == null && customerLocation.Active.Value == true) || (mapped != null && mapped.Deleted == false))
				{
					if (mapped == null && customerLocation.LocationContact.Address.City?.Value == null && customerLocation.LocationContact.Address.AddressLine1?.Value == null
						 && customerLocation.LocationContact.Address.AddressLine2?.Value == null && customerLocation.LocationContact.Address.PostalCode?.Value == null)
						continue;// connector generated address
					MappedLocation mappedLocation = new MappedLocation(customerLocation, customerLocation.NoteID.Value, customerLocation.LastModifiedDateTime.Value, customerObj.SyncID);
					mappedLocation.Extern = MapLocationExport(mappedLocation, customerObj);
					if (existing != null)
					{
						CustomerDataGQL data = (CustomerDataGQL)existing.Extern;
						string externalID = CheckIfExists(mappedLocation.Local, data, bucket.MappedLocations, customerImpl);
						mappedLocation.Extern.Id = externalID;
						mappedLocation.ExternID = GetHelper<SPHelper>().ConstructKey(customerObj.ExternID, externalID.ConvertGidToId());
					}

					//need to add to address in customer obj because in Export mapping this object will be used
					customerData.Addresses.Add(mappedLocation.Extern);

					await LocationProcessor.RemapBucketExport(new SPLocationEntityBucket() { Address = mappedLocation }, null);
					bucket.MappedLocations.Add(mappedLocation);
				}
			}
		}

		/// <summary>
		/// check if customer location exist externally if yes return id
		/// </summary>
		/// <param name="customerLocation">customer location object</param>
		/// <param name="customerData">external customer data</param>
		/// <param name="mappedLocations">list of mapped location</param>
		/// <param name="customer">Erp customer object</param>
		/// <returns>id of the address</returns>
		protected virtual string CheckIfExists(CustomerLocation customerLocation, CustomerDataGQL customerData, List<MappedLocation> mappedLocations, Customer customer)
		{
			foreach (MailingAddress address in customerData.Addresses)
			{
				string adressId = address.GetNumericId();
				bool extRefNbrMatched = string.Equals(adressId, APIHelper.ReferenceParse(customerLocation.ExtRefNbr.Value, GetBinding().BindingName), StringComparison.OrdinalIgnoreCase);
				if (extRefNbrMatched || CompareLocation(customerLocation, address, customer))
				{
					var id = GetHelper<SPHelper>().ConstructKey(customerData.GetNumericId(), adressId);
					if (!mappedLocations.Any(x => x.ExternID == id))
						return address.Id;
				}
			}
			return null;
		}

		/// <inheritdoc/>
		public override object GetAttribute(SPCustomerEntityBucket bucket, string attributeID)
		{
			return GetAttribute(bucket.Customer?.Local, attributeID);
		}

		/// <inheritdoc/>
		public override object GetAttribute(ILocalEntity impl, string attributeID)
		{
			if (impl is Customer customer)
				return customer?.Attributes?.Where(x => string.Equals(x?.AttributeDescription?.Value, attributeID, StringComparison.OrdinalIgnoreCase)).FirstOrDefault();

			return base.GetAttribute(impl, attributeID);
		}

		/// <inheritdoc/>
		public override void AddAttributeValue(SPCustomerEntityBucket bucket, string attributeID, object attributeValue)
		{
			MappedCustomer obj = bucket.Customer;
			Customer impl = obj.Local;
			impl.Attributes = impl.Attributes ?? new List<AttributeValue>();
			AttributeValue attribute = new AttributeValue();
			attribute.AttributeID = new StringValue() { Value = attributeID };
			attribute.Value = new StringValue() { Value = attributeValue?.ToString() };
			attribute.ValueDescription = new StringValue() { Value = attributeValue?.ToString() };
			impl.Attributes.Add(attribute);
		}

		/// <inheritdoc/>
		public override async Task SaveBucketExport(SPCustomerEntityBucket bucket, IMappedEntity existing, String operation, CancellationToken cancellationToken = default)
		{
			MappedCustomer obj = bucket.Customer;
			MappedLocation addressObj = bucket.MappedLocation;

			//Customer
			CustomerDataGQL customerData = null;

			if (obj.ExternID == null || existing == null)
			{
				customerData = await CustomerGQLDataProvider.CreateCustomerAsync(obj.Extern);
			}
			else
			{
				customerData = await CustomerGQLDataProvider.UpdateCustomerAsync(obj.Extern);
			}

			string customerId = customerData.GetNumericId();
			obj.AddExtern(customerData, customerId, customerData.Email, customerData.DateModifiedAt.ToDate(false));
			UpdateStatus(obj, operation);

			// update ExternalRef
			UpdateExternalRef(obj, customerData);

			if (!isLocationActive)
				return;

			CustomerDataGQL updatedCustomer = await UpdateAddressSyncStatus(bucket.MappedLocations, existing != null, obj.Local, customerData);
			if (updatedCustomer is not null)
			{
				obj.AddExtern(customerData, customerId, customerData.Email, customerData.DateModifiedAt.ToDate(false));
				UpdateStatus(obj, operation);
				customerData = updatedCustomer;
			}

			var addressReferences = SelectStatusChildren(obj.SyncID).Where(s => s.EntityType == BCEntitiesAttribute.Address && s.Deleted == false)?.ToList();
			var deletedValues = addressReferences?.Where(x => bucket.MappedLocations.All(y => x.LocalID != y.LocalID)).ToList();

			foreach (var value in deletedValues ?? [])
			{
				DeleteStatus(value, BCSyncOperationAttribute.LocalDelete, BCMessages.RecordDeletedInERP);
			}
		}

		/// <summary>
		/// Update external reference in ERP
		/// </summary>
		/// <param name="mappedCustomer">mapped customer object</param>
		/// <param name="customerData">external customer data object</param>
		protected virtual void UpdateExternalRef(MappedCustomer mappedCustomer, CustomerDataGQL customerData)
		{
			string externalRef = APIHelper.ReferenceMake(customerData.GetNumericId(), GetBinding().BindingName);

			string[] keys = mappedCustomer.Local?.AccountRef?.Value?.Split(';');
			if (keys?.Contains(externalRef) != true)
			{
				if (!string.IsNullOrEmpty(mappedCustomer.Local?.AccountRef?.Value))
					externalRef = GetHelper<SPHelper>().ConstructKey(mappedCustomer.Local?.AccountRef?.Value, externalRef);

				if (externalRef.Length < 50)
					PXDatabase.Update<BAccount>(
									  new PXDataFieldAssign(typeof(BAccount.acctReferenceNbr).Name, PXDbType.NVarChar, externalRef),
									  new PXDataFieldRestrict(typeof(BAccount.noteID).Name, PXDbType.UniqueIdentifier, mappedCustomer.Local.NoteID?.Value)
									  );
			}
		}

		/// <summary>
		/// Update Address sync status
		/// </summary>
		/// <param name="mappedLocations"></param>
		/// <param name="exists"></param>
		/// <param name="mappedCustomer"></param>
		/// <param name="customerData">external customer data object</param>
		/// <returns>update customer object</returns>
		protected virtual async Task<CustomerDataGQL> UpdateAddressSyncStatus(List<MappedLocation> mappedLocations, bool exists, Customer mappedCustomer, CustomerDataGQL customerData)
		{
			CustomerDataGQL updatedCustomer = null;
			foreach (var address in customerData.Addresses)
			{
				string addressId = address.GetNumericId();
				foreach (var mappedLocation in mappedLocations)
				{
					bool extRefNbrMatched = string.Equals(addressId, APIHelper.ReferenceParse(mappedLocation.Local.ExtRefNbr.Value, GetBinding().BindingName), StringComparison.OrdinalIgnoreCase);
					if (extRefNbrMatched || CompareLocation(mappedLocation.Local, address, mappedCustomer))
					{
						var status = EnsureStatus(mappedLocation, SyncDirection.Export, Conditions.DoNotPersist);
						string lastOperation = (mappedLocation.ExternID == null || !exists) ? BCSyncOperationAttribute.ExternInsert :
																		   BCSyncOperationAttribute.ExternUpdate;
						mappedLocation.ExternID = GetHelper<SPHelper>().ConstructKey(customerData.GetNumericId(), addressId);

						if (mappedLocation.Extern.Default == true)
						{
							updatedCustomer = await CustomerGQLDataProvider.UpdateCustomerDefaultAddressAsync(customerData.Id, address.Id);
						}

						mappedLocation.AddExtern(address, mappedLocation.ExternID, customerData.Email, address.CalculateHash());
						UpdateStatus(mappedLocation, lastOperation);
						break;
					}
				}
			}

			return updatedCustomer;
		}
		#endregion
	}
}
