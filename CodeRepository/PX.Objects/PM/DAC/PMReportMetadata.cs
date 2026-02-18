using System;

using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Objects.CN.ProjectAccounting.Descriptor;
using PX.Objects.CS;
using PX.Objects.CT;
using PX.Objects.GL;

namespace PX.Objects.PM
{
	/// <summary>
	/// This is a virtual DAC. The fields/selector of this dac is used in reports.
	/// </summary>
	[PXHidden]
	[Serializable]
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class PMReportMetadata : PXBqlTable, IBqlTable
	{
		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }
		protected Int32? _ProjectID;
		//Note: This field is used by Reports (Selector in parameters).
		[PXDefault]
		[Project(WarnIfCompleted = false)]
		[PXRestrictor(typeof(Where<PMProject.baseType, Equal<CT.CTPRType.project>, And<PMProject.nonProject, NotEqual<True>>>), Messages.TemplateContract, typeof(PMProject.contractCD))]
		public virtual Int32? ProjectID
		{
			get
			{
				return this._ProjectID;
			}
			set
			{
				this._ProjectID = value;
			}
		}
		#endregion

		#region AllProjectID
		public abstract class allProjectID : BqlInt.Field<allProjectID> { }
		//Note: This field is used by Reports (Selector in parameters).
		[PXDefault]
		[Project(restrictClosed: false, WarnIfCompleted = false)]
		[PXRestrictor(
			typeof(Where<PMProject.baseType.IsEqual<CTPRType.project>.And<PMProject.nonProject.IsNotEqual<True>>>),
			Messages.TemplateContract,
			typeof(PMProject.contractCD))]
		public virtual int? AllProjectID
		{
			get;
			set;
		}
		#endregion

		#region ActiveProjectID
		public abstract class activeProjectID : PX.Data.BQL.BqlInt.Field<activeProjectID> { }
		//Note: This field is used by Reports (Selector in parameters).
		[PXDefault]
		[Project(typeof(Where<PMProject.nonProject.IsEqual<False>
				.And<PMProject.baseType.IsEqual<CTPRType.project>>
				.And<Brackets<PMProject.status.IsEqual<ProjectStatus.active>
					.Or<PMProject.status.IsEqual<ProjectStatus.suspended>
					.Or<PMProject.status.IsEqual<ProjectStatus.completed>>>>>>),
			WarnIfCompleted = false)]
		[PXRestrictor(typeof(Where<PMProject.baseType, Equal<CT.CTPRType.project>, And<PMProject.nonProject, NotEqual<True>>>), Messages.TemplateContract, typeof(PMProject.contractCD))]
		public virtual Int32? ActiveProjectID { get; set; }
		#endregion

		#region ActiveOrCompletedProjectID
		public abstract class activeOrCompletedProjectID : PX.Data.BQL.BqlInt.Field<activeOrCompletedProjectID> { }
		//Note: This field is used by Reports (Selector in parameters).
		[PXDefault]
		[Project(typeof(Where<PMProject.nonProject.IsEqual<False>
				.And<PMProject.baseType.IsEqual<CTPRType.project>>
				.And<Brackets<PMProject.status.IsEqual<ProjectStatus.active>
					.Or<PMProject.status.IsEqual<ProjectStatus.completed>>>>>),
			WarnIfCompleted = false)]
		[PXRestrictor(typeof(Where<PMProject.baseType, Equal<CT.CTPRType.project>, And<PMProject.nonProject, NotEqual<True>>>), Messages.TemplateContract, typeof(PMProject.contractCD))]
		public virtual Int32? ActiveOrCompletedProjectID { get; set; }
		#endregion

		#region ProjectIDForProgressWorksheetReport
		public abstract class projectIDForProgressWorksheetReport : PX.Data.BQL.BqlInt.Field<projectIDForProgressWorksheetReport> { }

		/// <summary>
		/// The identifier of the <see cref="PMProject">project</see> associated with the progress worksheet report.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="PMProject.ContractID" /> field.
		/// </value>
		[PXRestrictor(typeof(Where<PMProject.status, NotEqual<ProjectStatus.planned>, And<PMProject.nonProject, Equal<False>>>), PM.Messages.PWProjectIsNotActive, typeof(PMProject.contractCD))]
		[PXDefault]
		[Project(typeof(Where<PMProject.baseType, Equal<CT.CTPRType.project>, And<PMProject.status, NotEqual<ProjectStatus.planned>, And<PMProject.nonProject, Equal<False>>>>), Visibility = PXUIVisibility.SelectorVisible)]
		public virtual Int32? ProjectIDForProgressWorksheetReport
		{
			get;
			set;
		}
		#endregion

		#region FeaturedProjectID
		public abstract class featuredProjectID : BqlInt.Field<featuredProjectID> { }
		//Note: This field is used by Reports (Selector in parameters).
		[ActiveProject(IsDBField = false)]
		public virtual int? FeaturedProjectID { get; set; }
		#endregion

