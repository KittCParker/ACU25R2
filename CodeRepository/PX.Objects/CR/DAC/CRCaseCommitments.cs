using PX.Data;
using System;
using PX.Data.BQL;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.Objects.CS;

namespace PX.Objects.CR
{
	/// <summary>
	/// Represents a commitment for a <see cref="CRCase">case</see>.
	/// </summary>
	/// <remarks>
	/// The class is used only if the <see cref="FeaturesSet.CaseCommitmentsTracking">Case Commitments</see> feature is turned on.
	/// </remarks>
	[PXCacheName("Case Commitments")]
	public class CRCaseCommitments : PXBqlTable, IBqlTable
	{
		#region

		/// <summary>
		/// Primary Key
		/// </summary>
		public class PK : PrimaryKeyOf<CRCaseCommitments>.By<caseCD>
		{
			public static CRCaseCommitments Find(PXGraph graph, string caseCD, PKFindOptions options = PKFindOptions.None) => FindBy(graph, caseCD, options);
		}

		/// <summary>
		/// Foreign Keys
		/// </summary>
		public static class FK
		{
			/// <summary>
			/// Case class
			/// </summary>
			public class Case : CRCase.PK.ForeignKeyOf<CRCaseCommitments>.By<caseCD> { }

		}

		#endregion

		#region CaseCD

		/// <summary>
		/// The user-friendly unique identifier of the <see cref="PX.Objects.CR.CRCase">case</see> that is associated with this case commitments.
		/// </summary>
		[PXDBString(15, IsUnicode = true, IsKey = true, InputMask = ">CCCCCCCCCCCCCCC")]
		[PXDBDefault(typeof(CRCase.caseCD))]
		[PXUIField(DisplayName = "Case ID", Visibility = PXUIVisibility.Invisible, Visible = false, Enabled = false)]
		[PXParent(typeof(FK.Case))]
		public virtual string CaseCD { get; set; }
		/// <inheritdoc cref="CaseCD"/>
		public abstract class caseCD : BqlString.Field<caseCD> { }

		#endregion

		#region OriginalInitialResponseDueDateTime

		/// <summary>
		/// The original value of the <see cref="ResponseDueDateTime"/> field. The value will remain unchanged if the value of the related <see cref="ResponseDueDateTime"/> field assigned to <see langword="null"/>.
		/// </summary>
		[PXDBDate(PreserveTime = true, InputMask = "g")]
		[PXFormula(typeof(initialResponseDueDateTime.IfNullThen<originalInitialResponseDueDateTime>))]
		[PXUIField(DisplayName = "Initial Response Due", Enabled = false)]
		public virtual DateTime? OriginalInitialResponseDueDateTime { get; set; }
		public abstract class originalInitialResponseDueDateTime : BqlDateTime.Field<originalInitialResponseDueDateTime> { }

		#endregion

		#region InitialResponseDueDateTime

		/// <summary>
		/// The due date and time of the first outgoing activity of the case.
		/// </summary>
		[PXDBDate(PreserveTime = true, InputMask = "g")]
		[PXUIField(DisplayName = "Initial Response Due", Enabled = false)]
		public virtual DateTime? InitialResponseDueDateTime { get; set; }
		/// <inheritdoc cref="InitialResponseDueDateTime"/>
		public abstract class initialResponseDueDateTime : BqlDateTime.Field<initialResponseDueDateTime> { }

		#endregion

		#region HeaderInitialResponseDueDateTime

		/// <summary>
		/// Dummy field to show <see cref="InitialResponseDueDateTime"/> in the <see cref="PX.Objects.CR.CRCase">case</see> summary.
		/// </summary>
		[PXDate(DisplayMask = "g", InputMask = "g")]
		[PXUIField(DisplayName = "Initial Response Due", Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
		[PXDependsOnFields(typeof(initialResponseDueDateTime))]
		public virtual DateTime? HeaderInitialResponseDueDateTime => InitialResponseDueDateTime;
		/// <inheritdoc cref="HeaderInitialResponseDueDateTime"/>
		public abstract class headerInitialResponseDueDateTime : BqlDateTime.Field<headerInitialResponseDueDateTime> { }

		#endregion

		#region OriginalResolutionDueDateTime

		/// <summary>
		/// The original value of the <see cref="ResolutionDueDateTime"/> field. The value will remain unchanged if the value of the related <see cref="ResolutionDueDateTime"/> field assigned to <see langword="null"/>.
		/// </summary>
		[PXDBDate(PreserveTime = true, InputMask = "g")]
		[PXFormula(typeof(resolutionDueDateTime.IfNullThen<originalResolutionDueDateTime>))]
		[PXUIField(DisplayName = "Resolution Due", Enabled = false)]
		public virtual DateTime? OriginalResolutionDueDateTime { get; set; }
		/// <inheritdoc cref="OriginalResolutionDueDateTime"/>
		public abstract class originalResolutionDueDateTime : BqlDateTime.Field<originalResolutionDueDateTime> { }

		#endregion

		#region ResolutionDueDateTime

		/// <summary>
		/// The due date and time of the resolution for the case.
		/// </summary>
		[PXDBDate(PreserveTime = true, InputMask = "g")]
		[PXUIField(DisplayName = "Resolution Due", Enabled = false)]
		public virtual DateTime? ResolutionDueDateTime { get; set; }
		/// <inheritdoc cref="ResolutionDueDateTime"/>
		public abstract class resolutionDueDateTime : BqlDateTime.Field<resolutionDueDateTime> { }

		#endregion

		#region HeaderResolutionDueDateTime

		/// <summary>
		/// The dummy field that is used to display the <see cref="ResolutionDueDateTime"/> value in the <see cref="PX.Objects.CR.CRCase">case</see> summary.
		/// </summary>
		[PXDate(DisplayMask = "g", InputMask = "g")]
		[PXUIField(DisplayName = "Resolution Due", Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
		[PXDependsOnFields(typeof(resolutionDueDateTime))]
		public virtual DateTime? HeaderResolutionDueDateTime => ResolutionDueDateTime;
		/// <inheritdoc cref="HeaderResolutionDueDateTime"/>
		public abstract class headerResolutionDueDateTime : BqlDateTime.Field<headerResolutionDueDateTime> { }

		#endregion

		#region ResponseDueDateTime

		/// <summary>
		/// The due date and time to reply after the first unanswered incoming activity of the case.
		/// </summary>
		[PXDBDate(PreserveTime = true, InputMask = "g")]
		[PXUIField(DisplayName = "Response Due", Enabled = false)]
		public virtual DateTime? ResponseDueDateTime { get; set; }
		/// <inheritdoc cref="ResponseDueDateTime"/>
		public abstract class responseDueDateTime : BqlDateTime.Field<responseDueDateTime> { }

		#endregion

		#region HeaderResponseDueDateTime

		/// <summary>
		/// The dummy field that is used to display the <see cref="ResponseDueDateTime"/> value in the <see cref="PX.Objects.CR.CRCase">case</see> summary.
		/// </summary>
		[PXDate(DisplayMask = "g", InputMask = "g")]
		[PXUIField(DisplayName = "Response Due", Enabled = false, Visible = false, Visibility = PXUIVisibility.Invisible)]
		[PXDependsOnFields(typeof(responseDueDateTime))]
		public virtual DateTime? HeaderResponseDueDateTime => ResponseDueDateTime;
		/// <inheritdoc cref="HeaderResponseDueDateTime"/>
		public abstract class headerResponseDueDateTime : BqlDateTime.Field<headerResponseDueDateTime> { }
		#endregion

	}
}
