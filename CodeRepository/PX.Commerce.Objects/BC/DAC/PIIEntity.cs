using PX.Data;
using System;
using System.Collections.Generic;

namespace PX.Commerce.Objects
{
	[Serializable]
	[PXHidden]
	public partial class PIIEntity : PXBqlTable, IBqlTable
	{
		public abstract class selected : PX.Data.BQL.BqlBool.Field<selected> { }

		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Selected")]
		public virtual bool? Selected { get; set; }

		[PXUIField(DisplayName = "Doc. Type", Enabled = false)]
		[PXDefault]
		[PXString(IsKey = true)]
		public virtual string Type { get; set; } // ordertype or Invoice

		[PXUIField(DisplayName = "Ref. Nbr.", Enabled = false)]
		[PXDefault]
		[PXString(IsKey = true)]
		public virtual string Reference { get; set; } //orderNbr or Invoice Ref Nbr

		[PIIMasterEntityAttribute]
		[PXUIField(DisplayName = "Entity", Enabled = false)]
		[PXDefault]
		[PXString(IsKey = true)]
		public virtual String MasterEntityType { get; set; }

		#region Ship To Fields

		[PXString]
		[PXUIField(DisplayName = "Ship-To Account Name")]
		public virtual String ShipToCompanyName { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Ship-To Attention", Visible = false)]
		public virtual String ShipToAttention { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Ship-To Email")]
		public virtual String ShipToEmail { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Ship-To Phone 1")]
		public virtual String ShipToPhone1 { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Ship-To Address Line 1")]
		public virtual String ShipToAddressLine1 { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Ship-To Address Line 2", Visible = false)]
		public virtual String ShipToAddressLine2 { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Ship-To City")]
		public virtual String ShipToCity { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Ship-To State")]
		public virtual String ShipToState { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Ship-To Country")]
		public virtual String ShipToCountry { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Ship-To Postal Code")]
		public virtual String ShipToPostalCode { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Ship-To Department")]
		public virtual String ShipToDepartment { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Ship-To Subdepartment")]
		public virtual String ShipToSubDepartment { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Ship-To Street Name")]
		public virtual String ShipToStreetName { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Ship-To Building Number")]
		public virtual String ShipToBuildingNumber { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Ship-To Building Name")]
		public virtual String ShipToBuildingName { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Ship-To Floor")]
		public virtual String ShipToFloor { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Ship-To Unit Number")]
		public virtual String ShipToUnitNumber { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Ship-To Town Location Name")]
		public virtual String ShipToTownLocationName { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Ship-To District Name")]
		public virtual String ShipToDistrictName { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Ship-To Room")]
		public virtual String ShipToRoom { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Ship-To Post Box")]
		public virtual String ShipToPostBox { get; set; }

		#endregion

		#region Bill To Fields

		[PXString]
		[PXUIField(DisplayName = "Bill-To Account Name")]
		public virtual String BillToCompanyName { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Bill-To Attention", Visible = false)]
		public virtual String BillToAttention { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Bill-To Email")]
		public virtual String BillToEmail { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Bill-To Phone 1")]
		public virtual String BillToPhone1 { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Bill-To Address Line 1")]
		public virtual String BillToAddressLine1 { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Bill-To Address Line 2", Visible = false)]
		public virtual String BillToAddressLine2 { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Bill-To City")]
		public virtual String BillToCity { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Bill-To State")]
		public virtual String BillToState { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Bill-To Country")]
		public virtual String BillToCountry { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Bill-To Postal Code")]
		public virtual String BillToPostalCode { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Bill-To Department")]
		public virtual String BillToDepartment { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Bill-To Subdepartment")]
		public virtual String BillToSubDepartment { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Bill-To Street Name")]
		public virtual String BillToStreetName { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Bill-To Building Number")]
		public virtual String BillToBuildingNumber { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Bill-To Building Name")]
		public virtual String BillToBuildingName { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Bill-To Floor")]
		public virtual String BillToFloor { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Bill-To Unit Number")]
		public virtual String BillToUnitNumber { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Bill-To Town Location Name")]
		public virtual String BillToTownLocationName { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Bill-To District Name")]
		public virtual String BillToDistrictName { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Bill-To Room")]
		public virtual String BillToRoom { get; set; }

		[PXString]
		[PXUIField(DisplayName = "Bill-To Post Box")]
		public virtual String BillToPostBox { get; set; }

		#endregion

		[PXBool]
		[PXUIField(DisplayName = "Pseudonymized", Visible = false)]
		public virtual bool? Pseudonymized { get; set; }

		[PXGuid]
		public virtual Guid? NoteID { get; set; }

		[PXInt]
		public virtual int? BillingAddressID { get; set; }

		[PXInt]
		public virtual int? ShippingAddressID { get; set; }

		[PXInt]
		public virtual int? BillingContactID { get; set; }

		[PXInt]
		public virtual int? ShippingContactID { get; set; }

		public virtual List<PIIEntityShipment> Shipments { get; set; }
	}
}
