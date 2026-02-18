using PX.Data;

namespace PX.Commerce.Objects
{
	/// <summary>
	///  DAC Extension of Contact to add additional properties.
	/// </summary>
	[PXHidden]
    public class Contact2 : PX.Objects.CR.Contact
    {
		/// <summary>
		/// <inheritdoc cref="PX.Objects.CR.Contact.contactID"/>
		/// </summary>
		public new abstract class contactID : PX.Data.BQL.BqlInt.Field<contactID> { }

		/// <summary>
		/// <inheritdoc cref="PX.Objects.CR.Contact.bAccountID"/>
		/// </summary>
		public new abstract class bAccountID : PX.Data.BQL.BqlInt.Field<bAccountID> { }
    }
}
