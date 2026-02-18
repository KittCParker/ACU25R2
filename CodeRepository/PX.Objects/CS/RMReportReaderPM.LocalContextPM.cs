using System.Collections.Generic;
using PX.Common;
using PX.CS;
using PX.Data;
using PX.Objects.PM;
using LightProject = PX.Objects.CS.LightDAC.Contract;
using LightTask = PX.Objects.CS.LightDAC.PMTask;

namespace PX.Objects.CS
{
	// Acuminator disable once PX1016 ExtensionDoesNotDeclareIsActiveMethod extension should be constantly active
	public partial class RMReportReaderPM : PXGraphExtension<RMReportReaderGL, RMReportReader>
    {
		// Local context are structs to reduce memory allocations count when the code is executed sequentially

		/// <summary>
		/// A local PM reports' context used during iteration over tasks.
		/// </summary>
		private readonly struct TaskIterationContext
		{
			public SharedContextPM SharedContext { get; }

			public PMAccountGroup CurrentAccountGroup { get; }

			public int AccountGroupIndex { get; }

			public NestedDictionary<string, int, (int ProjectID, int InventoryID), Dictionary<string, PMHistory>> AccountGroupDict { get; }

			public TaskIterationContext(SharedContextPM sharedContext, PMAccountGroup currentAccountGroup, int accountGroupIndex,
										NestedDictionary<string, int, (int ProjectID, int InventoryID), Dictionary<string, PMHistory>> accountGroupDict)
			{
				SharedContext = sharedContext;
				CurrentAccountGroup = currentAccountGroup;
				AccountGroupIndex = accountGroupIndex;
				AccountGroupDict = accountGroupDict;
			}

			public void TaskIterationNoClosures(int taskIndex) => TaskIteration(this, taskIndex);
		}


		/// <summary>
		/// A local PM reports' context used during iteration over cost codes.
		/// </summary>
		private readonly struct CostCodeIterationContextPM
		{
			public SharedContextPM SharedContext { get; }

			public PMAccountGroup CurrentAccountGroup { get; }

			public int AccountGroupIndex { get; }

			public LightTask CurrentTask { get; }

			public int TaskIndex { get; }

			public LightProject CurrentProject { get; }

			public int ProjectIndex { get; }

			public NestedDictionary<int, (int ProjectID, int InventoryID), Dictionary<string, PMHistory>> TaskDict { get; }

			public CostCodeIterationContextPM(SharedContextPM sharedContext, PMAccountGroup currentAccountGroup, int accountGroupIndex, LightTask currentTask, int taskIndex,
											  LightProject currentProject, int projectIndex,
											  NestedDictionary<int, (int ProjectID, int InventoryID), Dictionary<string, PMHistory>> taskDict)
			{
				SharedContext = sharedContext;

				CurrentAccountGroup = currentAccountGroup;
				AccountGroupIndex = accountGroupIndex;

				CurrentTask = currentTask;
				TaskIndex = taskIndex;

				CurrentProject = currentProject;
				ProjectIndex = projectIndex;

				TaskDict = taskDict;
			}

			public void CostCodeIterationNoClosures(int costCodeIndex) => CostCodeIteration(this, costCodeIndex);
		}


		/// <summary>
		/// A local PM reports' context used during iteration over inventory items.
		/// </summary>
		private readonly struct InventoryItemIterationContextPM
		{
			public SharedContextPM SharedContext { get; }

			public PMAccountGroup CurrentAccountGroup { get; }

			public int AccountGroupIndex { get; }

			public LightTask CurrentTask { get; }

			public int TaskIndex { get; }

			public LightProject CurrentProject { get; }

			public int ProjectIndex { get; }

			public PMCostCode CurrentCostCode { get; }

			public Dictionary<(int ProjectID, int InventoryID), Dictionary<string, PMHistory>> CostDict { get; }

			public InventoryItemIterationContextPM(in CostCodeIterationContextPM costCodeIterationContext, PMCostCode currentCostCode,
												   Dictionary<(int ProjectID, int InventoryID), Dictionary<string, PMHistory>> costDict)
			{
				SharedContext = costCodeIterationContext.SharedContext;

				CurrentAccountGroup = costCodeIterationContext.CurrentAccountGroup;
				AccountGroupIndex = costCodeIterationContext.AccountGroupIndex;

				CurrentTask = costCodeIterationContext.CurrentTask;
				TaskIndex = costCodeIterationContext.TaskIndex;

				CurrentProject = costCodeIterationContext.CurrentProject;
				ProjectIndex = costCodeIterationContext.ProjectIndex;

				CurrentCostCode = currentCostCode;
				CostDict = costDict;
			}

			public void InvItemIterationNoClosures(int itemIndex) => InvItemIteration(this, itemIndex);
		}
	}
}
