using System;
using PX.Data;

namespace PX.Objects.FS
{
    [Serializable]
    public class FSActivationContractFilter : PXBqlTable, PX.Data.IBqlTable
    {
        #region ActivationDate
        public abstract class activationDate : PX.Data.BQL.BqlDateTime.Field<activationDate> { }

        [PXDate]
        [PXDefault(typeof(AccessInfo.businessDate))]
        [PXUIField(DisplayName = "Activation Date", Visibility = PXUIVisibility.SelectorVisible)]
        public virtual DateTime? ActivationDate { get; set; }
        #endregion
    }

    [Serializable]
    public class FSTerminateContractFilter : PXBqlTable, PX.Data.IBqlTable
    {
        #region CancelationDate
        public abstract class cancelationDate : PX.Data.BQL.BqlDateTime.Field<cancelationDate> { }

        [PXDate]
        [PXDefault(typeof(AccessInfo.businessDate))]
        [PXUIField(DisplayName = "Cancellation Date", Visibility = PXUIVisibility.SelectorVisible)]
        public virtual DateTime? CancelationDate { get; set; }
        #endregion
    }

    [Serializable]
    public class FSSuspendContractFilter : PXBqlTable, PX.Data.IBqlTable
    {
        #region SuspensionDate
        public abstract class suspensionDate : PX.Data.BQL.BqlDateTime.Field<suspensionDate> { }

        [PXDate]
        [PXDefault(typeof(AccessInfo.businessDate))]
        [PXUIField(DisplayName = "Suspension Date", Visibility = PXUIVisibility.SelectorVisible)]
        public virtual DateTime? SuspensionDate { get; set; }
        #endregion
    }

	[Serializable]
	public class FSCopyContractFilter : PXBqlTable, PX.Data.IBqlTable
	{
		#region StartDate
		public abstract class startDate : PX.Data.BQL.BqlDateTime.Field<startDate> { }

		[PXDate]
		[PXDefault(typeof(AccessInfo.businessDate))]
		[PXUIField(DisplayName = "Start Date", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual DateTime? StartDate { get; set; }
		#endregion
		#region RefNbr
		public abstract class refNbr : PX.Data.BQL.BqlString.Field<refNbr> { }
		// Acuminator disable once PX1007 NoXmlCommentForPublicEntityOrDacProperty to be documented later
		[PXString(15, IsUnicode = true, InputMask = ">CCCCCCCCCCCCCCC")]
		[PXUIField(DisplayName = "Service Contract ID", Visible = true, Enabled = true)]
		public virtual string RefNbr { get; set; }
		#endregion
	}

	[Serializable]
    public class ActiveSchedule : FSSchedule
    {
        #region RefNbr
        [PXDBString(15, IsUnicode = true, IsKey = true, InputMask = ">CCCCCCCCCCCCCCC")]
        [PXUIField(DisplayName = "Ref. Nbr.", Visibility = PXUIVisibility.SelectorVisible, Enabled = false)]
        [PXSelector(typeof(Search<FSSchedule.refNbr>))]
        public override string RefNbr { get; set; }
        #endregion   
        #region RecurrenceDescription
        [PXDBString(int.MaxValue, IsUnicode = false)]
        [PXUIField(DisplayName = "Recurrence Description", Enabled = false)]
        public override string RecurrenceDescription { get; set; }
        #endregion
        #region ChangeRecurrence
        public abstract class changeRecurrence : PX.Data.BQL.BqlBool.Field<changeRecurrence> { }

        [PXBool]
        [PXUIField(DisplayName = "Change Recurrence")]
        public virtual bool? ChangeRecurrence { get; set; }
        #endregion
        #region EffectiveRecurrenceStartDate
        public abstract class effectiveRecurrenceStartDate : PX.Data.BQL.BqlDateTime.Field<effectiveRecurrenceStartDate> { }

        [PXDate]
        [PXUIField(DisplayName = "Effective Recurrence Start Date", Visibility = PXUIVisibility.SelectorVisible, Required = true)]
        [PXUIEnabled(typeof(Where<changeRecurrence, Equal<True>>))]
        public virtual DateTime? EffectiveRecurrenceStartDate { get; set; }
        #endregion
        #region NextExecution
        public abstract class nextExecution : PX.Data.BQL.BqlDateTime.Field<nextExecution> { }

        [PXDate]
        [PXUIField(DisplayName = "Next Execution", Visibility = PXUIVisibility.SelectorVisible, Enabled = false)]
        public virtual DateTime? NextExecution { get; set; }
        #endregion

        public ActiveSchedule()
        {
        }
    }
}
