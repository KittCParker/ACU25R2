using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using PX.Commerce.Core;
using PX.Commerce.Core.API;
using PX.Commerce.Objects;
using PX.Commerce.Shopify.API.GraphQL;
using PX.Data;

namespace PX.Commerce.Shopify
{
	/// <summary>
	/// Base class for processing location in the Shopify connector.
	/// </summary>
	/// <typeparam name="TGraph">The graph type used for processing.</typeparam>
	/// <typeparam name="TEntityBucket">The entity bucket type containing location synchronization data.</typeparam>
	/// <typeparam name="TPrimaryMapped">The primary mapped entity type representing the location.</typeparam>
	public abstract class SPLocationBaseProcessor<TGraph, TEntityBucket, TPrimaryMapped> : LocationProcessorBase<TGraph, TEntityBucket, TPrimaryMapped>
		where TGraph : PXGraph
		where TEntityBucket : class, IEntityBucket, new()
		where TPrimaryMapped : class, IMappedEntity, new()
	{
		/// <summary>
		/// Location Processor instance
		/// </summary>
		protected SPLocationProcessor LocationProcessor;

		/// <summary>
		/// Customer GQL data provider
		/// </summary>
		protected ICustomerGQLDataProvider CustomerGQLDataProvider;

		/// <summary>
		/// List of form fields
		/// </summary>
		protected List<Tuple<string, string, string>> FormFieldsList;

		/// <summary>
		/// Current store binding object
		/// </summary>
		protected BCBinding CurrentBinding;

		/// <summary>
		/// Shopify GraphQl api client
		/// </summary>
		protected SPGraphQLAPIClient GraphQLClient;

		#region Factories

		/// <summary>
		/// Factory for creating instances of <see cref="ICustomerGQLDataProvider"/>.
		/// </summary>
		[InjectDependency]
		public Func<IGraphQLAPIClient, IMapper, ICustomerGQLDataProvider> CustomerGQLDataProviderFactory { get; set; }

		/// <summary>
		/// Factory for creating instances of <see cref="ISPGraphQLAPIClientFactory"/>.
		/// </summary>
		[InjectDependency]
		public ISPGraphQLAPIClientFactory ShopifyGraphQLClientFactory { get; set; }

		/// <inheritdoc />
		protected override bool UseAutoMapper => true;

		/// <inheritdoc />
		protected override void AddAutoMapperMappings(IMapperConfigurationExpression config)
		{
			config.AddProfile<CustomerProfile>();
		}
		#endregion

		/// <inheritdoc/>
		public override async Task Initialise(IConnector iconnector, ConnectorOperation operation, CancellationToken cancellationToken = default)
		{
			await base.Initialise(iconnector, operation, cancellationToken);
			CurrentBinding = GetBinding();
			GraphQLClient = ShopifyGraphQLClientFactory.GetClient(GetBindingExt<BCBindingShopify>());
			CustomerGQLDataProvider = CustomerGQLDataProviderFactory(GraphQLClient, this.Mapper);
		}

		/// <summary>
		/// Map Customer Location for Import
		/// </summary>
		/// <param name="addressObj">MailingAddress object</param>
		/// <param name="customerObj">MappedCustomer object</param>
		/// <returns>mapped CustomerLocation object</returns>
		protected virtual CustomerLocation MapLocationImport(MailingAddress addressObj, MappedCustomer customerObj)
		{
			CustomerLocation locationImpl = new CustomerLocation();
			locationImpl.ExtRefNbr = APIHelper.ReferenceMake(addressObj.GetNumericId(), GetBinding().BindingName).ValueField();
			locationImpl.Custom = LocationProcessor == null ? GetCustomFieldsForImport() : LocationProcessor.GetCustomFieldsForImport();
			//locationImpl.Customer = customer.AcctCD?.Trim().ValueField();
			locationImpl.LocationName = (string.IsNullOrWhiteSpace(addressObj.Company) ? addressObj.Name : addressObj.Company).ValueField();
			locationImpl.ContactOverride = true.ValueField();
			locationImpl.AddressOverride = true.ValueField();

			//Contact
			Contact contactImpl = locationImpl.LocationContact = new Contact();
			contactImpl.CompanyName = addressObj.Company.ValueField();
			contactImpl.FirstName = addressObj.FirstName.ValueField();
			contactImpl.LastName = addressObj.LastName.ValueField();
			contactImpl.Attention = addressObj.Name.ValueField();
			contactImpl.Phone1 = addressObj.Phone.ValueField();

			//FullName equals to CompanyName field.
			contactImpl.FullName = addressObj.Company.ValueField();

			//Address
			Address addressImpl = contactImpl.Address = new Address();
			addressImpl.AddressLine1 = addressObj.Address1.ValueField() ?? string.Empty.ValueField();
			addressImpl.AddressLine2 = addressObj.Address2.ValueField() ?? string.Empty.ValueField();
			addressImpl.City = addressObj.City.ValueField();
			addressImpl.Country = addressObj.CountryCode.ValueField();
			if (!string.IsNullOrEmpty(addressObj.ProvinceCode))
			{
				addressImpl.State = GetHelper<SPHelper>().GetSubstituteLocalByExtern(BCSubstitute.GetValue(Operation.ConnectorType, BCSubstitute.State), addressObj.ProvinceCode, addressObj.ProvinceCode).ValueField();
			}
			else
				addressImpl.State = string.Empty.ValueField();
			addressImpl.PostalCode = addressObj.Zip?.ToUpperInvariant()?.ValueField();
			return locationImpl;
		}

		/// <summary>
		/// Map customer location for export
		/// </summary>
		/// <param name="addressObj">Mapped Location object</param>
		/// <param name="customerObj">MappedCustomer object</param>
		/// <returns>Mapped MailingAddress object</returns>
		protected virtual MailingAddress MapLocationExport(MappedLocation addressObj, MappedCustomer customerObj)
		{
			CustomerLocation locationImpl = addressObj.Local;
			MailingAddress addressData = new();

			var result = PXSelectJoin<PX.Objects.CR.Location,
							InnerJoin<PX.Objects.CR.BAccount, On<PX.Objects.CR.Location.locationID, Equal<PX.Objects.CR.BAccount.defLocationID>>>,
							Where<PX.Objects.CR.BAccount.noteID, Equal<Required<PX.Objects.CR.BAccount.noteID>>>>.Select(this, customerObj.LocalID);

			//Contact
			Contact contactImpl = locationImpl.LocationContact;
			addressData.Company = contactImpl.FullName?.Value ?? locationImpl.LocationName?.Value;
			addressData.Name = contactImpl.Attention?.Value ?? string.Empty;
			addressData.Phone = contactImpl.Phone1?.Value ?? contactImpl.Phone2?.Value;

			//Address
			Address addressImpl = contactImpl.Address;
			addressData.Address1 = addressImpl.AddressLine1?.Value;
			addressData.Address2 = addressImpl.AddressLine2?.Value;
			addressData.City = addressImpl.City?.Value;
			addressData.CountryCode = addressImpl.Country?.Value;
			addressData.ProvinceCode = GetHelper<SPHelper>().GetSubstituteExternByLocal(BCSubstitute.GetValue(Operation.ConnectorType, BCSubstitute.State), addressImpl.State?.Value, addressImpl.State?.Value);
			addressData.Zip = addressImpl.PostalCode?.Value;
			if ((result.FirstOrDefault().GetItem<PX.Objects.CR.Location>()).NoteID == locationImpl.NoteID.Value)
				addressData.Default = true;
			else
				addressData.Default = false;
			return addressData;
		}

		/// <summary>
		/// Compares external and erp location during export
		/// </summary>
		/// <param name="custAddr">customer location  object</param>
		/// <param name="address">MailingAddress object</param>
		/// <param name="customer">Customer object</param>
		/// <returns>compare result true or false</returns>
		public virtual bool CompareLocation(CustomerLocation custAddr, MailingAddress address, Customer customer)
		{
			SPHelper spHelper = GetHelper<SPHelper>();
			return spHelper.CompareStrings(address.City, custAddr.LocationContact?.Address?.City?.Value)
					&& (spHelper.CompareStrings(address.Company, custAddr.LocationContact?.CompanyName?.Value)
						|| spHelper.CompareStrings(address.Company, custAddr.LocationContact.FullName?.Value))
					&& (spHelper.CompareStrings(address.CountryCode, custAddr.LocationContact?.Address?.Country?.Value)
						|| spHelper.CompareStrings(address.Country, custAddr.LocationContact?.Address?.Country?.Value))
					&& (spHelper.CompareStrings(address.Phone, custAddr.LocationContact?.Phone1?.Value)
						|| spHelper.CompareStrings(address.Phone, custAddr.LocationContact?.Phone2?.Value))
					&& spHelper.CompareStrings(address.ProvinceCode, custAddr.LocationContact?.Address?.State?.Value)
					&& spHelper.CompareStrings(address.Address1, custAddr.LocationContact?.Address?.AddressLine1?.Value)
					&& spHelper.CompareStrings(address.Address2, custAddr.LocationContact?.Address?.AddressLine2?.Value)
					&& spHelper.CompareStrings(address.Zip, custAddr.LocationContact?.Address?.PostalCode?.Value)
					&& (spHelper.CompareStrings(address.Name, custAddr.LocationContact?.Attention?.Value)
						|| spHelper.CompareStrings(address.Name, customer?.CustomerName?.Value)
						|| (customer != null &&
						spHelper.CompareStrings(address.Name, string.Concat(customer.PrimaryContact?.FirstName?.Value, " ", customer.PrimaryContact?.LastName?.Value))));
		}

		/// <summary>
		/// Returns the GraphQL query options for importing customers.
		/// </summary>
		/// <returns>
		/// A <see cref="GraphQLQueryOptions"/> instance configured for customer import.
		/// </returns>
		protected virtual GraphQLQueryOptions GetCustomerQueryOptionsForImport()
		{
			BCEntity company = this.GetEntity(BCEntitiesAttribute.Company);
			return GetHelper<SPHelper>().ShouldGetCustomerWithCompanyFields(company)
				? new()
				: GraphQLQueryOptions.CreateOptions().WithoutFields<CustomerDataGQL>(
					customer => customer.CompanyContacts);
		}
	}
}
