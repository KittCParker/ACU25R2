#nullable enable

using PX.Common;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.AP;
using PX.Objects.CS;
using PX.Objects.PO;

namespace PX.Objects.PM
{
	/// <summary>
	/// An extension of <see cref="APRegister"/> that contains auxiliary fields that are used to find out whether the document includes lines with different projects specified.
	/// </summary>
	[PXInternalUseOnly]
	public sealed class APRegisterSingleProject : PXCacheExtension<APRegister>, ISingleProjectExtension
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		/// <summary>
		/// The number of detail lines of the document.
		/// </summary>
		[PXDBInt]
		public int? DetailCount { get; set; }
		public abstract class detailCount : BqlInt.Field<detailCount> {}

		/// <summary>
		/// The sum of integer IDs of all projects in document's detail lines.
		/// </summary>
		[PXDBLong]
		public long? SumProjectID { get; set; }
		public abstract class sumProjectID : BqlLong.Field<sumProjectID> {}

		/// <summary>
		/// The sum of squares of integer IDs of all projects in document's detail lines.
		/// </summary>
		[PXDBLong]
		public long? SquareSumProjectID { get; set; }
		public abstract class squareSumProjectID : BqlLong.Field<squareSumProjectID> {}
	}

	/// <summary>
	/// An extension of <see cref="POOrder"/> that contains auxiliary fields that are used to find out whether the document includes lines with different projects specified.
	/// </summary>
	[PXInternalUseOnly]
	public sealed class POOrderSingleProject : PXCacheExtension<POOrder>, ISingleProjectExtension
	{
		public static bool IsActive() => PXAccess.FeatureInstalled<FeaturesSet.projectAccounting>();

		/// <summary>
		/// The number of detail lines of the document.
		/// </summary>
		[PXDBInt]
		public int? DetailCount { get; set; }
		public abstract class detailCount : BqlInt.Field<detailCount> {}

		/// <summary>
		/// The sum of integer IDs of all projects in document's detail lines.
		/// </summary>
		[PXDBLong]
		public long? SumProjectID { get; set; }
		public abstract class sumProjectID : BqlLong.Field<sumProjectID> {}

		/// <summary>
		/// The sum of squares of integer IDs of all projects in document's detail lines.
		/// </summary>
		[PXDBLong]
		public long? SquareSumProjectID { get; set; }
		public abstract class squareSumProjectID : BqlLong.Field<squareSumProjectID> {}
	}

	/// <summary>
	/// An interface that defines auxiliary fields that are used to find out whether the document contains lines with different projects specified.
	/// </summary>
	[PXInternalUseOnly]
	public interface ISingleProjectExtension
	{
		/// <summary>
		/// The number of detail lines of the document.
		/// </summary>
		int? DetailCount { get; set; }
		/// <summary>
		/// The sum of integer IDs of all projects in document's detail lines.
		/// </summary>
		long? SumProjectID { get; set; }
		/// <summary>
		/// The sum of squares of integer IDs of all projects in document's detail lines.
		/// </summary>
		long? SquareSumProjectID { get; set; }
	}

	public static class SingleProjectExtensionMethods
	{
		public static void Deconstruct(this ISingleProjectExtension extension,
			out int? detailCount, out long? sumProjectID, out long? squareSumProjectID)
		{
			detailCount = extension.DetailCount;
			sumProjectID = extension.SumProjectID;
			squareSumProjectID = extension.SquareSumProjectID;
		}
	}
}
