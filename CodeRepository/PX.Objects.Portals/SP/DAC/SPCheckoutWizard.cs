using System;

using PX.Data;
using PX.Data.BQL;
using PX.Objects.Common.Attributes;
using PX.Objects.CS;
using PX.Objects.SO;


namespace PX.Objects.Portals.SP.DAC
{
	public enum SPCheckoutWizardStep
	{
		FillingCustomerLocation = 10,
		FillingShippingAddress = 20,
		FillingBillingAddress = 30,
		FillingShippingInformation = 40,
		FillingPaymentMethod = 50,
		Filled = 100,
	}

	[PXHidden]
	[Serializable]
	public class SPCheckoutWizard : PXBqlTable, IBqlTable
	{
		#region CurrentStep
		public abstract class currentStep : IBqlField { }

		public virtual SPCheckoutWizardStep? CurrentStep { get; set; }
		#endregion

		#region ChangeRequested
		public abstract class changeRequested : BqlBool.Field<changeRequested> { }

		public virtual bool? EditingMode { get; set; }
		#endregion
	}

	[PXHidden]
	[Serializable]
	public class SPAddressSectionData : PXBqlTable, IBqlTable
	{
		#region IsEdited
		public abstract class isEdited : BqlBool.Field<isEdited> { }

		[PXBool]
		public virtual bool? IsEdited { get; set; }
		#endregion

		#region OrderType
		public abstract class orderType : BqlString.Field<orderType> { }

		[PXString]
		public virtual string OrderType { get; set; }
		#endregion

		#region OrderNbr
		public abstract class orderNbr : BqlString.Field<orderNbr> { }

		[PXString]
		public virtual string OrderNbr { get; set; }
		#endregion

		#region Contact
		public abstract class contact : BqlString.Field<contact> { }

		[PXString]
		[PXUIField(DisplayName = "", Visibility = PXUIVisibility.SelectorVisible, IsReadOnly = true)]
		public virtual string Contact { get; set; }
		#endregion

		#region Address
		public abstract class address : BqlString.Field<address> { }

		[PXString]
		[PXUIField(DisplayName = "", Visibility = PXUIVisibility.SelectorVisible, IsReadOnly = true)]
		public virtual string Address { get; set; }
		#endregion
	}

	[Serializable]
	[PXBreakInheritance]
	[PXHidden]
	public class SPShippingAddressSection : SPAddressSectionData
	{
		public abstract new class orderType : BqlString.Field<orderType> { }
		public abstract new class orderNbr : BqlString.Field<orderNbr> { }
	}

	[PXHidden]
	[Serializable]
	[PXBreakInheritance]
	public class SPShippingAddress : SPAddressSectionData
	{
		public abstract new class orderType : BqlString.Field<orderType> { }
		public abstract new class orderNbr : BqlString.Field<orderNbr> { }
	}

	[PXHidden]
	[Serializable]
	[PXBreakInheritance]
	public class SPLocationShippingAddress : SPShippingAddress
	{
	}

	[Serializable]
	[PXBreakInheritance]
	[PXHidden]
	public class SPBillingAddressSection : SPAddressSectionData
	{
		#region SameAsShippingLabel
		public abstract class sameAsShippingLabel : BqlString.Field<sameAsShippingLabel> { }

		[PXString]
		[PXUIField(DisplayName = "Same as Shipping Address", Visibility = PXUIVisibility.Visible, Visible = true, IsReadOnly = true, Enabled = true)]
		public virtual string SameAsShippingLabel { get; set; }
		#endregion

		#region SameAsShipping
		public abstract class sameAsShipping : BqlBool.Field<sameAsShipping> { }

		[PXBool]
		[PXUIField(DisplayName = "Same as Shipping Address", Visibility = PXUIVisibility.Visible, Visible = true, IsReadOnly = false, Enabled = true)]
		public virtual bool? SameAsShipping { get; set; }
		#endregion

		public abstract new class orderType : BqlString.Field<orderType> { }
		public abstract new class orderNbr : BqlString.Field<orderNbr> { }
	}

	[PXHidden]
	[Serializable]
	[PXBreakInheritance]
	public class SPBillingAddress : SPAddressSectionData
	{
	}

	[PXHidden]
	[Serializable]
	[PXBreakInheritance]
	public class SPLocationBillingAddress : SPBillingAddress
	{
	}

	[PXHidden]
	[Serializable]
	public class SPPaymentMethodSection : PXBqlTable, IBqlTable
	{
		//#region PMInstanceID
		//public abstract class pMInstanceID : PX.Data.BQL.BqlInt.Field<pMInstanceID> { }

		//[PXDBInt()]
		//public virtual Int32? PMInstanceID { get; set; }
		//#endregion

		#region Descr
		public abstract class descr : BqlString.Field<descr> { }

		[PXString]
		[PXUIField(DisplayName = "", Visibility = PXUIVisibility.SelectorVisible, IsReadOnly = true)]
		public virtual string Descr { get; set; }
		#endregion

		#region ExpirationDate
		public abstract class expirationDate : BqlString.Field<expirationDate> { }

		[PXString]
		[PXUIField(DisplayName = "", Visibility = PXUIVisibility.SelectorVisible, IsReadOnly = true)]
		public virtual string ExpirationDate { get; set; }
		#endregion

		#region ProceedNoPaymentLabel
		public abstract class proceedNoPaymentLabel : BqlString.Field<proceedNoPaymentLabel> { }

		[PXString]
		[PXUIField(DisplayName = "Proceed Without Payment", Visibility = PXUIVisibility.Visible, Visible = true, IsReadOnly = true, Enabled = true)]
		public virtual string ProceedNoPaymentLabel { get; set; }
		#endregion
	}
}
