using PX.Data;
using System;

namespace PX.Commerce.Objects
{
	[Serializable]
	[PXHidden]
	public class PIIFilter : PXBqlTable, IBqlTable
	{
		#region MasterEntity
		public abstract class masterEntity : PX.Data.BQL.BqlString.Field<masterEntity> { }

		[PIIMasterEntityAttribute]
		[PXUIField(DisplayName = "Entity")]
		[PXDefault(PIIMasterEntityAttribute.SalesOrder)]
		[PXString]
		public virtual String MasterEntity { get; set; }
		#endregion

		#region Action
		public abstract class action : PX.Data.BQL.BqlString.Field<action> { }

		[PXString]
		[PIIAction]
		[PXDefault(PIIActionAttribute.Pseudonymize)]
		[PXUIField(DisplayName = "Action")]
		public virtual String Action { get; set; }
		#endregion

		#region Document Date Within X Days
		public abstract class documentDateWithinXDays : PX.Data.BQL.BqlInt.Field<documentDateWithinXDays> { }

		[PXInt]
		[PXUIField(DisplayName = "Max. Document Age (Days)")]
		[PXDefault(30)]
		public virtual int? DocumentDateWithinXDays { get; set; }
		#endregion
	}
}
