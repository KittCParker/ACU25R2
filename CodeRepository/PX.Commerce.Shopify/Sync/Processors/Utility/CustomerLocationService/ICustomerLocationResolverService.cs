#nullable enable

using System;
using PX.Data;
using PX.Objects.CR;
using Address = PX.Objects.CR.Address;
using Contact = PX.Objects.CR.Contact;
using Customer = PX.Objects.AR.Customer;

namespace PX.Commerce.Shopify.Sync.Processors.Utility;

/// <summary>
/// Defines methods for resolving customer and location information for orders.
/// </summary>
public interface ICustomerLocationResolverService
{
	/// <summary>
	/// Resolves the customer for an order using mapped customer, order data, and an existing order.
	/// </summary>
	/// <param name="mappedCustomer">The mapped customer entity.</param>
	/// <param name="orderCustomerData">The customer data in Order.</param>
	/// <param name="graph">The PXGraph context.</param>
	/// <returns>
	/// A <see cref="PXResult{Customer, Address, Contact}"/> containing the resolved customer, address, and contact.
	/// </returns>
	PXResult<Customer, Address, Contact> ResolveCustomerForOrder(MappedCustomer mappedCustomer, OrderCustomerData orderCustomerData, PXGraph graph);

	/// <summary>
	/// Resolves the location for a customer based on the mapped location and customer information.
	/// </summary>
	/// <param name="mappedLocation">The mapped location entity.</param>
	/// <param name="customer">The customer entity.</param>
	/// <param name="graph">The PXGraph context.</param>
	/// <returns>
	/// A <see cref="PXResult{Location, Address, Contact}"/> containing the resolved location, address, and contact.
	/// </returns>
	PXResult<Location, Address, Contact> ResolveLocationForCustomer(MappedLocation mappedLocation, Customer customer, PXGraph graph);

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
	PXResult<Customer, Address, Contact> ResolveCompanyByCompanyAndContactId(string externID, Guid? companyLocalID, Guid? contactLocalID, PXGraph graph);

	/// <summary>
	/// Gets a location by its local note ID.
	/// </summary>
	/// <param name="locationLocalID">The local note ID of the location.</param>
	/// <param name="graph">The PXGraph context.</param>
	/// <returns>
	/// A <see cref="PXResult{Location, Address, Contact}"/> containing the location, address, and contact.
	/// </returns>
	PXResult<Location, Address, Contact> GetLocationByID(Guid? locationLocalID, PXGraph graph);

	/// <summary>
	/// Finds a customer by an existing order or by contact information from the order data.
	/// </summary>
	/// <param name="orderCustomerData">The customer data in order.</param>
	/// <param name="graph">The PXGraph context.</param>
	/// <returns>
	/// A <see cref="PXResult{Customer, Address, Contact}"/> containing the customer, address, and contact, or <c>null</c> if not found.
	/// </returns>
	PXResult<Customer, Address, Contact> FindCustomerByExistingOrContact(OrderCustomerData orderCustomerData, PXGraph graph);

	/// <summary>
	/// Gets a customer by their account code (ID).
	/// </summary>
	/// <param name="customerId">The customer account code.</param>
	/// <param name="graph">The PXGraph context.</param>
	/// <returns>
	/// A <see cref="PXResult{Customer, Address, Contact}"/> containing the customer, address, and contact, or <c>null</c> if not found.
	/// </returns>
	PXResult<Customer, Address, Contact> GetCustomerById(string customerId, PXGraph graph);

	/// <summary>
	/// Gets a customer by their email address.
	/// </summary>
	/// <param name="email">The email address.</param>
	/// <param name="graph">The PXGraph context.</param>
	/// <returns>
	/// A <see cref="PXResult{Customer, Address, Contact}"/> containing the customer, address, and contact, or <c>null</c> if not found.
	/// </returns>
	PXResult<Customer, Address, Contact> GetCustomerByEmail(string email, PXGraph graph);

	/// <summary>
	/// Gets a customer by their phone number.
	/// </summary>
	/// <param name="phone">The phone number.</param>
	/// <param name="graph">The PXGraph context.</param>
	/// <returns>
	/// A <see cref="PXResult{Customer, Address, Contact}"/> containing the customer, address, and contact, or <c>null</c> if not found.
	/// </returns>
	PXResult<Customer, Address, Contact> GetCustomerByPhone(string phone, PXGraph graph);
}
