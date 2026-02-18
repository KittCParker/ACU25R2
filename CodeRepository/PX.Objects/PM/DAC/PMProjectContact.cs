using PX.Common.Serialization;
using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.AR;
using PX.Objects.CR;
using PX.Objects.IN;
using PX.Objects.PM;
using System;
using static PX.Objects.IN.INSite;

namespace PX.Objects.PM
{
	/// <summary>
	/// Project's contact list.
	/// </summary>
	[PXSerializable]
	[PXCacheName(PM.Messages.ProjectContact)]
	public class PMProjectContact : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<PMProjectContact>.By<projectID, contactID>
		{
			public static PMProjectContact Find(PXGraph graph, int? projectID, int? contactID, PKFindOptions options = PKFindOptions.None) =>
				FindBy(graph, projectID, contactID, options);
		}
		public static class FK
		{
			public class Contact : CR.Contact.PK.ForeignKeyOf<PMProjectContact>.By<contactID> { }
		}
		#endregion

		#region IsActive
		public abstract class isActive : PX.Data.BQL.BqlBool.Field<isActive> { }

		/// <summary>
		/// Gets or sets the contact if it is active in the current project.
		/// </summary>
		[PXDBBool()]
		[PXDefault(true)]
		[PXUIField(DisplayName = "Currently Involved")]
		public virtual Boolean? IsActive
		{
			get;
			set;
		}
		#endregion

		#region ProjectID
		/// <summary>
		/// The identifier of the <see cref="PMProject">project</see> associated with the contact.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMProject.ContractID"/> field.
		/// </value>
		[PXDBDefault(typeof(PMProject.contractID))]
		[Project(IsKey = true)]
		public int? ProjectID
		{
			get;
			set;
		}
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID>
		{
		}
		#endregion

		#region BusinessAccountID
		/// <summary>
		/// Business account associated with the contact.
		/// </summary>
		[PXDBInt]
		[PXSelector(typeof(Search<BAccountR.bAccountID,
				Where<BAccountR.status, NotEqual<CustomerStatus.inactive>,
					And<Where<BAccountR.type, Equal<BAccountType.vendorType>,
						Or<BAccountR.type, Equal<BAccountType.customerType>,
						Or<BAccountR.type, Equal<BAccountType.combinedType>>>>>>>),
			typeof(BAccountR.acctCD),
			typeof(BAccountR.acctName),
			typeof(BAccountR.type),
			SubstituteKey = typeof(BAccountR.acctCD),
			DescriptionField = typeof(BAccountR.acctName))]
		[PXUIField(DisplayName = "Business Account")]
		public int? BusinessAccountID
		{
			get;
			set;
		}
		public abstract class businessAccountID : PX.Data.BQL.BqlInt.Field<businessAccountID>
		{
		}
		#endregion

		#region ContactID
		/// <summary>
		/// The identifier of the <see cref="CR.Contact"/> object linked with the current contact.
		/// </summary>
		/// <value>
		/// Corresponds to the value of the <see cref="CR.Contact.ContactID"/> field.
		/// </value>
		[PXDBInt(IsKey = true)]
		[PXDefault]
		[PXUIField(DisplayName = "Contact", Visibility = PXUIVisibility.Visible, Required = true)]
		[PXRestrictor(typeof(Where<Contact.isActive, Equal<True>>), Messages.ContactIsNotActive, SuppressVerify=true)]
		[PXSelector(typeof(Search<Contact.contactID,
				Where<Contact.contactType, In3<ContactTypesAttribute.person, ContactTypesAttribute.employee>,
					And<Where<Contact.bAccountID, Equal<Current<businessAccountID>>,
							Or<Current<businessAccountID>, IsNull>>>>>),
			SubstituteKey = typeof(Contact.contactID),
			DescriptionField = typeof(Contact.displayName),
			Filterable = true)]
		[PXForeignReference(typeof(FK.Contact))]
		public int? ContactID
		{
			get;
			set;
		}
		public abstract class contactID : PX.Data.BQL.BqlInt.Field<contactID>
		{
		}
		#endregion

		#region RoleID
		/// <summary>
		/// The identifier of the <see cref="PMRole"/> object linked with the current contact.
		/// </summary>
		/// <value>
		/// Corresponds to the value of the <see cref="PMRole.roleID"/> field.
		/// </value>
		[PXSelector(typeof(Search<PMRole.roleID>), DescriptionField = typeof(PMRole.description))]
		[PXDBString(PMRole.roleID.Length, IsUnicode = true)]
		[PXUIField(DisplayName = "Role")]
		public string RoleID
		{
			get;
			set;
		}
		public abstract class roleID : PX.Data.BQL.BqlInt.Field<roleID>
		{
		}
		#endregion

		#region RoleDescription
		/// <summary>
		/// Role description.
		/// </summary>
		[PXDBString(255, IsUnicode = true)]
		[PXUIField(DisplayName = "Role Description")]
		public string RoleDescription
		{
			get;
			set;
		}
		public abstract class roleDescription : PX.Data.BQL.BqlString.Field<roleDescription>
		{
		} 
		#endregion

		#region System Columns
		#region NoteID
		public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }
		[PXNote]
		[NotePersist(typeof(noteID))]
		public virtual Guid? NoteID
		{
			get;
			set;
		}
		#endregion
		#region tstamp
		public abstract class Tstamp : PX.Data.BQL.BqlByteArray.Field<Tstamp> { }
		[PXDBTimestamp(VerifyTimestamp = VerifyTimestampOptions.BothFromGraphAndRecord)]
		public virtual Byte[] tstamp
		{
			get;
			set;
		}
		#endregion
		#region CreatedByID
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }
		[PXDBCreatedByID]
		public virtual Guid? CreatedByID
		{
			get;
			set;
		}
		#endregion
		#region CreatedByScreenID
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }
		[PXDBCreatedByScreenID()]
		public virtual String CreatedByScreenID
		{
			get;
			set;
		}
		#endregion
		#region CreatedDateTime
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }
		[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.CreatedDateTime, Enabled = false, IsReadOnly = true)]
		[PXDBCreatedDateTime]
		public virtual DateTime? CreatedDateTime
		{
			get;
			set;
		}
		#endregion
		#region LastModifiedByID
		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }
		[PXDBLastModifiedByID]
		public virtual Guid? LastModifiedByID
		{
			get;
			set;
		}
		#endregion
		#region LastModifiedByScreenID
		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }
		[PXDBLastModifiedByScreenID()]
		public virtual String LastModifiedByScreenID
		{
			get;
			set;
		}
		#endregion
		#region LastModifiedDateTime
		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
		[PXUIField(DisplayName = PXDBLastModifiedByIDAttribute.DisplayFieldNames.LastModifiedDateTime, Enabled = false, IsReadOnly = true)]
		[PXDBLastModifiedDateTime]
		public virtual DateTime? LastModifiedDateTime
		{
			get;
			set;
		}
		#endregion
		#endregion
	}
}