		#region ProjectTaskID
		public abstract class projectTaskID : PX.Data.BQL.BqlInt.Field<projectTaskID> { }
		protected Int32? _ProjectTaskID;
		//Note: This field is used by Reports (Selector in parameters).
		[BaseProjectTask(typeof(PMReportMetadata.projectID))]
		public virtual Int32? ProjectTaskID
		{
			get
			{
				return this._ProjectTaskID;
			}
			set
			{
				this._ProjectTaskID = value;
			}
		}
		#endregion

		#region ValidTaskID

		public abstract class validTaskID : BqlInt.Field<validTaskID> {}

		/// <summary>
		/// Field schema (in PXSelector) for Task field in reports (e.g. Project Budget Forecast by Month).
		/// Shows only tasks for project with ID <see cref="projectID">projectID</see>.
		/// Row-level security is taken into account, i.e. tasks from inaccessible projects are not shown.
		/// </summary>
		[PXInt]
		[PXSelector(
			typeof(SelectFrom<PMTask>
				.InnerJoin<PMProject>.On<PMProject.contractID.IsEqual<PMTask.projectID>>
				.Where<PMTask.projectID.IsEqual<projectID.AsOptional>
					.And<MatchUserFor<PMProject>>>
				.SearchFor<PMTask.taskID>),
			typeof(PMTask.taskCD),
			typeof(PMTask.description),
			typeof(PMTask.status),
			SubstituteKey = typeof(PMTask.taskCD),
			DescriptionField = typeof(PMTask.description))]
		public virtual int? ValidTaskID { get; set; }

		#endregion

		#region OpenOrClosedProforma

		public abstract class openOrClosedProforma : BqlString.Field<openOrClosedProforma> {}

		[PXString]
		[PXSelector(
			typeof(SelectFrom<PMProforma>
				.Where<
					PMProforma.projectID.IsEqual<projectID.AsOptional>
					.And<PMProforma.corrected.IsNotEqual<True>>
					.And<Brackets<
						PMProforma.status.IsEqual<ProformaStatus.open>
						.Or<PMProforma.status.IsEqual<ProformaStatus.closed>>>>>
				.SearchFor<PMProforma.refNbr>),
			DescriptionField = typeof(PMProforma.description))]
		public virtual string OpenOrClosedProforma { get; set; }

		#endregion

		#region AnyProforma

		public abstract class anyProforma : BqlString.Field<anyProforma> { }

		[PXString]
		[PXSelector(
			typeof(SelectFrom<PMProforma>
				.Where<
					PMProforma.projectID.IsEqual<projectID.AsOptional>
					.And<PMProforma.corrected.IsNotEqual<True>>>
				.SearchFor<PMProforma.refNbr>),
			DescriptionField = typeof(PMProforma.description))]
		public virtual string AnyProforma { get; set; }

		#endregion

		[PXString]
		[WipDetailLevel.StringList]
		[PXDefault(
			typeof(
				WipDetailLevel.taskAndCostCode.When<Where<FeatureInstalled<FeaturesSet.costCodes>>>
				.Else<WipDetailLevel.projectTaskOnly>),
			PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual string WipDetailLevel { get; set; }
		public abstract class wipDetailLevel : BqlString.Field<wipDetailLevel> {}
	}

	public static class WipDetailLevel
	{
		public const string ProjectTaskOnly = "A";
		public class projectTaskOnly : BqlString.Constant<projectTaskOnly>
		{
			public projectTaskOnly() : base(ProjectTaskOnly) {}
		}

		public const string TaskAndCostCode = "C";
		public class taskAndCostCode : BqlString.Constant<taskAndCostCode>
		{
			public taskAndCostCode() : base(TaskAndCostCode) {}
		}

		public static readonly string[] NoCostCodeValues = new[] { ProjectTaskOnly };
		public static readonly string[] NoCostCodeLabels = new[] { ProjectAccountingLabels.WipProjectTaskOnly };

		public static readonly string[] CostCodeValues = new[]
		{
				ProjectTaskOnly,
				TaskAndCostCode
		};

		public static readonly string[] CostCodeLabels = new[]
		{
				ProjectAccountingLabels.WipProjectTaskOnly,
				ProjectAccountingLabels.WipTaskAndCostCode
		};

		public class StringListAttribute : PXStringListAttribute
		{
			public StringListAttribute() : base(Array.Empty<string>(), Array.Empty<string>()) {}

			public override void CacheAttached(PXCache sender)
			{
				if (PXAccess.FeatureInstalled<FeaturesSet.costCodes>())
				{
					_AllowedValues = CostCodeValues;
					_AllowedLabels = CostCodeLabels;
				}
				else
				{
					_AllowedValues = NoCostCodeValues;
					_AllowedLabels = NoCostCodeLabels;
				}

				base.CacheAttached(sender);
			}
		}
	}
}
