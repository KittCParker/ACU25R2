using System;
using PX.Data;
using PX.CS;

namespace PX.Objects.CS
{
	/// <summary>
	/// Row Set with default for GL
	/// </summary>
	[Serializable]
	[PXPrimaryGraph(typeof(RMRowSetMaint))]
	public sealed class RMRowSetGL : PXCacheExtension<RMRowSet>
	{
		public static bool IsActive() => true;

		#region Type
		public abstract class type : PX.Data.BQL.BqlString.Field<type> { }
		protected String _Type;

		/// <summary>
		/// Type of Row Set
		/// </summary>
		[PXDBString(2, IsFixed = true)]
		[RMType.List()]
		[PXDefault(CS.RMType.GL, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Type", Required = true, Visibility = PXUIVisibility.SelectorVisible)]
		public String Type
		{
			get
			{
				return this._Type;
			}
			set
			{
				this._Type = value;
			}
		}
		#endregion		
	}

	/// <summary>
	/// New Row Set panel with default for GL row set
	/// </summary>
	[Serializable]
	[PXPrimaryGraph(typeof(RMRowSetMaint))]
	public sealed class NewRowSetPanelGL : PXCacheExtension<RMNewRowSetPanel>
	{
		public static bool IsActive() => true;

		#region Type
		public abstract class type : PX.Data.BQL.BqlString.Field<type> { }
		/// <summary>
		/// Type of Row Set
		/// </summary>
		[PXString(2, IsFixed = true)]
		[RMType.List()]
		[PXDefault(CS.RMType.GL, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Type", Required = true, Visibility = PXUIVisibility.SelectorVisible)]
		public String Type { get; set; }
		#endregion
	}
}
