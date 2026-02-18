using System;
using System.Linq;

using PX.Data;
using PX.Objects.EP;
using PX.Objects.IN;

namespace PX.Objects.PM
{
	[PXDBInt]
	[PXUIField(DisplayName = "Labor Item")]
	public class PMLaborItemAttribute : PXEntityAttribute, IPXFieldDefaultingSubscriber
	{
		protected Type projectField;
		protected Type earningTypeField;
		protected Type employeeSearch;

		public PMLaborItemAttribute(Type project, Type earningType, Type employeeSearch)
		{
			this.projectField = project;
			this.earningTypeField = earningType;
			this.employeeSearch = employeeSearch;

			PXDimensionSelectorAttribute select = new PXDimensionSelectorAttribute(InventoryAttribute.DimensionName, typeof(Search<InventoryItem.inventoryID, Where<InventoryItem.itemType, Equal<INItemTypes.laborItem>, And<Match<Current<AccessInfo.userName>>>>>), typeof(InventoryItem.inventoryCD));
			
			_Attributes.Add(select);
			_SelAttrIndex = _Attributes.IndexOf(select);
		}

		public virtual void FieldDefaulting(PXCache sender, PXFieldDefaultingEventArgs e)
		{
			EPEmployee employee = null;

			if (employeeSearch != null)
			{
				BqlCommand cmd = BqlCommand.CreateInstance(employeeSearch);
				PXView view = new PXView(sender.Graph, false, cmd);

				employee = view.SelectSingle() as EPEmployee;
			}

			if (employee != null && projectField != null && earningTypeField != null)
			{
				int? projectID = (int?)sender.GetValue(e.Row, projectField.Name);
				string earningType = (string)sender.GetValue(e.Row, earningTypeField.Name);
				int? laborItem = (int?)sender.GetValue(e.Row, FieldName);

				if (sender.Graph.IsImportFromExcel && laborItem != null)
				{
					e.NewValue = laborItem;
				}
				else
				{
				e.NewValue = GetDefaultLaborItem(sender.Graph, employee, earningType, projectID);
				}
			}
		}

		public virtual int? GetDefaultLaborItem(PXGraph graph, EPEmployee employee, string earningType, int? projectID)
		{
			if (employee == null)
				return null;

			int? result = null;

			if (ProjectDefaultAttribute.IsProject(graph, projectID))
			{
				result = EPContractRate.GetProjectLaborClassID(graph, projectID.Value, employee.BAccountID.Value, earningType);
			}

			if (result == null)
			{
				result = EPEmployeeClassLaborMatrix.GetLaborClassID(graph, employee.BAccountID, earningType);
			}

			if (result == null)
			{
				result = employee.LabourItemID;
			}

			return result;
		}
	}

	public class LaborItemIsInactiveAttribute : PXRestrictorAttribute
	{
		public LaborItemIsInactiveAttribute() : base(
			typeof(Where<InventoryItem.itemStatus, NotEqual<InventoryItemStatus.inactive>>),
			Warnings.LaborItemIsInactive,
			typeof(InventoryItem.inventoryCD))
		{
			ShowWarning = true;
			SuppressVerify = true;
		}
	}

	[LaborItemIsInactive]
	public class PMActiveLaborItemAttribute : PMLaborItemAttribute
	{
		public PMActiveLaborItemAttribute(Type project, Type earningType, Type employeeSearch) : base(project, earningType, employeeSearch) { }

		public static void VerifyLaborItem<Field>(PXCache sender, object record)
			where Field : IBqlField
		{
			object value = sender.GetValue<Field>(record);
			PMActiveLaborItemAttribute attr =
								sender
									.GetAttributes<Field>()
									.OfType<PMActiveLaborItemAttribute>()
									.FirstOrDefault();
			attr?.VerifyItemStatus<Field>(sender, new PXFieldVerifyingEventArgs(record, value, true));
		}

		private void VerifyItemStatus<Field>(PXCache sender, PXFieldVerifyingEventArgs e)
			where Field : IBqlField
		{
			try
			{
				var statusRestrictor = GetAttribute<LaborItemIsInactiveAttribute>();
				statusRestrictor?.Verify(sender, e, true);
			}
			catch (PXSetPropertyException ex)
			{
				PXFieldState state = (PXFieldState)sender.GetStateExt<Field>(e.Row);
				PXUIFieldAttribute.SetError<Field>(sender, e.Row, ex.Message, (string)state?.Value);
				throw;
			}
		}
	}
}
