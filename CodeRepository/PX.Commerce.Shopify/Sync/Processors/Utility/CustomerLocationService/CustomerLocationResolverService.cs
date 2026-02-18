#nullable enable

using System;
using System.Linq;
using PX.Commerce.Core;
using PX.Commerce.Objects;
using PX.Common;
using PX.Data;
using PX.Objects.CR;
using Address = PX.Objects.CR.Address;
using Contact = PX.Objects.CR.Contact;
using Customer = PX.Objects.AR.Customer;

namespace PX.Commerce.Shopify.Sync.Processors.Utility;

/// <summary>
/// Provides methods to resolve customer and location information for orders.
/// </summary>
public class CustomerLocationResolverService : ICustomerLocationResolverService
{
	/// <summary>
	/// Resolves the location for a customer based on the mapped location and customer information.
	/// </summary>
	/// <param name="mappedLocation">The mapped location entity.</param>
	/// <param name="customer">The customer entity.</param>
	/// <param name="graph">The PXGraph context.</param>
	/// <returns>
	/// A <see cref="PXResult{Location, Address, Contact}"/> containing the resolved location, address, and contact.
	/// </returns>
	public PXResult<Location, Address, Contact> ResolveLocationForCustomer(MappedLocation mappedLocation, Customer customer, PXGraph graph)
	{
		if (mappedLocation == null)
			throw new ArgumentNullException(nameof(mappedLocation));

		if (customer == null)
			throw new ArgumentNullException(nameof(customer));

		if (graph == null)
			throw new ArgumentNullException(nameof(graph));

		var shippingResult = PXSelectJoin<Location,
				InnerJoin<BCSyncStatus,
					On<BCSyncStatus.connectorType, Equal<Current<BCEntity.connectorType>>,
						And<BCSyncStatus.bindingID, Equal<Current<BCEntity.bindingID>>,
						And<BCSyncStatus.entityType, Equal<Required<BCEntity.entityType>>,
						And<BCSyncStatus.localID, Equal<Location.noteID>,
						And<BCSyncStatus.externID, Equal<Required<BCSyncStatus.externID>>>>>>>,
				LeftJoin<Address,
					On<Location.defAddressID, Equal<Address.addressID>>,
				LeftJoin<Contact,
					On<Location.defContactID, Equal<Contact.contactID>>
				>>>,
				Where<Location.bAccountID, Equal<Required<Location.bAccountID>>, And<BCSyncStatus.syncID, IsNotNull>>>
			.Select(graph, BCEntitiesAttribute.Address, mappedLocation?.ExternID, customer.BAccountID)
			.Cast<PXResult<Location, Address, Contact>>().FirstOrDefault();
		if (shippingResult?.GetItem<Location>() != null)
			return shippingResult;

		return PXSelectJoin<Location,
			InnerJoin<BAccount,
				On<Location.bAccountID, Equal<BAccount.bAccountID>,
					And<Location.locationID, Equal<BAccount.defLocationID>>>,
			LeftJoin<Address,
				On<Location.defAddressID, Equal<Address.addressID>>,
			LeftJoin<Contact,
				On<Location.defContactID, Equal<Contact.contactID>>
			>>>,
			Where<Location.bAccountID, Equal<Required<Location.bAccountID>>>>
			.Select(graph, customer.BAccountID)
			.Cast<PXResult<Location, Address, Contact>>().FirstOrDefault();
	}

