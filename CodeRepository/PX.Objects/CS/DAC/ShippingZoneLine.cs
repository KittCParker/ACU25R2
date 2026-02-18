using PX.Data;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.CR;
using System;

namespace PX.Objects.CS
{
	/// <summary>
	/// A detail line of a <see cref="ShippingZone"/> record.
	/// </summary>
	[Serializable]
	[PXCacheName(Messages.ShippingZoneLine)]
	public class ShippingZoneLine : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<ShippingZoneLine>.By<zoneID, lineNbr>
		{
			public static ShippingZoneLine Find(PXGraph graph, string zoneID, int? lineNbr, PKFindOptions options = PKFindOptions.None) => FindBy(graph, zoneID, lineNbr, options);
		}
		public static class FK
		{
			public class ShippingZone : CS.ShippingZone.PK.ForeignKeyOf<ShippingZoneLine>.By<zoneID> { }
			public class Country : CS.Country.PK.ForeignKeyOf<ShippingZoneLine>.By<countryID> { }
			public class State : CS.State.PK.ForeignKeyOf<ShippingZoneLine>.By<countryID, stateID> { }
		}
		#endregion

		#region ZoneID
		/// <summary>
		/// The ID of the parent shipping zone.
		/// </summary>
		[PXDBString(15, IsUnicode = true, IsKey = true)]
		[PXDefault(typeof(ShippingZone.zoneID))]
		[PXParent(typeof(FK.ShippingZone))]
		public virtual String ZoneID { get; set; }
		public abstract class zoneID : PX.Data.BQL.BqlString.Field<zoneID> { }
		#endregion

		#region LineNbr
		/// <summary>
		/// The sequence number of the <see cref="ShippingZoneLine"/> detail line.
		/// </summary>
		[PXDBInt(IsKey = true)]
		[PXLineNbr(typeof(ShippingZone.shippingZoneLineCntr))]
		public virtual int? LineNbr { get; set; }
		public abstract class lineNbr : PX.Data.BQL.BqlInt.Field<lineNbr> { }
		#endregion

		#region CountryID
		/// <inheritdoc cref=Country.countryID"/>  
		[PXDBString(100)]
		[PXDefault]
		[Country]
		[PXUIField(DisplayName = "Country")]
		[PXForeignReference(typeof(FK.Country))]
		public String CountryID { get; set; }
		public abstract class countryID : PX.Data.BQL.BqlString.Field<countryID> { }
		#endregion

		#region StateID
		/// <summary>
		/// The ID of the state.
		/// </summary>
		[PXDBString(50, IsUnicode = true)]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		[PXFormula(typeof(Default<countryID>))]
		[State(typeof(ShippingZoneLine.countryID), DescriptionField = typeof(State.name))]
		[PXUIEnabled(typeof(Where<countryID, IsNotNull>))]
		[PXUIField(DisplayName = "State")]
		[PXForeignReference(typeof(FK.State))]
		public String StateID { get; set; }
		public abstract class stateID : PX.Data.BQL.BqlString.Field<stateID> { }
		#endregion

		#region Audit Fields
		#region CreatedByID 
		[PXDBCreatedByID()]
		public virtual Guid? CreatedByID { get; set; }
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }
		#endregion

		#region CreatedByScreenID 
		[PXDBCreatedByScreenID()]
		public virtual string CreatedByScreenID { get; set; }
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }
		#endregion

		#region CreatedDateTime
		[PXDBCreatedDateTime()]
		public virtual DateTime? CreatedDateTime { get; set; }
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }
		#endregion

		#region LastModifiedByID 
		[PXDBLastModifiedByID()]
		public virtual Guid? LastModifiedByID { get; set; }
		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }
		#endregion

		#region LastModifiedByScreenID 
		[PXDBLastModifiedByScreenID()]
		public virtual string LastModifiedByScreenID { get; set; }
		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }
		#endregion

		#region LastModifiedDateTime 
		[PXDBLastModifiedDateTime()]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
		#endregion
		#endregion

		#region tstamp
		[PXDBTimestamp(VerifyTimestamp = VerifyTimestampOptions.BothFromGraphAndRecord)]
		public virtual Byte[] tstamp { get; set; }
		public abstract class Tstamp : PX.Data.BQL.BqlByteArray.Field<Tstamp> { }
		#endregion
	}
}
