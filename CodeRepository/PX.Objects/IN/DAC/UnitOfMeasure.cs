using PX.Data;
using PX.Data.BQL;
using System;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.CC;

namespace PX.Objects.IN
{
	/// <summary>
	/// Localizable descriptions for units of measure.
	/// </summary>
	// Acuminator disable once PX1034 MissingForeignKeyDeclaration [ForeignKey currently unnecessary for DAC]
	[Serializable]
    [PXCacheName("Unit of Measure")]
    [PXPrimaryGraph(typeof(UnitOfMeasureMaint))]
    public class UnitOfMeasure : PXBqlTable, IBqlTable
    {
		#region Keys		
		/// <summary>
		/// Unit of measure primary key
		/// </summary>
		public class PK : PrimaryKeyOf<UnitOfMeasure>.By<unit>
		{
			public static UnitOfMeasure Find(PXGraph graph, string unit) => FindBy(graph, unit);
		}

		public static class FK
		{
			public class Conversion : IN.INUnit.PK.ForeignKeyOf<UnitOfMeasure>.By<unit> { }
		}
		#endregion
		#region Unit

		public abstract class unit : BqlString.Field<unit> { }

		/// <summary>
		/// The unit of measure.
		/// </summary>
		[PXDBString(6, IsUnicode = true, IsKey = true)]
        [PXDefault()]
		[PXUIField(DisplayName = "Unit ID")]
        [PXSelector(
            typeof(Search<UnitOfMeasure.unit>),
			new Type[] {
				typeof(UnitOfMeasure.unit),
				typeof(UnitOfMeasure.descr),
				typeof(UnitOfMeasure.l3Code)
			})]
		public virtual string Unit
        {
            get;
            set;
        }

        #endregion

        #region Descr

        public abstract class descr : BqlString.Field<descr> { }
		/// <summary>
		/// The localizable description for use in reports.
		/// </summary>
		[PXDBLocalizableString(6, IsUnicode = true)]
        [PXDefault()]
        [PXUIField(DisplayName = "Description for Reports")]
        public virtual string Descr
        {
            get;
            set;
        }

        #endregion

        #region NoteID

        public abstract class noteID : BqlGuid.Field<noteID> { }

        [PXNote()]
        public virtual Guid? NoteID
        {
            get;
            set;
        }

        #endregion

        #region tstamp

        public abstract class Tstamp : BqlByteArray.Field<Tstamp> { }

        [PXDBTimestamp()]
        public virtual byte[] tstamp
        {
            get;
            set;
        }

        #endregion

        #region CreatedByID

        public abstract class createdByID : BqlGuid.Field<createdByID> { }

        [PXDBCreatedByID()]
        public virtual Guid? CreatedByID
        {
            get;
            set;
        }

        #endregion

        #region CreatedByScreenID

        public abstract class createdByScreenID : BqlString.Field<createdByScreenID> { }

        [PXDBCreatedByScreenID()]
        public virtual string CreatedByScreenID
        {
            get;
            set;
        }

        #endregion

        #region CreatedDateTime

        public abstract class createdDateTime : BqlDateTime.Field<createdDateTime> { }

        [PXDBCreatedDateTime()]
        public virtual DateTime? CreatedDateTime
        {
            get;
            set;
        }

        #endregion

        #region LastModifiedByID

        public abstract class lastModifiedByID : BqlGuid.Field<lastModifiedByID> { }

        [PXDBLastModifiedByID()]
        public virtual Guid? LastModifiedByID
        {
            get;
            set;
        }

        #endregion

        #region LastModifiedByScreenID

        public abstract class lastModifiedByScreenID : BqlString.Field<lastModifiedByScreenID> { }

        [PXDBLastModifiedByScreenID()]
        public virtual string LastModifiedByScreenID
        {
            get;
            set;
        }

        #endregion

        #region LastModifiedDateTime

        public abstract class lastModifiedDateTime : BqlDateTime.Field<lastModifiedDateTime> { }

        [PXDBLastModifiedDateTime()]
        public virtual DateTime? LastModifiedDateTime
        {
            get;
            set;
        }

		#endregion

		#region L3Code

		public abstract class l3Code : BqlString.Field<l3Code> { }

		/// <summary>
		/// Level 3 Code for Unit of Measure.
		/// </summary>
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Level 3 Unit ID")]
		[PXSelectorByMethod(typeof(UoML3Helper),
			nameof(UoML3Helper.GetCodes),
			typeof(Search<UoML3Helper.UoML3Code.l3Code>),
			new Type[] { typeof(UoML3Helper.UoML3Code.l3Code), typeof(UoML3Helper.UoML3Code.description) },
			DescriptionField = typeof(UoML3Helper.UoML3Code.description))]
		[PXDBString(3)]
		public virtual string L3Code
		{
			get; set;
		}

		#endregion
	}
}