	/// <summary>
	/// Resolves the customer for an order using mapped customer, order data, and an existing order.
	/// </summary>
	/// <param name="mappedCustomer">The mapped customer entity.</param>
	/// <param name="orderCustomerData">The customer data in order.</param>
	/// <param name="graph">The PXGraph context.</param>
	/// <returns>
	/// A <see cref="PXResult{Customer, Address, Contact}"/> containing the resolved customer, address, and contact.
	/// </returns>
	/// <exception cref="PXException">Thrown if the customer is not synchronized.</exception>
	public PXResult<Customer, Address, Contact> ResolveCustomerForOrder(MappedCustomer mappedCustomer, OrderCustomerData orderCustomerData, PXGraph graph)
	{
		if (orderCustomerData == null)
			throw new ArgumentNullException(nameof(orderCustomerData));

		if (graph == null)
			throw new ArgumentNullException(nameof(graph));

		if (mappedCustomer != null && orderCustomerData.ExternalCustomerId.HasValue() &&
			(!string.IsNullOrEmpty(orderCustomerData.CustomerEmail) || !string.IsNullOrEmpty(orderCustomerData.CustomerPhone)) &&
			(!string.IsNullOrEmpty(orderCustomerData.CustomerFirstName) || !string.IsNullOrEmpty(orderCustomerData.CustomerLastName)))
		{
			var billingResult = PXSelectJoin<Customer,
				LeftJoin<Address, On<Customer.defBillAddressID, Equal<Address.addressID>>,
				LeftJoin<Contact, On<Customer.defBillContactID, Equal<Contact.contactID>>,
				LeftJoin<BCSyncStatus, On<Customer.noteID, Equal<BCSyncStatus.localID>>>>>,
				Where<BCSyncStatus.connectorType, Equal<Current<BCEntity.connectorType>>,
					And<BCSyncStatus.bindingID, Equal<Current<BCEntity.bindingID>>,
					And<BCSyncStatus.entityType, Equal<Required<BCEntity.entityType>>,
					And<BCSyncStatus.externID, Equal<Required<BCSyncStatus.externID>>>>>>>.
					Select(graph, BCEntitiesAttribute.Customer, mappedCustomer.ExternID).AsEnumerable().
					Cast<PXResult<Customer, Address, Contact>>().FirstOrDefault();

			if (billingResult?.GetItem<Customer>() == null)
				throw new PXException(BCMessages.CustomerNotSyncronized, mappedCustomer.ExternID);

			return billingResult;
		}

		return FindCustomerByExistingOrContact(orderCustomerData, graph);
	}

	/// <summary>
	/// Resolves a company customer for an order using external and local IDs.
	/// </summary>
	/// <param name="externID">The external company ID.</param>
	/// <param name="companyLocalID">The local company note ID.</param>
	/// <param name="contactLocalID">The local contact note ID.</param>
	/// <param name="graph">The PXGraph context.</param>
	/// <returns>
	/// A <see cref="PXResult{Customer, Address, Contact}"/> containing the resolved company customer, address, and contact.
	/// </returns>
	/// <exception cref="PXException">Thrown if the company is not synchronized.</exception>
	public PXResult<Customer, Address, Contact> ResolveCompanyByCompanyAndContactId(string externID, Guid? companyLocalID, Guid? contactLocalID, PXGraph graph)
	{
		if (graph == null)
			throw new ArgumentNullException(nameof(graph));

		var billingResult = PXSelectJoin<Customer,
						LeftJoin<Address, On<Customer.defBillAddressID, Equal<Address.addressID>>,
						LeftJoin<Contact, On<Customer.bAccountID, Equal<Contact.bAccountID>>>>,
						Where<Customer.noteID, Equal<Required<Customer.noteID>>,
							And<Contact.noteID, Equal<Required<Contact.noteID>>,
							And<Customer.customerCategory, Equal<Required<Customer.customerCategory>>>>>>.
							Select(graph, companyLocalID, contactLocalID, BCCustomerCategoryAttribute.OrganizationValue).AsEnumerable().
							Cast<PXResult<Customer, Address, Contact>>().FirstOrDefault();

		Customer customer = billingResult?.GetItem<Customer>();
		if (customer == null)
			throw new PXException(PXMessages.LocalizeFormatNoPrefixNLA(BCMessages.CompanyNotSyncronized, externID));

		return billingResult;
	}

	/// <summary>
	/// Gets a location by its local note ID.
	/// </summary>
	/// <param name="locationLocalID">The local note ID of the location.</param>
	/// <param name="graph">The PXGraph context.</param>
	/// <returns>
	/// A <see cref="PXResult{Location, Address, Contact}"/> containing the location, address, and contact.
	/// </returns>
	public PXResult<Location, Address, Contact> GetLocationByID(Guid? locationLocalID, PXGraph graph)
	{
		if (graph == null)
			throw new ArgumentNullException(nameof(graph));

		return PXSelectJoin<Location,
				LeftJoin<Address, On<Location.defAddressID, Equal<Address.addressID>>,
				LeftJoin<Contact, On<Location.defContactID, Equal<Contact.contactID>>>>,
				Where<Location.noteID, Equal<Required<Location.noteID>>>>
			.Select(graph, locationLocalID)
			.Cast<PXResult<Location, Address, Contact>>().FirstOrDefault();
	}

