using PX.Data;
using PX.Data.BQL.Fluent;
using System;

namespace PX.Objects.FS
{
	/// <exclude/>
	#region PXProjection
	[Serializable]
	[PXProjection(typeof(SelectFrom<FSSkill>))]
	#endregion

	[PXCacheName(TX.TableName.EmployeeSkill)]
	public class SchedulerEmployeeSkill : PXBqlTable, IBqlTable
	{
		#region SkillID
		public abstract class skillID : PX.Data.BQL.BqlInt.Field<skillID> { }
		[PXDBInt(BqlField = typeof(FSSkill.skillID))]
		[PXSelector(typeof(FSSkill.skillID), SubstituteKey = typeof(FSSkill.skillCD), DescriptionField = typeof(FSSkill.descr))]
		[PXUIField(DisplayName = TX.CalendarMessages.EMPLOYEE_SKILL_ID)]
		public virtual int? SkillID { get; set; }
		#endregion
		#region SkillCD
		public abstract class skillCD : PX.Data.BQL.BqlString.Field<skillCD> { }
		[PXDBString(BqlField = typeof(FSSkill.skillCD))]
		public virtual string SkillCD { get; set; }
		#endregion
		#region Descr
		public abstract class descr : PX.Data.BQL.BqlString.Field<descr> { }
		[PXDBString(BqlField = typeof(FSSkill.descr))]
		[PXUIField(DisplayName = TX.CalendarMessages.EMPLOYEE_SKILL_DESCR, Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string Descr { get; set; }
		#endregion
	}
}
