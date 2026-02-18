#nullable enable

using System;
using PX.Data;
using PX.Data.BQL;

namespace PX.Commerce.Objects;

/// <summary>
/// Projection DAC for matrix options mapping, aggregating the latest modification date per SyncID.
/// </summary>
[PXHidden]
[PXProjection(typeof(
	Select4<
		BCMatrixOptionsMapping,
		Aggregate<
			GroupBy<BCMatrixOptionsMapping.syncID,
			Max<BCMatrixOptionsMapping.lastModifiedDateTime>>>>), Persistent = false)]
[Serializable]
public class BCMatrixOptionsMappingProjection : PXBqlTable, IBqlTable
{
	#region SyncID

	/// <inheritdoc cref="BCMatrixOptionsMapping.SyncID"/>
	[PXDBInt(BqlField = typeof(BCMatrixOptionsMapping.syncID))]
	public virtual int? SyncID { get; set; }

	/// <inheritdoc cref="SyncID"/>
	public abstract class syncID : BqlType<IBqlInt, int>.Field<syncID> { }
	#endregion

	#region LastModifiedDateTime
	/// <inheritdoc cref="BCMatrixOptionsMapping.LastModifiedDateTime"/>

	[PXDBDateAndTime(BqlField = typeof(BCMatrixOptionsMapping.lastModifiedDateTime))]
	public virtual DateTime? LastModifiedDateTime { get; set; }

	/// <inheritdoc cref="LastModifiedDateTime"/>
	public abstract class lastModifiedDateTime : BqlType<IBqlDateTime, DateTime>.Field<lastModifiedDateTime> { }
	#endregion
}
