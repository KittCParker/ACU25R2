#nullable enable

using PX.Data.ReferentialIntegrity.Attributes;
using PX.Data;
using System;
using PX.Commerce.Core;
using PX.Objects.CS;

namespace PX.Commerce.Objects;

/// <summary>
/// BCPaymentTerms Mapping
/// </summary>
[Serializable]
[PXCacheName("BCPaymentTermsMapping")]
public class BCPaymentTermsMapping : PXBqlTable, IBqlTable
{
	#region Keys

	public class PK : PrimaryKeyOf<BCPaymentTermsMapping>.By<BCPaymentTermsMapping.bindingID, BCPaymentTermsMapping.paymentTermsMappingID>
	{
		public static BCPaymentTermsMapping Find(PXGraph graph, int? bindingID, int? paymentTermsMappingID) => FindBy(graph, bindingID, paymentTermsMappingID);
	}

	public static class FK
	{
		public class Binding : BCBinding.BindingIndex.ForeignKeyOf<BCPaymentTermsMapping>.By<bindingID> { }
	}
	#endregion

	#region BindingID
	/// <summary>
	/// The primary key and identity of the related <see cref="BCBinding"/>.
	/// </summary>
	// Acuminator disable once PX1055 DacKeyFieldsWithIdentityKeyField [Such PK is needed for good SQL performance]
	[PXDBInt(IsKey = true)]
	[PXParent(typeof(Select<BCBinding,
		Where<BCBinding.bindingID, Equal<Current<BCPaymentTermsMapping.bindingID>>>>))]
	[PXDBDefault(typeof(BCBinding.bindingID))]
	public virtual int? BindingID { get; set; }
	/// <inheritdoc cref="BindingID"/>
	public abstract class bindingID : PX.Data.BQL.BqlInt.Field<bindingID> { }
	#endregion

	#region PaymentTermsMappingID
	/// <summary>
	/// The record identity.
	/// </summary>
	// Acuminator disable once PX1055 DacKeyFieldsWithIdentityKeyField [Such PK is needed for good SQL performance]
	[PXDBIdentity(IsKey = true)]
	public int? PaymentTermsMappingID { get; set; }
	/// <inheritdoc cref="PaymentTermsMappingID"/>
	public abstract class paymentTermsMappingID : PX.Data.BQL.BqlInt.Field<paymentTermsMappingID> { }
	#endregion

	#region ExternPaymentTermsID
	/// <summary>
	/// The extern PaymentTerms ID
	/// </summary>
	[PXDBString(50)]
	[PXDBDefault(PersistingCheck = PXPersistingCheck.NullOrBlank)]
	public string? ExternPaymentTermsID { get; set; }
	/// <inheritdoc cref="ExternPaymentTermsID"/>
	public abstract class externPaymentTermsID : PX.Data.BQL.BqlString.Field<externPaymentTermsID> { }
	#endregion

	#region PaymentTermsName
	/// <summary>
	/// The payment terms name
	/// </summary>
	[PXDBString(100)]
	[PXUIField(DisplayName = "Payment Terms Name",IsReadOnly = true)]
	[PXDefault(PersistingCheck = PXPersistingCheck.NullOrBlank)]
	public string? PaymentTermsName { get; set; }
	/// <inheritdoc cref="PaymentTermsName"/>
	public abstract class paymentTermsName : PX.Data.BQL.BqlString.Field<paymentTermsName> { }
	#endregion

	#region PaymentTermsType
	/// <summary>
	/// The payment terms type
	/// </summary>
	[PXDBString(50)]
	[PXUIField(DisplayName = "Payment Terms Type", IsReadOnly = true)]
	[PXDefault(PersistingCheck = PXPersistingCheck.NullOrBlank)]
	public string? PaymentTermsType { get; set; }
	/// <inheritdoc cref="PaymentTermsType"/>
	public abstract class paymentTermsType : PX.Data.BQL.BqlString.Field<paymentTermsType> { }
	#endregion

	#region CreditTermsID
	/// <summary>
	/// The ERP Credit Terms ID
	/// </summary>
	[PXDBString(10, IsUnicode = true)]
	[PXUIField(DisplayName = "ERP Credit Terms")]
	[PXSelector(typeof(Search<Terms.termsID>),
		SubstituteKey = typeof(Terms.termsID),
		DescriptionField = typeof(Terms.descr))]
	public virtual string? TermsID { get; set; }
	/// <inheritdoc cref="TermsID"/>
	public abstract class termsID : PX.Data.BQL.BqlString.Field<termsID> { }
	#endregion

	#region Active
	/// <summary>
	/// Defines if the Payment Terms mapping is active or not.
	/// </summary>
	[PXDBBool]
	[PXDefault(true)]
	public bool? Active { get; set; }
	/// <inheritdoc cref="Active"/>
	public abstract class active : PX.Data.BQL.BqlBool.Field<active> { }
	#endregion
}