	/// <summary>
	/// Finds a customer by an existing order or by contact information from the order data.
	/// </summary>
	/// <param name="orderCustomerData">The customer data in order.</param>
	/// <param name="graph">The PXGraph context.</param>
	/// <returns>
	/// A <see cref="PXResult{Customer, Address, Contact}"/> containing the customer, address, and contact, or <c>null</c> if not found.
	/// </returns>
	public PXResult<Customer, Address, Contact> FindCustomerByExistingOrContact(OrderCustomerData orderCustomerData, PXGraph graph)
	{
		if (orderCustomerData == null)
			throw new ArgumentNullException(nameof(orderCustomerData));

		if (graph == null)
			throw new ArgumentNullException(nameof(graph));
		Customer customer = null;
		PXResult<Customer, Address, Contact> billingResult = null;

		if (!string.IsNullOrEmpty(orderCustomerData.ERPCustomerID))
		{
			billingResult = GetCustomerById(orderCustomerData.ERPCustomerID, graph);
			customer = billingResult?.GetItem<Customer>();
		}

		if (customer == null && !string.IsNullOrEmpty(orderCustomerData.Email))
		{
			billingResult = GetCustomerByEmail(orderCustomerData.Email, graph);
			customer = billingResult?.GetItem<Customer>();
		}

		if (customer == null && !string.IsNullOrEmpty(orderCustomerData.Phone))
		{
			billingResult = GetCustomerByPhone(orderCustomerData.Phone, graph);
			customer = billingResult?.GetItem<Customer>();
		}

		return billingResult;
	}

	/// <summary>
	/// Gets a customer by their account code (ID).
	/// </summary>
	/// <param name="customerId">The customer account code.</param>
	/// <param name="graph">The PXGraph context.</param>
	/// <returns>
	/// A <see cref="PXResult{Customer, Address, Contact}"/> containing the customer, address, and contact, or <c>null</c> if not found.
	/// </returns>
	public PXResult<Customer, Address, Contact> GetCustomerById(string customerId, PXGraph graph)
	{
		if (graph == null)
			throw new ArgumentNullException(nameof(graph));

		return PXSelectJoin<Customer,
					  LeftJoin<Contact, On<Customer.defBillContactID, Equal<Contact.contactID>>,
					  LeftJoin<Address, On<Customer.defBillAddressID, Equal<Address.addressID>>>>,
					  Where<Customer.acctCD, Equal<Required<Customer.acctCD>>>>.
					   Select(graph, customerId).
					   Cast<PXResult<Customer, Address, Contact>>().FirstOrDefault();
	}

	/// <summary>
	/// Gets a customer by their email address.
	/// </summary>
	/// <param name="email">The email address.</param>
	/// <param name="graph">The PXGraph context.</param>
	/// <returns>
	/// A <see cref="PXResult{Customer, Address, Contact}"/> containing the customer, address, and contact, or <c>null</c> if not found.
	/// </returns>
	public PXResult<Customer, Address, Contact> GetCustomerByEmail(string email, PXGraph graph)
	{
		if (graph == null)
			throw new ArgumentNullException(nameof(graph));

		return PXSelectJoin<Customer,
					  LeftJoin<Contact, On<Customer.defBillContactID, Equal<Contact.contactID>>,
					  LeftJoin<Address, On<Customer.defBillAddressID, Equal<Address.addressID>>>>,
					  Where<Contact.eMail, Equal<Required<Contact.eMail>>>>.
					  Select(graph, email).
					  Cast<PXResult<Customer, Address, Contact>>().FirstOrDefault();
	}

	/// <summary>
	/// Gets a customer by their phone number.
	/// </summary>
	/// <param name="phone">The phone number.</param>
	/// <param name="graph">The PXGraph context.</param>
	/// <returns>
	/// A <see cref="PXResult{Customer, Address, Contact}"/> containing the customer, address, and contact, or <c>null</c> if not found.
	/// </returns>
	public PXResult<Customer, Address, Contact> GetCustomerByPhone(string phone, PXGraph graph)
	{
		if (graph == null)
			throw new ArgumentNullException(nameof(graph));

		return PXSelectJoin<Customer,
					  LeftJoin<Contact, On<Customer.defBillContactID, Equal<Contact.contactID>>,
					  LeftJoin<Address, On<Customer.defBillAddressID, Equal<Address.addressID>>>>,
					  Where<Contact.phone1, Equal<Required<Contact.phone1>>,
						Or<Contact.phone2, Equal<Required<Contact.phone2>>>>>.
					  Select(graph, phone, phone).
					  Cast<PXResult<Customer, Address, Contact>>().FirstOrDefault();
	}
}
