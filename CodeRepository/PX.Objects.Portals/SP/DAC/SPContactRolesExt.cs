using System;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.CR;
using PX.Objects.CS;

namespace PX.Objects.Portals
{
	/// <summary>
	/// Cache Extension for Contact
	/// </summary>
	public sealed class SPContactRolesExt : PXCacheExtension<Contact>
	{
		public static bool IsActive()
		{
			return PXAccess.FeatureInstalled<FeaturesSet.modernPortalModule>();
		}

		#region rolesCSV
		public abstract class rolesCSV : BqlString.Field<rolesCSV> { }

		/// <summary>
		/// User Roles
		/// </summary>
		[PXString()]
		[PXDefault("", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "User Roles")]
		[ContactRolesCSV]
		public String? RolesCSV { get; set; }

		#endregion

	}
}
