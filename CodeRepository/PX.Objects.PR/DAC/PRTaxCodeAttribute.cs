using PX.Data;
using PX.Data.BQL;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Payroll.Data;
using System;

namespace PX.Objects.PR
{
	/// <summary>
	/// Stores the tax settings information for each tax at the company level.
	/// The information will be displayed on the Tax Maintenance (PR208000) form.
	/// </summary>
	[PXCacheName(Messages.PRTaxCodeAttribute)]
	[Serializable]
	public class PRTaxCodeAttribute : PXBqlTable, IBqlTable, IPRSetting, IStateSpecific, IEncryptedAttribute
	{
		#region Keys
		public class PK : PrimaryKeyOf<PRTaxCodeAttribute>.By<taxID, settingName>
		{
			public static PRTaxCodeAttribute Find(PXGraph graph, int? taxID, string settingName, PKFindOptions options = PKFindOptions.None) =>
				FindBy(graph, taxID, settingName, options);
		}

		public static class FK
		{
			public class TaxCode : PRTaxCode.PK.ForeignKeyOf<PRTaxCodeAttribute>.By<taxID> { }
		}
		#endregion

		#region TaxID
		public abstract class taxID : PX.Data.BQL.BqlInt.Field<taxID> { }
		[PXDBInt(IsKey = true)]
		[PXDBDefault(typeof(PRTaxCode.taxID))]
		[PXParent(
			typeof(Select<PRTaxCode, Where<PRTaxCode.taxID, Equal<Current<PRTaxCodeAttribute.taxID>>>>),
			UseCurrent = true)]
		public virtual int? TaxID { get; set; }
		#endregion
		#region TypeName
		public abstract class typeName : PX.Data.BQL.BqlString.Field<typeName> { }
		[PXDBString(50, IsUnicode = true)]
		[PXUIField(DisplayName = "Type", Visible = false, Enabled = false)]
		public virtual string TypeName { get; set; }
		#endregion
		#region SettingName
		public abstract class settingName : PX.Data.BQL.BqlString.Field<settingName> { }
		[PXDBString(255, IsKey = true, IsUnicode = true)]
		[PXDefault()]
		[PXUIField(DisplayName = "Setting", Visible = false, Enabled = false)]
		public virtual string SettingName { get; set; }
		#endregion
		#region Description
		public abstract class description : PX.Data.BQL.BqlString.Field<description> { }
		[PXString(60, IsUnicode = true)]
		[PXUIField(DisplayName = "Description", Enabled = false, Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string Description { get; set; }
		#endregion
		#region IsEncryptionRequired
		public abstract class isEncryptionRequired : PX.Data.BQL.BqlBool.Field<isEncryptionRequired> { }
		/// <summary>
		/// Indicates (if set to <see langword="true" />) that the encryption is required.
		/// </summary>
		[PXBool]
		public virtual bool? IsEncryptionRequired { get; set; }
		#endregion
		#region CanadaReportMapping
		public abstract class canadaReportMapping : PX.Data.BQL.BqlInt.Field<canadaReportMapping> { }
		[PXDBInt]
		[PXUIField(Visible = false)]
		public virtual int? CanadaReportMapping { get; set; }
		#endregion
		#region IsEncrypted
		public abstract class isEncrypted : PX.Data.BQL.BqlBool.Field<isEncrypted> { }
		/// <summary>
		/// Indicates (if set to <see langword="true" />) that the information is encrypted.
		/// </summary>
		[PXBool]
		public virtual bool? IsEncrypted { get; set; }
		#endregion
		#region Value
		public abstract class value : PX.Data.BQL.BqlString.Field<value> { }
		[PXDBString(255, IsUnicode = true)]
		[PXUIField(DisplayName = "Default Value")]
		public virtual string Value { get; set; }
		#endregion
		#region AllowOverride
		public abstract class allowOverride : PX.Data.BQL.BqlBool.Field<allowOverride> { }
		[PXBool]
		public virtual bool? AllowOverride { get; set; }
		#endregion
		#region SettingLevel
		public abstract class settingLevel : PX.Data.BQL.BqlString.Field<settingLevel> { }
		/// <summary>
		/// The setting level.
		/// </summary>
		/// <value>
		/// The field can have one of the values described in <see cref="SettingLevel.ListAttribute"/>.
		/// </value>
		[PXDBString(1, IsFixed = true)]
		[PXUIField(DisplayName = "Setting Level")]
		[PXDefault(typeof(SettingLevel.global))]
		[SettingLevel.List]
		public virtual string SettingLevel { get; set; }
		#endregion
		#region SortOrder
		public abstract class sortOrder : PX.Data.BQL.BqlInt.Field<sortOrder> { }
		[PXDBInt]
		[PXUIField(DisplayName = "Sort Order")]
		public virtual int? SortOrder { get; set; }
		#endregion
		#region Required
		public abstract class required : PX.Data.BQL.BqlBool.Field<required> { }
		[PXDBBool()]
		[PXDefault(false)]
		[PXUIField(DisplayName = "Required")]
		public virtual bool? Required { get; set; }
		#endregion
		#region UseDefault
		public abstract class useDefault : PX.Data.BQL.BqlString.Field<useDefault> { }
		[PXBool]
		public virtual bool? UseDefault { get; set; }
		#endregion
		#region AatrixMapping
		public abstract class aatrixMapping : PX.Data.BQL.BqlInt.Field<aatrixMapping> { }
		[PXDBInt]
		[PXUIField(Visible = false)]
		public virtual int? AatrixMapping { get; set; }
		#endregion
		#region AdditionalInformation
		[PXDBString(2048, IsUnicode = true)]
		[PXUIField(DisplayName = "Additional Information", Enabled = false)]
		public virtual string AdditionalInformation { get; set; }
		public abstract class additionalInformation : PX.Data.BQL.BqlString.Field<additionalInformation> { }
		#endregion
		#region FormBox
		[PXDBString(255, IsUnicode = true)]
		[PXUIField(DisplayName = "Form/Box", Enabled = false)]
		public virtual string FormBox { get; set; }
		public abstract class formBox : PX.Data.BQL.BqlString.Field<formBox> { }
		#endregion
		#region State
		[PXString(3, IsUnicode = true)]
		[TaxAttributeState]
		public virtual string State { get; set; }
		public abstract class state : PX.Data.BQL.BqlString.Field<state> { }
		#endregion
		#region NoteID
		[PXNote]
		public virtual Guid? NoteID { get; set; }
		public abstract class noteID : IBqlField { }
		#endregion
		#region ErrorLevel
		public abstract class errorLevel : PX.Data.BQL.BqlInt.Field<errorLevel> { }
		[PXInt]
		[PXFormula(null, typeof(MaxCalc<PRTaxCode.errorLevel>))]
		[PXUnboundDefault((int)PXErrorLevel.Undefined)]
		public virtual int? ErrorLevel { get; set; }
		#endregion
		#region SettingLevelEnabled
		public abstract class settingLevelEnabled : BqlBool.Field<settingLevelEnabled> { }
		/// <summary>
		/// A boolean value that specifies (if set to <see langword="true" />) that the Configure Tax Settings action should be enabled.
		/// </summary>
		[PXBool]
		[PXUIField(DisplayName = "Setting Level Enabled", Visible = false, Visibility = PXUIVisibility.Invisible)]
		[PXFormula(typeof(PRTaxCodeAttribute.settingLevel.IsNotEqual<SettingLevel.global>))]
		public virtual bool? SettingLevelEnabled { get; set; }
		#endregion
		#region IsEmployeeSpecific
		public abstract class isEmployeeSpecific : PX.Data.BQL.BqlBool.Field<isEmployeeSpecific> { }
		/// <summary>
		/// A boolean value that specifies (if set to <see langword="true" />) that the setting is employee specific.
		/// </summary>
		[PXBool]
		[PXUnboundDefault(false)]
		public virtual bool? IsEmployeeSpecific { get; set; }
		#endregion
		#region FEINDisplaySetting
		public abstract class fEINDisplaySetting : PX.Data.BQL.BqlInt.Field<fEINDisplaySetting> { }
		/// <summary>
		/// The FEIN display setting.
		/// </summary>
		[PXDBInt]
		[PXDefault(0)]
		public virtual int? FEINDisplaySetting { get; set; }
		#endregion
		#region IsTaxAgency
		public abstract class isTaxAgency : PX.Data.BQL.BqlBool.Field<isTaxAgency> { }
		/// <summary>
		/// A boolean value that specifies (if set to <see langword="true" />) that it's a Tax Agency setting.
		/// </summary>
		[PXDBBool]
		[PXDefault(false)]
		public virtual bool? IsTaxAgency { get; set; }
		#endregion

		public bool? UsedForTaxCalculation { get => true; set { } }

		#region System Columns
		#region TStamp
		public class tStamp : IBqlField { }
		[PXDBTimestamp()]
		public byte[] TStamp { get; set; }
		#endregion
		#region CreatedByID
		public class createdByID : IBqlField { }
		[PXDBCreatedByID()]
		public Guid? CreatedByID { get; set; }
		#endregion
		#region CreatedByScreenID
		public class createdByScreenID : IBqlField { }
		[PXDBCreatedByScreenID()]
		public string CreatedByScreenID { get; set; }
		#endregion
		#region CreatedDateTime
		public class createdDateTime : IBqlField { }
		[PXDBCreatedDateTime()]
		public DateTime? CreatedDateTime { get; set; }
		#endregion
		#region LastModifiedByID
		public class lastModifiedByID : IBqlField { }
		[PXDBLastModifiedByID()]
		public Guid? LastModifiedByID { get; set; }
		#endregion
		#region LastModifiedByScreenID
		public class lastModifiedByScreenID : IBqlField { }
		[PXDBLastModifiedByScreenID()]
		public string LastModifiedByScreenID { get; set; }
		#endregion
		#region LastModifiedDateTime
		public class lastModifiedDateTime : IBqlField { }
		[PXDBLastModifiedDateTime()]
		public DateTime? LastModifiedDateTime { get; set; }
		#endregion
		#endregion
	}
}

