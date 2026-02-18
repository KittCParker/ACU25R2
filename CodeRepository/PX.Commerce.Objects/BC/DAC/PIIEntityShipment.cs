#nullable enable

using PX.Data;
using System;

namespace PX.Commerce.Objects;

public class PIIEntityShipment
{
	[PXString]
	public virtual String ShipmentNbr { get; set; }

	[PXGuid]
	public virtual Guid? ShippingNoteID { get; set; }

	[PXInt]
	public virtual int? ShippingAddressID { get; set; }

	[PXInt]
	public virtual int? ShippingContactID { get; set; }

	[PXString]
	public virtual String ShipToCompanyName { get; set; }

	[PXString]
	public virtual String ShipToAttention { get; set; }

	[PXString]
	public virtual String ShipToEmail { get; set; }

	[PXString]
	public virtual String ShipToPhone1 { get; set; }

	[PXString]
	public virtual String ShipToAddressLine1 { get; set; }

	[PXString]
	public virtual String ShipToAddressLine2 { get; set; }

	[PXString]
	public virtual String ShipToCity { get; set; }

	[PXString]
	public virtual String ShipToState { get; set; }

	[PXString]
	public virtual String ShipToCountry { get; set; }

	[PXString]
	public virtual String ShipToPostalCode { get; set; }
}
