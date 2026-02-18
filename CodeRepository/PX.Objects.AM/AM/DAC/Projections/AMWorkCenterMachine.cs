#nullable enable
using PX.Data;
using PX.Data.BQL.Fluent;
using PX.Objects.AM.Attributes;
using PX.Objects.IN;
using System;

namespace PX.Objects.AM.Projections
{
	/// <summary>
	/// PXProjection using <see cref="AMWCMach"/>, <see cref="AMWCMachCury"/>, <see cref="AMMach"/>, and <see cref="AMMachCurySettings"/>.
	/// </summary>
	[PXHidden]
	[PXProjection(typeof(SelectFrom<AMWCMach>
				.LeftJoin<AMWCCurySettings>
					.On<AMWCCurySettings.detailID.IsEqual<AMWCMach.machID>
						.And<AMWCCurySettings.wcID.IsEqual<AMWCMach.wcID>>>
				.InnerJoin<AMMach>
					.On<AMWCMach.machID.IsEqual<AMMach.machID>>
				.LeftJoin<AMMachCurySettings>
					.On<AMMachCurySettings.FK.Machine>))]
	public class AMWorkCenterMachine : PXBqlTable, IBqlTable
	{
		#region MachID (AMWCMach.MachID)
		/// <inheritdoc cref="AMWCMach.MachID"/>
		public abstract class machID : PX.Data.BQL.BqlString.Field<machID> { }

		/// <inheritdoc cref="AMWCMach.MachID"/>
		[PXDBString(30, IsKey = true, IsUnicode = true, BqlField = typeof(AMWCMach.machID))]
		[PXUIField(DisplayName = "Machine ID")]
		public virtual string? MachID { get; set; }
		#endregion
		#region wcID (AMWCMach.WcID)
		/// <inheritdoc cref="AMWCMach.WcID"/>
		public abstract class wcID : PX.Data.BQL.BqlString.Field<wcID> { }

		/// <inheritdoc cref="AMWCMach.WcID"/>
		[WorkCenterIDField(IsKey = true, BqlField = typeof(AMWCMach.wcID))]
		public virtual string? WcID { get; set; }
		#endregion
		#region NoteID (AMWCMach.NoteID)
		public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }

		[PXDBGuid(BqlField = typeof(AMWCMach.noteID))]
		public virtual Guid? NoteID { get; set; }
		#endregion
		#region MachineOverride (AMWCMach.MachineOverride)
		/// <inheritdoc cref="AMWCMach.MachineOverride"/>
		public abstract class machineOverride : PX.Data.BQL.BqlBool.Field<machineOverride> { }

		/// <inheritdoc cref="AMWCMach.MachineOverride"/>
		[PXDBBool(BqlField = typeof(AMWCMach.machineOverride))]
		[PXUIField(DisplayName = "Machine Override")]
		public virtual Boolean? MachineOverride { get; set; }
		#endregion
		#region ActiveFlg (AMMach.ActiveFlg)
		/// <inheritdoc cref="AMMach.ActiveFlg"/>
		public abstract class activeFlg : PX.Data.BQL.BqlBool.Field<activeFlg> { }

		/// <inheritdoc cref="AMMach.ActiveFlg"/>
		[PXDBBool(BqlField = typeof(AMMach.activeFlg))]
		[PXUIField(DisplayName = "Active")]
		public virtual bool? ActiveFlg { get; set; }
		#endregion
		#region WCMachAcctID (AMWCMach.MachAcctID)
		/// <inheritdoc cref="AMWCMach.MachAcctID"/>
		public abstract class wCMachAcctID : PX.Data.BQL.BqlInt.Field<wCMachAcctID> { }

