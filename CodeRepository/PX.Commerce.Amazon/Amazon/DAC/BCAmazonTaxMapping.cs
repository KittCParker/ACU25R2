#nullable enable

using System;
using PX.Commerce.Core;
using PX.Data;
using PX.Data.BQL;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.CS;
using PX.Objects.TX;

namespace PX.Commerce.Amazon;

/// <summary>
/// Amazon Tax settings
/// </summary>
[Serializable]
[PXCacheName("BCAmazonTaxMapping")]
public class BCAmazonTaxMapping : PXBqlTable, IBqlTable
{
	public class PK : PrimaryKeyOf<BCAmazonTaxMapping>.By<bindingID, taxMappingID>
	{
		public static BCAmazonTaxMapping Find(PXGraph graph, int? bindingID, int? taxMappingID)
						=> FindBy(graph, bindingID, taxMappingID);
	}

	public static class FK
	{
		public class Binding : BCBinding.BindingIndex.ForeignKeyOf<BCAmazonTaxMapping>.By<bindingID> { }

		public class TaxZone : PX.Objects.TX.TaxZone.PK.ForeignKeyOf<BCAmazonTaxMapping>.By<taxZoneID> { }

		public class Tax : PX.Objects.TX.Tax.PK.ForeignKeyOf<BCAmazonTaxMapping>.By<taxID> { }
	}

	#region BindingID
	/// <summary>
	/// The primary key and identity of the related <see cref="BCBinding"/>.
	/// </summary>
	// Acuminator disable once PX1055 DacKeyFieldsWithIdentityKeyField [Such PK is needed for good SQL performance]
	[PXDBInt(IsKey = true)]
	[PXParent(typeof(FK.Binding))]
	[PXDBDefault(typeof(BCBinding.bindingID))]
	public virtual int? BindingID { get; set; }
	/// <inheritdoc cref="BindingID"/>
	public abstract class bindingID : PX.Data.BQL.BqlInt.Field<bindingID> { }
	#endregion

	#region TaxMappingID
	/// <summary>
	/// The identity of this record.
	/// </summary>
	// Acuminator disable once PX1055 DacKeyFieldsWithIdentityKeyField [Such PK is needed for good SQL performance]
	[PXDBIdentity(IsKey = true)]
	public int? TaxMappingID { get; set; }
	/// <inheritdoc cref="TaxMappingID"/>
	public abstract class taxMappingID : PX.Data.BQL.BqlInt.Field<taxMappingID> { }
	#endregion

	#region Active
	/// <summary>
	/// Defines if the tax mapping is active or not.
	/// </summary>
	[PXDBBool]
	[PXDefault(true)]
	[PXUIField(DisplayName = "Active")]
	public bool? Active { get; set; }

	/// <inheritdoc cref="Active"/>
	public abstract class active : BqlBool.Field<active> { }
	#endregion

	#region Default
	/// <summary>
	/// Defines if the tax mapping is default or not.
	/// </summary>
	[PXDBBool]
	[PXUIField(DisplayName = "Default")]
	[PXDefault(false)]
	public bool? IsDefault { get; set; }

	/// <inheritdoc cref="IsDefault"/>
	public abstract class isDefault : BqlBool.Field<isDefault> { }
	#endregion

	#region TaxZoneID
	/// <summary>
	/// Tax zone that should be used for the taxes synchronization if the tax zone cannot be resolved by Acumatica ERP logic.
	/// </summary>
	[PXDBString]
	[PXUIField(DisplayName = "Tax Zone")]
	[PXSelector(typeof(Search<TaxZone.taxZoneID>))]
	[PXDefault]
	public virtual string? TaxZoneID { get; set; }

	///<inheritdoc cref="TaxZoneID" />
	public abstract class taxZoneID : PX.Data.BQL.BqlString.Field<taxZoneID> { }
	#endregion

	#region TaxID  
	/// <summary>  
	/// The tax ID that the system will use to import taxes during the order import.  
	/// </summary>  
	[PXDBString()]
	[PXUIField(DisplayName = "Tax ID")]
	[PXSelector(typeof(Search2<Tax.taxID,
							InnerJoin<TaxZoneDet, On<Tax.taxID, Equal<TaxZoneDet.taxID>>>,
							 Where<TaxZoneDet.taxZoneID, Equal<Current<taxZoneID>>>>),
						typeof(Tax.taxID)
						, typeof(Tax.descr))]
	[PXDefault()]
	public virtual string? TaxID { get; set; }

	///<inheritdoc cref="TaxID" />
	public abstract class taxID : PX.Data.BQL.BqlString.Field<taxID> { }
	#endregion

