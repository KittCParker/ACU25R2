using PX.Data;
using PX.Objects.CR;
using Messages = PX.Objects.CR.Messages;

namespace PX.Objects.Portals.SP.DAC;

/// <summary>
/// CRActivity entity for the portal
/// </summary>
// Acuminator disable once PX1033 MissingPrimaryKeyDeclaration [Justification]
// Acuminator disable once PX1034 MissingForeignKeyDeclaration [Justification]
[PXCacheName(Messages.CRActivity)]
public class SPCRActivity : CRActivity
{
	public abstract new class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }
	public abstract new class refNoteID : PX.Data.BQL.BqlGuid.Field<refNoteID> { }
	public abstract new class isPrivate : PX.Data.BQL.BqlBool.Field<isPrivate> { }
	public abstract new class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
	public abstract new class outgoing : PX.Data.BQL.BqlBool.Field<outgoing> { }


	#region Body
	public abstract new class body : PX.Data.BQL.BqlString.Field<body> { }

	/// <summary>
	/// The HTML body of the activity.
	/// </summary>
	[PXDBText(IsUnicode = true)]
	[PXUIField(DisplayName = "Activity Details")]
	public virtual new string Body { get; set; }
	#endregion

}

[PXHidden]
public class SPCRActivityAlias : CRActivity
{
	public abstract new class refNoteID : PX.Data.BQL.BqlGuid.Field<refNoteID> { }
	public abstract new class isPrivate : PX.Data.BQL.BqlBool.Field<isPrivate> { }
	public abstract new class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
}
