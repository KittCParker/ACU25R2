using PX.Data;
using System;

namespace PX.Objects.PM.Project.Overview
{
	[PXHidden]
	[Serializable]
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class Restriction : PXBqlTable, IBqlTable
	{
		public abstract class key : PX.Data.BQL.BqlString.Field<key> { }

		[PXString(IsKey = true)]
		public virtual string Key
		{
			get;
			set;
		}

		public abstract class disabled : PX.Data.BQL.BqlBool.Field<disabled> { }

		[PXBool]
		public virtual bool? Disabled
		{
			get;
			set;
		}
	}

	public static class RestrictionHelper
	{
		public static Restriction CreateByScreenAccessRights(string screenID)
			=> new Restriction
			{
				Key = screenID,
				Disabled = !PXAccess.VerifyRights(screenID)
			};

		public static Restriction CreateByScreenAccessRights<FeatureType>(string screenID) where FeatureType : IBqlField
			=> new Restriction
			{
				Key = screenID,
				Disabled = !(PXAccess.FeatureInstalled<FeatureType>() && PXAccess.VerifyRights(screenID))
			};
	}
}