		/// <inheritdoc cref="AMWCMach.MachAcctID"/>
		[PXDBInt(BqlField = typeof(AMWCMach.machAcctID))]
		[PXUIField(DisplayName = "Machine Account")]
		public virtual Int32? WCMachAcctID { get; set; }
		#endregion
		#region WCMachSubID (AMWCMach.MachSubID)
		/// <inheritdoc cref="AMWCMach.MachSubID"/>
		public abstract class wCMachSubID : PX.Data.BQL.BqlInt.Field<wCMachSubID> { }

		/// <inheritdoc cref="AMWCMach.MachSubID"/>
		[PXDBInt(BqlField = typeof(AMWCMach.machSubID))]
		[PXUIField(DisplayName = "Machine Subaccount")]
		public virtual Int32? WCMachSubID { get; set; }
		#endregion
		#region MachAcctID (AMMach.MachAcctID)
		/// <inheritdoc cref="AMMach.MachAcctID"/>
		public abstract class machAcctID : PX.Data.BQL.BqlInt.Field<machAcctID> { }

		/// <inheritdoc cref="AMMach.MachAcctID"/>
		[PXDBInt(BqlField = typeof(AMMach.machAcctID))]
		[PXUIField(DisplayName = "Machine Account")]
		public virtual Int32? MachAcctID { get; set; }
		#endregion
		#region MachSubID (AMMach.MachSubID)
		/// <inheritdoc cref="AMMach.MachSubID"/>
		public abstract class machSubID : PX.Data.BQL.BqlInt.Field<machSubID> { }

		/// <inheritdoc cref="AMMach.MachSubID"/>
		[PXDBInt(BqlField = typeof(AMMach.machSubID))]
		[PXUIField(DisplayName = "Machine Subaccount")]
		public virtual Int32? MachSubID { get; set; }
		#endregion
		#region StdCostWorkcenter (AMWCCurySettings.StdCost)
		/// <inheritdoc cref="AMWCCurySettings.StdCost"/>
		public abstract class stdCostWorkcenter : PX.Data.BQL.BqlDecimal.Field<stdCostWorkcenter> { }

		/// <inheritdoc cref="AMWCCurySettings.StdCost"/>
		[PXDBPriceCost(BqlField = typeof(AMWCCurySettings.stdCost))]
		[PXUIField(DisplayName = "Standard Cost")]
		public virtual decimal? StdCostWorkcenter { get; set; }
		#endregion
		#region CuryIDWorkcenter
		/// <inheritdoc cref="AMWCCurySettings.CuryID"/>
		public abstract class curyIDWorkcenter : PX.Data.BQL.BqlString.Field<curyIDWorkcenter> { }

		/// <inheritdoc cref="AMWCCurySettings.CuryID"/>
		[PXDBString(IsUnicode = true, BqlField = typeof(AMWCCurySettings.curyID))]
		[PXUIField(DisplayName = "Currency")]
		public virtual string? CuryIDWorkcenter { get; set; }
		#endregion
		#region StdCostMachine (AMMachCurySettings.StdCost)
		/// <inheritdoc cref="AMMachCurySettings.StdCost"/>
		public abstract class stdCostMachine : PX.Data.BQL.BqlDecimal.Field<stdCostMachine> { }

		/// <inheritdoc cref="AMMachCurySettings.StdCost"/>
		[PXDBPriceCost(BqlField = typeof(AMMachCurySettings.stdCost))]
		[PXUIField(DisplayName = "Standard Cost")]
		public virtual decimal? StdCostMachine { get; set; }
		#endregion
		#region CuryIDMachine
		/// <inheritdoc cref="AMMachCurySettings.CuryID"/>
		public abstract class curyIDMachine : PX.Data.BQL.BqlString.Field<curyIDMachine> { }

		/// <inheritdoc cref="AMMachCurySettings.CuryID"/>
		[PXDBString(IsUnicode = true, BqlField = typeof(AMMachCurySettings.curyID))]
		[PXUIField(DisplayName = "Currency")]
		public virtual string? CuryIDMachine { get; set; }
		#endregion
	}
}
