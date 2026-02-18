using PX.Common.Serialization;
using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using System;

namespace PX.Objects
{
	/// <summary>
	/// Project role.
	/// </summary>
	[PXSerializable]
	[PXCacheName(PM.Messages.ProjectRole)]
	public class PMRole : PXBqlTable, IBqlTable
	{
		#region Keys

		/// <summary>
		/// Primary Key.
		/// </summary>
		public class PK : PrimaryKeyOf<PMRole>.By<roleID>
		{
			public static PMRole Find(PXGraph graph, string roleID, PKFindOptions options = PKFindOptions.None) => FindBy(graph, roleID, options);
		}
				
		#endregion

		#region RoleID
		/// <summary>
		/// Role identifier.
		/// </summary>
		[PXDBString(roleID.Length, IsUnicode = true)]
		[PXUIField(DisplayName = "Role", Visibility = PXUIVisibility.SelectorVisible)]
		public string RoleID
		{
			get;
			set;
		}
		public abstract class roleID : IBqlField
		{
			public const int Length = 64;
		}
		#endregion

		#region Description
		/// <summary>
		/// Role description.
		/// </summary>
		[PXDBString(255, IsUnicode = true)]
		[PXUIField(DisplayName = "Description", Visible = false)]
		public string Description
		{
			get;
			set;
		}
		public abstract class description : IBqlField
		{
		}
		#endregion

		#region tstamp
		public abstract class Tstamp : PX.Data.BQL.BqlByteArray.Field<Tstamp> { }
		protected Byte[] _tstamp;
		[PXDBTimestamp(VerifyTimestamp = VerifyTimestampOptions.BothFromGraphAndRecord, ForbidChangesOfPersistedRecords = true)]
		public virtual Byte[] tstamp
		{
			get
			{
				return this._tstamp;
			}
			set
			{
				this._tstamp = value;
			}
		}
		#endregion
	}
}
