using System;
using CommonServiceLocator;
using PX.Data;
using PX.Objects.GL.FinPeriods;
using PX.Objects.GL.FinPeriods.TableDefinition;

namespace PX.Objects.PM
{
	/// <summary>
	/// Attribute for date fields that verifies if the selected date belongs to a valid financial period.
	/// It checks if the financial period exists, is active, and is not closed.
	/// If any of these conditions are not met, it sets an appropriate error or warning on the field.
	/// </summary>
	/// <remarks>
	/// This attribute should be used in conjunction with [PXDBDate] for database fields
	/// or [PXDate] for non-database fields, and [PXUIField] for UI representation.
	/// 
	/// Example usage:
	/// [PMFinPeriodDateValidation]
	/// [PXDBDate]
	/// [PXUIField(DisplayName = "Date")]
	/// public virtual DateTime? Date { get; set; }
	/// </remarks>
	public class PMFinPeriodDateValidationAttribute : PXEventSubscriberAttribute, IPXFieldVerifyingSubscriber
	{
		public PMFinPeriodDateValidationAttribute()
		{
		}

		public virtual void FieldVerifying(PXCache sender, PXFieldVerifyingEventArgs e)
		{
			if (e.NewValue is DateTime date)
			{
				CheckDate(sender, e.Row, date);
			}
		}

		protected virtual void CheckDate(PXCache cache, object row, DateTime date)
		{
			Func<PXGraph, IFinPeriodRepository> factoryFunc = (Func<PXGraph, IFinPeriodRepository>)ServiceLocator.Current.GetService(typeof(Func<PXGraph, IFinPeriodRepository>));
			IFinPeriodRepository service = factoryFunc(cache.Graph);

			string strDate = date.ToShortDateString();
			if (service != null)
			{
				try
				{
					var finperiod = service.GetFinPeriodByDate(date, PXAccess.GetParentOrganizationID(cache.Graph.Accessinfo.BranchID));
					if (finperiod == null)
					{
						PXUIFieldAttribute.SetError(cache, row, FieldName, string.Format(Messages.DateInvalidFinperiod, strDate));
					}
					else if (finperiod.Status == FinPeriod.status.Inactive)
					{
						PXUIFieldAttribute.SetWarning(cache, row, FieldName,
							string.Format(Messages.DateFinperiodInactive, strDate, PXAccess.GetParentOrganization(cache.Graph.Accessinfo.BranchID).OrganizationCD));
					}
					else if (finperiod.Status == FinPeriod.status.Closed)
					{
						PXUIFieldAttribute.SetWarning(cache, row, FieldName,
							string.Format(Messages.DateFinperiodClosed, strDate, PXAccess.GetParentOrganization(cache.Graph.Accessinfo.BranchID).OrganizationCD));
					}
				}
				catch (PXException)
				{
					PXUIFieldAttribute.SetError(cache, row, FieldName, string.Format(Messages.DateInvalidFinperiod, strDate));
				}
			}
		}
	}
}
