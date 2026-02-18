using System;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.AM.Attributes;

namespace PX.Objects.AM
{
	[PXHidden]
	public class ProdOrderCalendarResource : PXBqlTable, IBqlTable
	{
		#region ID
		[PXString(IsUnicode = true, IsKey = true)]
		public virtual string ID { get; set; }
		public abstract class id : BqlString.Field<id> { }
		#endregion
		#region Name
		[PXString(IsUnicode = true)]
		public virtual string Name { get; set; }
		public abstract class name : BqlString.Field<name> { }
		#endregion
		#region ParentID
		[PXString(IsUnicode = true)]
		public virtual string ParentID { get; set; }
		public abstract class parentID : BqlString.Field<parentID> { }
		#endregion
		#region ResourceType
		[PXString]
		public virtual string? ResourceType { get; set; }
		public abstract class resourceType : BqlString.Field<resourceType> { }
		#endregion
		#region Icon
		[PXString(IsUnicode = true)]
		public virtual string? Icon { get; set; }
		public abstract class icon : BqlString.Field<icon> { }
		#endregion
		#region OrderType
		/// <inheritdoc cref="AMProdItem.OrderType"/>
		[PXString]
		public virtual String OrderType { get; set; }
		public abstract class orderType : Data.BQL.BqlString.Field<orderType> { }
		#endregion
		#region ProdOrdID
		/// <inheritdoc cref="AMProdItem.ProdOrdID"/>
		[ProductionNbr]
		public virtual String ProdOrdID { get; set; }
		public abstract class prodOrdID : Data.BQL.BqlString.Field<prodOrdID> { }
		#endregion
		#region OperMatlLineID
		[PXInt]
		public virtual int? OperMatlLineID { get; set; }
		public abstract class operMatlLineID : BqlInt.Field<operMatlLineID> { }
		#endregion
		#region SortOrder
		[PXInt]
		public virtual int? SortOrder { get; set; }
		public abstract class sortOrder : BqlInt.Field<sortOrder> { }
		#endregion
	}

	[PXHidden]
	public class ProdOrderCalendarEvent : PXBqlTable, IBqlTable
	{
		#region ID
		[PXString(IsUnicode = true, IsKey = true)]
		public virtual string ID { get; set; }
		public abstract class id : BqlString.Field<id> { }
		#endregion
		#region ResourceID
		[PXString(IsUnicode = true, IsKey = true)]
		public virtual string ResourceID { get; set; }
		public abstract class resourceID : BqlString.Field<resourceID> { }
		#endregion
		#region EventType
		[PXString]
		public virtual string? EventType { get; set; }
		public abstract class eventType : BqlString.Field<eventType> { }
		#endregion
		#region StartDate
		/// <inheritdoc cref="AMSchdItem.StartDate"/>
		[PXDateAndTime]
		public virtual DateTime? StartDate { get; set; }
		public abstract class startDate : Data.BQL.BqlDateTime.Field<startDate> { }
		#endregion
		#region EndDate
		/// <inheritdoc cref="AMSchdItem.EndDate"/>
		[PXDateAndTime]
		public virtual DateTime? EndDate { get; set; }
		public abstract class endDate : Data.BQL.BqlDateTime.Field<endDate> { }
		#endregion
		#region ToEventID
		[PXString(IsUnicode = true)]
		public virtual string ToEventID { get; set; }
		public abstract class toEventID : BqlString.Field<toEventID> { }
		#endregion
		#region OrderType
		/// <inheritdoc cref="AMProdItem.OrderType"/>
		[PXString]
		public virtual String OrderType { get; set; }
		public abstract class orderType : Data.BQL.BqlString.Field<orderType> { }
		#endregion
		#region ProdOrdID
		/// <inheritdoc cref="AMProdItem.ProdOrdID"/>
		[PXString]
		public virtual String ProdOrdID { get; set; }
		public abstract class prodOrdID : Data.BQL.BqlString.Field<prodOrdID> { }
		#endregion
		#region OperMatlLineID
		[PXInt]
		public virtual int? OperMatlLineID { get; set; }
		public abstract class operMatlLineID : BqlInt.Field<operMatlLineID> { }
		#endregion
		#region SortOrder
		[PXInt]
		public virtual int? SortOrder { get; set; }
		public abstract class sortOrder : BqlInt.Field<sortOrder> { }
		#endregion
	}
}
