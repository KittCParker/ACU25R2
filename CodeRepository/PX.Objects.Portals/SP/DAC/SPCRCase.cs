using System;
using PX.Data;
using PX.Data.BQL;
using PX.Objects.CR;

namespace PX.Objects.Portals.SP.DAC;

/// <summary>
/// CRCase entity for Portals
/// </summary>
// Acuminator disable once PX1033 MissingPrimaryKeyDeclaration [Justification]
// Acuminator disable once PX1034 MissingForeignKeyDeclaration [Justification]
[PXPrimaryGraph(typeof(SPCaseMaint))]
[PXCacheName(SPMessages.Case)]
public class SPCRCase : CRCase
{
	#region CaseCD
	public abstract new class caseCD : BqlString.Field<caseCD> { }

	/// <inheritdoc />
	[PXDBString(15, IsUnicode = true, IsKey = true, InputMask = ">CCCCCCCCCCCCCCC")]
	[PXDefault()]
	[PXUIField(DisplayName = "Case ID", Visibility = PXUIVisibility.SelectorVisible, IsReadOnly = true)]
	public override String CaseCD { get; set; }
	#endregion

	#region OwnerID
	public abstract new class ownerID : BqlString.Field<ownerID> { }
	#endregion

	#region Description
	public abstract new class description : BqlString.Field<description> { }

	/// <inheritdoc />
	[PXDBString(IsUnicode = true)]
	[PXUIField(DisplayName = "Description")]
	public override String Description { get; set; }
	#endregion

	#region LastMessage
	public abstract class lastMessage : BqlString.Field<lastMessage> { }

	/// <summary>
	/// Last message of case conversation.
	/// </summary>
	[PXString]
	[PXUIField(DisplayName = "", IsReadOnly = true)]
	public virtual string LastMessage { get; set; }
	#endregion

	public abstract new class isActive : BqlBool.Field<isActive> { }

}
