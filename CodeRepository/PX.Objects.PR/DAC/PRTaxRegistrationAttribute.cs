using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.AP;
using System;

namespace PX.Objects.PR
{
	/// <summary>
	/// Stores the values associated with the FEIN.
	/// The information will be displayed on the Tax Maintenance (PR208000) form.
	/// </summary>
	[PXCacheName(Messages.PRTaxRegistrationAttribute)]
	[Serializable]
	public class PRTaxRegistrationAttribute : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<PRTaxRegistrationAttribute>.By<taxID, settingName, taxRegistrationID>
		{
			public static PRTaxRegistrationAttribute Find(PXGraph graph, int? taxID, string settingName, int? taxRegistrationID, PKFindOptions options = PKFindOptions.None) =>
				FindBy(graph, taxID, settingName, taxRegistrationID, options);
		}
		#endregion

		#region TaxID
		/// <summary>
		/// The Tax ID.
		/// </summary>
		[PXDBInt(IsKey = true)]
		public virtual int? TaxID { get; set; }
		public abstract class taxID : PX.Data.BQL.BqlInt.Field<taxID> { }
		#endregion

		#region SettingName
		/// <summary>
		/// The setting name.
		/// </summary>
		[PXDBString(255, IsKey = true, IsUnicode = true)]
		[PXUIField(DisplayName = "Setting", Visible = false, Enabled = false)]
		public virtual string SettingName { get; set; }
		public abstract class settingName : PX.Data.BQL.BqlString.Field<settingName> { }
		#endregion
		
		#region TaxRegistrationID
		/// <summary>
		/// The Tax Registration ID.
		/// </summary>
		[PXDBString(50, IsKey = true, IsUnicode = true)]
		[PXUIField(DisplayName = "EIN")]
		[PXSelector(typeof(SearchFor<PRTaxRegistration.taxRegistrationID>))]
		public virtual String TaxRegistrationID { get; set; }
		public abstract class taxRegistrationID : PX.Data.BQL.BqlString.Field<taxRegistrationID> { }
		#endregion

		#region Value
		/// <summary>
		/// The entity value.
		/// </summary>
		[PXDBString(255, IsUnicode = true)]
		[PXUIField(DisplayName = "Value")]
		public virtual string Value { get; set; }
		public abstract class value : PX.Data.BQL.BqlString.Field<value> { }
		#endregion

		#region VendorID
		/// <summary>
		/// The Vendor ID.
		/// </summary>
		[VendorNonEmployeeActive(Visibility = PXUIVisibility.SelectorVisible, DescriptionField = typeof(Vendor.acctName), CacheGlobal = true, Filterable = true)]
		public virtual int? VendorID { get; set; }
		public abstract class vendorID : PX.Data.BQL.BqlInt.Field<vendorID> { }
		#endregion

		#region System Columns
		#region TStamp
		public abstract class tStamp : PX.Data.BQL.BqlByteArray.Field<tStamp> { }
		[PXDBTimestamp]
		public virtual byte[] TStamp { get; set; }
		#endregion
		#region CreatedByID
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }
		[PXDBCreatedByID]
		public virtual Guid? CreatedByID { get; set; }
		#endregion
		#region CreatedByScreenID
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }
		[PXDBCreatedByScreenID]
		public virtual string CreatedByScreenID { get; set; }
		#endregion
		#region CreatedDateTime
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }
		[PXDBCreatedDateTime]
		public virtual DateTime? CreatedDateTime { get; set; }
		#endregion
		#region LastModifiedByID
		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }
		[PXDBLastModifiedByID]
		public virtual Guid? LastModifiedByID { get; set; }
		#endregion
		#region LastModifiedByScreenID
		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }
		[PXDBLastModifiedByScreenID]
		public virtual string LastModifiedByScreenID { get; set; }
		#endregion
		#region LastModifiedDateTime
		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
		[PXDBLastModifiedDateTime]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		#endregion
		#endregion
	}
}