	#region TaxZoneBasedOn
	/// <summary>
	/// Tax zone base on
	/// </summary>
	[PXDBString(1)]
	[PXUIField(DisplayName = "Tax Zone Is Based On", Enabled = false)]
	[PXDefault(typeof(Search<TaxZone.mappingType,
						Where<TaxZone.taxZoneID, Equal<Current<taxZoneID>>>>),
					PersistingCheck = PXPersistingCheck.Nothing)]
	[MappingTypes]
	[PXFormula(typeof(Default<taxZoneID>))]
	public virtual string? TaxZoneBasedOn { get; set; }

	///<inheritdoc cref="TaxZoneBasedOn" />
	public abstract class taxZoneBasedOn : PX.Data.BQL.BqlString.Field<taxZoneBasedOn> { }
	#endregion

	#region CountryID
	/// <summary>
	/// Country ID
	/// </summary>
	[PXUIField(DisplayName = "Country", Enabled = false)]
	[PXDBString(2)]
	[PXDefault(typeof(Search<TaxZone.countryID,
						Where<TaxZone.taxZoneID, Equal<Current<taxZoneID>>>>),
					PersistingCheck = PXPersistingCheck.Nothing)]
	[PXFormula(typeof(Default<taxZoneID>))]
	public virtual string? CountryID { get; set; }

	///<inheritdoc cref="countryID" />
	public abstract class countryID : PX.Data.BQL.BqlString.Field<countryID> { }
	#endregion

	#region Audit Fields

	#region Tstamp
	/// <summary>
	/// Timestamp of the record
	/// </summary>
	[PXDBTimestamp(VerifyTimestamp = VerifyTimestampOptions.BothFromGraphAndRecord)]
	public virtual byte[] Tstamp { get; set; }

	/// <inheritdoc cref="Tstamp"/>
	public abstract class tstamp : BqlByteArray.Field<tstamp> { }
	#endregion

	#region CreatedByID
	/// <summary>
	/// The unique identifier of the user who created the record.
	/// </summary>
	[PXDBCreatedByID]
	public virtual Guid? CreatedByID { get; set; }

	/// <inheritdoc cref="CreatedByID"/>
	public abstract class createdByID : BqlGuid.Field<createdByID> { }
	#endregion

	#region CreatedByScreenID
	/// <summary>
	/// The unique identifier of the screen where the record was created.
	/// </summary>
	[PXDBCreatedByScreenID]
	[PXUIField(DisplayName = "Created At", Enabled = false, IsReadOnly = true)]
	public virtual string? CreatedByScreenID { get; set; }
	/// <inheritdoc cref="CreatedByScreenID"/>
	public abstract class createdByScreenID : BqlString.Field<createdByScreenID> { }
	#endregion

	#region CreatedDateTime
	/// <summary>
	/// The date and time when the record was created.
	/// </summary>
	[PXDBCreatedDateTime]
	[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.CreatedDateTime, Enabled = false, IsReadOnly = true)]
	public virtual DateTime? CreatedDateTime { get; set; }

	/// <inheritdoc cref="CreatedDateTime"/>
	public abstract class createdDateTime : BqlDateTime.Field<createdDateTime> { }
	#endregion

	#region LastModifiedByID
	/// <summary>
	/// The unique identifier of the user who modified the record.
	/// </summary>
	[PXDBLastModifiedByID]
	[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.LastModifiedByID, Enabled = false, IsReadOnly = true)]
	public virtual Guid? LastModifiedByID { get; set; }

	/// <inheritdoc cref="LastModifiedByID"/>
	public abstract class lastModifiedByID : BqlGuid.Field<lastModifiedByID> { }
	#endregion

	#region LastModifiedByScreenID
	/// <summary>
	/// The unique identifier of the screen where the record was modified.
	/// </summary>
	[PXDBLastModifiedByScreenID]
	[PXUIField(DisplayName = "Last Modified At", Enabled = false, IsReadOnly = true)]
	public virtual string? LastModifiedByScreenID { get; set; }


	/// <inheritdoc cref="LastModifiedByScreenID"/>
	public abstract class lastModifiedByScreenID : BqlString.Field<lastModifiedByScreenID> { }
	#endregion

	#region LastModifiedDateTime
	/// <summary>
	/// The date and time when the record was modified.
	/// </summary>
	[PXDBLastModifiedDateTime]
	[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.LastModifiedDateTime, Enabled = false, IsReadOnly = true)]
	public virtual DateTime? LastModifiedDateTime { get; set; }

	/// <inheritdoc cref="LastModifiedDateTime"/>
	public abstract class lastModifiedDateTime : BqlDateTime.Field<lastModifiedDateTime> { }
	#endregion

	#endregion
}
