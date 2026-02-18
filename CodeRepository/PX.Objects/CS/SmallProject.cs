using PX.Data;
using PX.Data.EP;
using PX.Objects.CT;
using System;

namespace PX.Objects.CS.LightDAC
{
	/// <summary>the small version of  <see cref="PM.PMProject" /></summary>
	[PXHidden]
	public class Contract : PXBqlTable, PX.Data.IBqlTable
	{
		#region ContractID
		public abstract class contractID : PX.Data.BQL.BqlInt.Field<contractID> { }
		[PXDBIdentity]
		public virtual Int32? ContractID { get; set; }
		#endregion
		#region BaseType
		public abstract class baseType : PX.Data.BQL.BqlString.Field<baseType> { }

		[PXDBString(1, IsFixed = true, IsKey = true)]
		[CTPRType.List]
		public virtual string BaseType { get; set; }
		#endregion
		#region ContractCD
		public abstract class contractCD : PX.Data.BQL.BqlString.Field<contractCD> { }
		[PXDimension(PM.ProjectAttribute.DimensionName)]
		[PXDBString(IsUnicode = true, IsKey = true, InputMask = "")]
		public virtual String ContractCD { get; set; }
		#endregion
		#region Description
		public abstract class description : PX.Data.BQL.BqlString.Field<description> { }
		[PXDBLocalizableString(255, IsUnicode = true)]
		public virtual String Description { get; set; }
		#endregion
		#region Hold
		public abstract class hold : PX.Data.BQL.BqlBool.Field<hold> { }

		[PXDBBool]
		public virtual bool? Hold { get; set; }
		#endregion
		#region IsActive
		public abstract class isActive : PX.Data.BQL.BqlBool.Field<isActive> { }
		[PXDBBool()]
			public virtual Boolean? IsActive { get; set; }
		#endregion

		#region NonProject
		public abstract class nonProject : PX.Data.BQL.BqlBool.Field<nonProject> { }
		[PXDBBool()]
		public virtual Boolean? NonProject { get; set; }
		#endregion
	}

	/// <summary>the small version of <see cref="PM.PMTask" /></summary>
	[PXHidden]
	public class PMTask : PXBqlTable, PX.Data.IBqlTable
	{
		#region ProjectID
		public abstract class projectID : PX.Data.BQL.BqlInt.Field<projectID> { }

		[PM.Project(DisplayName = "Project ID", IsKey = true, DirtyRead = true)]
		[PXParent(typeof(Select<Contract, Where<Contract.contractID, Equal<Current<projectID>>>>))]
		public virtual Int32? ProjectID { get; set; }
		#endregion
		#region TaskID
		public abstract class taskID : PX.Data.BQL.BqlInt.Field<taskID> { }
		[PXDBIdentity()]
		public virtual Int32? TaskID { get; set; }
		#endregion
		#region TaskCD
		public abstract class taskCD : PX.Data.BQL.BqlString.Field<taskCD> { }
		[PXDimension(PM.ProjectTaskAttribute.DimensionName)]
		[PXDBString(IsUnicode = true, IsKey = true, InputMask = "")]
		public virtual String TaskCD { get; set; }
		#endregion
		#region Description
		public abstract class description : PX.Data.BQL.BqlString.Field<description> { }
		[PXDBLocalizableString(250, IsUnicode = true)]
		public virtual String Description { get; set; }
		#endregion
		#region IsActive
		public abstract class isActive : PX.Data.BQL.BqlBool.Field<isActive> { }
		[PXDBBool()]
		public virtual Boolean? IsActive { get; set; }
		#endregion
		#region IsCompleted
		public abstract class isCompleted : PX.Data.BQL.BqlBool.Field<isCompleted> { }
		[PXDBBool()]
		public virtual Boolean? IsCompleted { get; set; }
		#endregion
	}
}
