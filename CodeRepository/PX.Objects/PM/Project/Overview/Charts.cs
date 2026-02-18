using PX.Data;
using System;

namespace PX.Objects.PM.Project.Overview
{
	[PXHidden]
	[Serializable]
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class ChartPoint : PXBqlTable, IBqlTable
	{
		public abstract class graphKey : PX.Data.BQL.BqlString.Field<graphKey> { }

		/// <summary>
		/// The unique identifier of the curve
		/// </summary>
		[PXString(IsKey = true)]
		public virtual string GraphKey
		{
			get;
			set;
		}

		public abstract class pointName : PX.Data.BQL.BqlString.Field<pointName> { }

		/// <summary>
		/// The Name of the point on the X axis 
		/// </summary>
		[PXString]
		public virtual string PointName
		{
			get;
			set;
		}

		public abstract class pointIndex : PX.Data.BQL.BqlInt.Field<pointIndex> { }

		/// <summary>
		/// The point index
		/// </summary>
		[PXInt]
		public virtual int? PointIndex
		{
			get;
			set;
		}

		public abstract class pointValue : PX.Data.BQL.BqlDecimal.Field<pointValue> { }

		/// <summary>
		/// The point value (Y axis)
		/// </summary>
		[PXDecimal]
		public virtual decimal? PointValue
		{
			get;
			set;
		}
	}
}
