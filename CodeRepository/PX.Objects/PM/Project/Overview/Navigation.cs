using PX.Data;
using System;
using System.Linq;
using MyMessages = PX.Objects.PM.Project.Overview.Messages;

namespace PX.Objects.PM.Project.Overview
{
	[PXHidden]
	[Serializable]
	[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
	public class NavigationTreeViewNode : PXBqlTable, IBqlTable
	{
		public abstract class key : PX.Data.BQL.BqlString.Field<key> { }

		/// <summary>
		/// The unique identifier of the navigation section
		/// </summary>
		[PXString(IsKey = true)]
		public virtual string Key
		{
			get;
			set;
		}
		public abstract class parentKey : PX.Data.BQL.BqlString.Field<parentKey> { }

		/// <summary>
		/// The parent section key
		/// </summary>
		[PXString]
		public virtual string ParentKey
		{
			get;
			set;
		}

		public abstract class name : PX.Data.BQL.BqlString.Field<name> { }

		/// <summary>
		/// The name (Title) of the section
		/// </summary>
		[PXString]
		public virtual string Name
		{
			get;
			set;
		}

		public abstract class index : PX.Data.BQL.BqlInt.Field<index> { }

		/// <summary>
		/// The section ordinal index
		/// </summary>
		[PXInt]
		public virtual int? Index
		{
			get;
			set;
		}

		public abstract class navigation : PX.Data.BQL.BqlString.Field<navigation> { }

		/// <summary>
		/// The section navigation name (needed for group sections).
		/// </summary>
		[PXString]
		public virtual string Navigation
		{
			get;
			set;
		}
	}

	public static class DefaultNavigation
	{
		private class NavigationNodeWrapper
		{
			/// <summary>
			/// The required set of available features
			/// </summary>
			public ProjectFeatureSet Features { get; private set; }

			public string Key { get; private set; }

			public string ParentKey { get; private set; }

			public string Name { get; private set; }

			public string Navigation { get; private set; }

			public NavigationNodeWrapper(ProjectFeatureSet features, string key, string parentKey, string name, string navigation)
			{
				Features = features;
				Key = key;
				ParentKey = parentKey;
				Name = name;
				Navigation = navigation;
			}

			public NavigationNodeWrapper(ProjectFeatureSet features, string key, string parentKey, string name)
				: this(features, key, parentKey, name, key) { }
		}

		public static NavigationTreeViewNode[] GetNavigationTree()
		{
			var currentFeatureSet = FeatureSetHelper.GetCurrentProjectFeatureSet();
			return Tree.Where(x => FeatureSetHelper.IsProjectFeatureIn(currentFeatureSet, x.Features)).Select(ToNavigation).ToArray();
		}

		private static NavigationTreeViewNode ToNavigation(NavigationNodeWrapper node)
			=> new NavigationTreeViewNode
			{
				Key = node.Key,
				ParentKey = node.ParentKey,
				Name = node.Name,
				Navigation = node.Navigation
			};

		private readonly static NavigationNodeWrapper[] Tree = new[]
		{
			new NavigationNodeWrapper(ProjectFeatureSet.ProjectAccounting, nameof(MyMessages.Overview), null, MyMessages.Overview),

			new NavigationNodeWrapper(ProjectFeatureSet.ProjectAccounting, nameof(MyMessages.Financials), null, MyMessages.Financials, nameof(MyMessages.ProjectTasks)),
			new NavigationNodeWrapper(ProjectFeatureSet.ProjectAccounting, nameof(MyMessages.ProjectTasks), nameof(MyMessages.Financials), MyMessages.ProjectTasks),
			new NavigationNodeWrapper(ProjectFeatureSet.ProjectAccounting, nameof(MyMessages.Budget), nameof(MyMessages.Financials), MyMessages.Budget),
			new NavigationNodeWrapper(ProjectFeatureSet.ChangeOrders,      nameof(MyMessages.ChangeOrders), nameof(MyMessages.Financials), MyMessages.ChangeOrders),
			new NavigationNodeWrapper(ProjectFeatureSet.Construction,      nameof(MyMessages.CostProjections), nameof(MyMessages.Financials), MyMessages.CostProjections),
			new NavigationNodeWrapper(ProjectFeatureSet.ProjectAccounting, nameof(MyMessages.ProFormaInvoices), nameof(MyMessages.Financials), MyMessages.ProFormaInvoices),

			new NavigationNodeWrapper(ProjectFeatureSet.Construction, nameof(MyMessages.SubcontractsAndPurchasing), null, MyMessages.SubcontractsAndPurchasing, nameof(MyMessages.Subcontracts)),
			new NavigationNodeWrapper(ProjectFeatureSet.Construction, nameof(MyMessages.Subcontracts), nameof(MyMessages.SubcontractsAndPurchasing), MyMessages.Subcontracts),
			new NavigationNodeWrapper(ProjectFeatureSet.Inventory, nameof(MyMessages.PurchaseOrders), nameof(MyMessages.SubcontractsAndPurchasing), MyMessages.PurchaseOrders),
			new NavigationNodeWrapper(ProjectFeatureSet.ProjectSpecificInventory, nameof(MyMessages.ProjectInventory), nameof(MyMessages.SubcontractsAndPurchasing), MyMessages.ProjectInventory),

			new NavigationNodeWrapper(ProjectFeatureSet.ProjectManagement,  nameof(MyMessages.ProjectManagement), null, MyMessages.ProjectManagement, nameof(MyMessages.DailyFieldReports)),
			new NavigationNodeWrapper(ProjectFeatureSet.ProjectManagement,  nameof(MyMessages.DailyFieldReports), nameof(MyMessages.ProjectManagement),MyMessages.DailyFieldReports),
			new NavigationNodeWrapper(ProjectFeatureSet.ProjectManagement,  nameof(MyMessages.RequestsForInformation), nameof(MyMessages.ProjectManagement),MyMessages.RequestsForInformation),
			new NavigationNodeWrapper(ProjectFeatureSet.ProjectManagement,  nameof(MyMessages.ProjectIssues), nameof(MyMessages.ProjectManagement),MyMessages.ProjectIssues),
			new NavigationNodeWrapper(ProjectFeatureSet.ProjectManagement,  nameof(MyMessages.DrawingLogs), nameof(MyMessages.ProjectManagement),MyMessages.DrawingLogs),
			new NavigationNodeWrapper(ProjectFeatureSet.ProjectManagement,  nameof(MyMessages.PhotoLogs), nameof(MyMessages.ProjectManagement),MyMessages.PhotoLogs),
			new NavigationNodeWrapper(ProjectFeatureSet.ProjectManagement,  nameof(MyMessages.Submittals), nameof(MyMessages.ProjectManagement),MyMessages.Submittals),
			new NavigationNodeWrapper(ProjectFeatureSet.ProjectManagement,  nameof(MyMessages.Compliance), nameof(MyMessages.ProjectManagement),MyMessages.Compliance),

			new NavigationNodeWrapper(ProjectFeatureSet.Manufacturing, nameof(MyMessages.ProductionAndServices), null, MyMessages.ProductionAndServices, nameof(MyMessages.ProductionOrders)),
			new NavigationNodeWrapper(ProjectFeatureSet.Manufacturing, nameof(MyMessages.ProductionOrders), nameof(MyMessages.ProductionAndServices), MyMessages.ProductionOrders),
		};
	}

	public static class GenericInquiryScreens
	{
		public const string CostProjectionByDate = "PMGI3055";
		public const string APBills = "AP3010PL";
		public const string ARInvoices = "AR3010PL";
		public const string UnpaidAPBills = "AP3011DB";
		public const string RequestsForInformation = "PJ3010PL";
		public const string DailyFieldReports = "PJ3040PL";
		public const string ProjectIssues = "PJ3020PL";
		public const string Submittals = "PJ3060PL";
		public const string ProductionOrders = "AM2015PL";
		public const string ProjectInventory = "PM301010";
		public const string ChangeOrders = "PM3080PL";
		public const string ChangeRequests = "PM3085PL";
		public const string ProFormaInvoices = "PM3070PL";
		public const string ProjectTasks = "PM3020PL";
		public const string PurchaseOrders = "PO3010PL";
		public const string Subcontracts = "SC3010PL";
		public const string ProjectProfitabilityByProject = "PM658100";
		public const string ProjectVariance = "PM651020";
		public const string ProjectCashFlow = "PM651010";
		public const string ProjectCommittedCostSummary = "PM658200";
	}

	public static class OtherScreens
	{
		public const string Approvals = "EP503010";
		public const string DrawingLogs = "PJ403000";
		public const string PhotoLogs = "PJ405000";
		public const string Compliance = "CL401000";
	}

	public static class GenericInquiryAliases
	{
		[PXHidden]
		public abstract class Document : PXBqlTable, IBqlTable { }

		[PXHidden]
		public abstract class Project : PXBqlTable, IBqlTable { }

		[PXHidden]
		public abstract class AccountGroup : PXBqlTable, IBqlTable { }

		[PXHidden]
		public abstract class DFR : PXBqlTable, IBqlTable
		{
			[PXHidden]
			public abstract class ProjectId : PX.Data.BQL.BqlInt.Field<ProjectId> { }
		}

		[PXHidden]
		public abstract class RFI : PXBqlTable, IBqlTable
		{
			[PXHidden]
			public abstract class ProjectId : PX.Data.BQL.BqlInt.Field<ProjectId> { }

			[PXHidden]
			public abstract class status : PX.Data.BQL.BqlString.Field<status> { }
		}

		[PXHidden]
		public abstract class ProjectIssue : PXBqlTable, IBqlTable
		{
			[PXHidden]
			public abstract class ProjectId : PX.Data.BQL.BqlInt.Field<ProjectId> { }

			[PXHidden]
			public abstract class status : PX.Data.BQL.BqlString.Field<status> { }
		}

		[PXHidden]
		public abstract class Submittal : PXBqlTable, IBqlTable
		{
			[PXHidden]
			public abstract class ProjectId : PX.Data.BQL.BqlInt.Field<ProjectId> { }
		}
	}
}
