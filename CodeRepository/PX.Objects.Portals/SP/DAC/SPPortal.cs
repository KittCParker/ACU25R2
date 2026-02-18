using System;
using System.Diagnostics;
using PX.Data;
using PX.Data.BQL;
using PX.Data.BQL.Fluent;
using PX.Data.EP;
using PX.Data.ReferentialIntegrity.Attributes;
using PX.EP;
using PX.Objects.CA;
using PX.Objects.CR;
using PX.Objects.CR.Extensions;
using PX.Objects.CS;
using PX.Objects.GL;
using PX.Objects.GL.Attributes;
using PX.Objects.GL.DAC;
using PX.Objects.SO;
using PX.SM;


namespace PX.Objects.Portals
{
	/// <summary>
	/// Represents a Portal Configuration (corresponds to the <see cref="SPPortalMaint"/> graph).
	/// </summary>
	// Acuminator disable once PX1034 MissingForeignKeyDeclaration [Justification]
	[PXCacheName("Portal Configuration")]
	[PXPrimaryGraph(typeof(SPPortalMaint))]
	[DebuggerDisplay("{GetType().Name,nq}: PortalID = {PortalID,nq}, PortalName = {PortalName}")]
	public class SPPortal : PXBqlTable, IBqlTable
	{
		#region Keys
		public class PK : PrimaryKeyOf<SPPortal>.By<portalID>
		{
			public static SPPortal Find(PXGraph graph, int? portalID, PKFindOptions options = PKFindOptions.None) => FindBy(graph, portalID, options);
		}
		#endregion

		#region PortalID
		/// <summary>
		/// Portal database identifier.
		/// </summary>
		[PXDBIdentity]
		public int? PortalID { get; set; }
		public abstract class portalID : PX.Data.BQL.BqlInt.Field<portalID> { }
		#endregion

		#region PortalName
		/// <summary>
		/// A user-friendly name of the portal. 
		/// </summary>
		[PXDBString(20, IsUnicode = true, IsKey = true)]
		[PXUIField(DisplayName = "Portal Name", Visibility = PXUIVisibility.SelectorVisible, Enabled = true)]
		[PXDefault]
		[PXFieldDescription]
		[PXSelector(typeof(portalName))]
		public virtual string? PortalName { get; set; }
		public abstract class portalName : PX.Data.BQL.BqlString.Field<portalName> { }
		#endregion

		#region PortalDescription
		/// <summary>
		/// Description of the portal.
		/// </summary>
		[PXDBString(256, IsUnicode = true)]
		[PXUIField(DisplayName = "Portal Description", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string? PortalDescription { get; set; }
		public abstract class portalDescription : PX.Data.BQL.BqlString.Field<portalDescription> { }
		#endregion

		#region IsActive
		/// <summary>
		/// Determines whether the portal is accessible.
		/// </summary>
		[PXDBBool]
		[PXUIField(DisplayName = "Online")]
		[PXDefault(true)]
		public virtual bool? IsActive { get; set; }
		public abstract class isActive : PX.Data.BQL.BqlBool.Field<isActive> { }
		#endregion

		#region PortalURL
		/// <summary>
		/// Public URL of the Portal.
		/// </summary>
		[PXDBString(256, IsUnicode = true)]
		[PXUIField(DisplayName = "Portal URL", Visibility = PXUIVisibility.SelectorVisible)]
		[PXDefault]
		[PXUIRequired(typeof(Where<SPPortal.isActive.IsEqual<True>>))]
		public virtual string? PortalURL { get; set; }
		public abstract class portalURL : PX.Data.BQL.BqlString.Field<portalURL> { }
		#endregion

		#region LoginTypeID

		/// <summary>
		/// The type of the user login.
		/// </summary>
		/// <value>
		/// Corresponds to the <see cref="EPLoginType.LoginTypeID"/> field.
		/// </value>
		[PXDBInt]
		[PXUIField(DisplayName = "User Type")]
		[PXSelector(typeof(
			SelectFrom<EPLoginType>
			.Where<EPLoginType.entity.IsEqual<EPLoginType.entity.contact>>
			.SearchFor<EPLoginType.loginTypeID>),
			SubstituteKey = typeof(EPLoginType.loginTypeName))]
		[PXDefault]

		public virtual int? LoginTypeID { get; set; }
		public abstract class loginTypeID : PX.Data.BQL.BqlInt.Field<loginTypeID> { }
		#endregion

		#region AccessRole
		/// <summary>
		/// The name of the <see cref="PX.SM.Roles">Role</see> to be used to grant users access to this portal.
		/// </summary>
		/// <value>
		/// Corresponds to the <see cref="PX.SM.Roles.Rolename"/> field.
		/// </value>
		[PXDBString(64, IsUnicode = true)]
		[PXUIField(DisplayName = "Portal Access Role")]
		[PXSelector(typeof(
			SelectFrom<PX.SM.Roles>
			.LeftJoin<EPLoginTypeAllowsRole>
				.On<PX.SM.Roles.rolename.IsEqual<EPLoginTypeAllowsRole.rolename>>
				.Where<EPLoginTypeAllowsRole.loginTypeID.IsEqual<SPPortal.loginTypeID.FromCurrent>>
			.SearchFor<PX.SM.Roles.rolename>),
			DescriptionField = typeof(PX.SM.Roles.descr))]
		[PXDefault]
		[PXFormula(typeof(Default<loginTypeID>))]
		public virtual string? AccessRole { get; set; }
		public abstract class accessRole : PX.Data.BQL.BqlString.Field<accessRole> { }
		#endregion

		#region DefaultOrderType
		/// <summary>
		/// The type of the Sales Orders that are created from the portal. 
		/// </summary>
		/// <value>
		/// Corresponds to the <see cref="SOOrderType.OrderType"/> field. 
		/// </value>
		[PXDBString(2, IsFixed = true, InputMask = ">aa")]
		[PXDefault(SOOrderTypeConstants.SalesOrder)]
		[PXSelector(typeof(SelectFrom<SOOrderType>
			.InnerJoin<SOOrderTypeOperation>
				.On<SOOrderTypeOperation.orderType.IsEqual<SOOrderType.orderType>
				.And<SOOrderTypeOperation.operation.IsEqual<SOOrderType.defaultOperation>>>
			.Where<SOOrderType.behavior.IsIn<SOBehavior.sO, SOBehavior.qT>>
			.SearchFor<SOOrderType.orderType>))]
		[PXRestrictor(typeof(Where<SOOrderType.active.IsEqual<True>>), SO.Messages.OrderTypeInactive)]
		[PXRestrictor(typeof(Where<SOOrderType.requireShipping.IsEqual<False>.Or<FeatureInstalled<FeaturesSet.inventory>>>), null)]
		[PXUIField(DisplayName = "Sales Order Type", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual String? DefaultOrderType { get; set; }
		public abstract class defaultOrderType : PX.Data.BQL.BqlString.Field<defaultOrderType> { }
		#endregion

		#region DefaultStockItemWareHouse
		/// <summary>
		/// Default Warehouse Stock Item
		/// </summary>
		[PXDBInt]
		[PXUIVisible(typeof(FeatureInstalled<FeaturesSet.modernPortalB2BOrdering>.And<FeatureInstalled<FeaturesSet.warehouse>>))]
		[SPWarehouseReferenceSelector(ValidateValue = true)]
		[PXUIField(DisplayName = "Default Stock Item Warehouse")]
		[PXDefault(), PXUIRequired(typeof(FeatureInstalled<FeaturesSet.modernPortalB2BOrdering>.And<FeatureInstalled<FeaturesSet.warehouse>>))]
		public virtual int? DefaultStockItemWareHouse { get; set; }
		public abstract class defaultStockItemWareHouse : BqlInt.Field<defaultStockItemWareHouse> { }
		#endregion

		#region DefaultNoNStockItemWareHouse
		/// <summary>
		/// Default Warehouse for Non-Stock Item
		/// </summary>
		[PXDBInt]
		[SPWarehouseReferenceSelector(ValidateValue = true)]
		[PXUIField(DisplayName = "Default Non-Stock Item Warehouse")]
		[PXUIVisible(typeof(FeatureInstalled<FeaturesSet.modernPortalB2BOrdering>.And<FeatureInstalled<FeaturesSet.warehouse>>))]
		[PXDefault(), PXUIRequired(typeof(FeatureInstalled<FeaturesSet.modernPortalB2BOrdering>.And<FeatureInstalled<FeaturesSet.warehouse>>))]
		public virtual int? DefaultNonStockItemWareHouse { get; set; }
		public abstract class defaultNonStockItemWareHouse : BqlInt.Field<defaultNonStockItemWareHouse> { }
		#endregion

		#region VisibleWarehouses
		/// <summary>
		/// List of available Warehouses
		/// </summary>
		[PXString]
		[PXUIField(DisplayName = "Visible Warehouses")]
		[PXIntList]
		[PXUIVisible(typeof(FeatureInstalled<FeaturesSet.modernPortalB2BOrdering>.And<FeatureInstalled<FeaturesSet.warehouse>>))]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing), PXUIRequired(typeof(FeatureInstalled<FeaturesSet.modernPortalB2BOrdering>.And<FeatureInstalled<FeaturesSet.warehouse>>))]
		public virtual string? VisibleWarehouses { get; set; }
		public abstract class visibleWarehouses : BqlString.Field<visibleWarehouses> { }
		#endregion

		#region DisplayAvailableQuantities
		/// <summary>
		/// Identifies if available quantities should be shown in the portal.
		/// </summary>
		[PXDBBool]
		[PXUIField(DisplayName = "Show Available Quantities")]
		[PXDefault(true)]
		public virtual bool? DisplayAvailableQuantities { get; set; }
		public abstract class displayAvailableQuantities : PX.Data.BQL.BqlBool.Field<displayAvailableQuantities> { }
		#endregion

		#region AllowOnlySalesUnitForPurchase
		/// <summary>
		/// Identifies if available quantities should be shown in the portal.
		/// </summary>
		[PXDBBool]
		[PXUIField(DisplayName = "Allow Only Sales Unit for Purchase")]
		[PXDefault(true, PersistingCheck = PXPersistingCheck.Nothing)]

		public virtual bool? AllowOnlySalesUnitForPurchase { get; set; }
		public abstract class allowOnlySalesUnitForPurchase : PX.Data.BQL.BqlBool.Field<allowOnlySalesUnitForPurchase> { }
		#endregion

		// TODO: Not used (OrgBAccountID used instead)-- to be deleted???
		#region RestrictByOrganizationID
		/// <summary>
		/// Company from where to retrieve the financial documents from
		/// </summary>
		[Organization(onlyActive: false, Required = false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Restrict by Organization")]
		public virtual int? RestrictByOrganizationID { get; set; }
		public abstract class restrictByOrganizationID : PX.Data.BQL.BqlInt.Field<restrictByOrganizationID> { }
		#endregion

		// TODO: Not used (DefaultBranchID) -- to be deleted???
		#region RestrictByBranchID
		/// <summary>
		/// Branch from where to retrieve the financial documents from
		/// </summary>
		[BranchOfOrganization(typeof(restrictByOrganizationID), onlyActive: false, Required = false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Restrict by Branch")]
		public virtual int? RestrictByBranchID { get; set; }
		public abstract class restrictByBranchID : PX.Data.BQL.BqlInt.Field<restrictByBranchID> { }
		#endregion

		#region OrgBAccountID
		/// <summary>
		/// Source of Financial Documents
		/// </summary>
		[OrganizationTree(typeof(restrictByOrganizationID), typeof(restrictByBranchID), onlyActive: false, Required = false)]
		[PXUIField(DisplayName = "Source of Financial Documents", Required = true)]
		[PXDefault, PXUIRequired(typeof(FeatureInstalled<FeaturesSet.modernPortalB2BOrdering>.Or<FeatureInstalled<FeaturesSet.modernPortalFinancials>>))]
		public virtual int? OrgBAccountID { get; set; }
		public abstract class orgBAccountID : PX.Data.BQL.BqlInt.Field<orgBAccountID> { }
		#endregion

		#region DefaultBranchID 
		/// <summary>
		/// Default Branch ID when creating sales orders.
		/// </summary>
		[SPBranchSelector(typeof(orgBAccountID))]
		[Branch]
		[PXUIField(DisplayName = "Default Branch")]
		[PXDefault, PXUIRequired(typeof(FeatureInstalled<FeaturesSet.modernPortalB2BOrdering>))]
		public virtual int? DefaultBranchID { get; set; }
		public abstract class defaultBranchID : PX.Data.BQL.BqlInt.Field<defaultBranchID> { }
		#endregion

		#region CaseClassID
		/// <summary>
		/// Default Case Class
		/// </summary>
		[PXDBString(10, IsUnicode = true, InputMask = ">aaaaaaaaaa")]
		[PXUIField(DisplayName = "Default Case Class")]
		[PXSelector(typeof(SelectFrom<CRCaseClass>
			.Where<CRCaseClass.isInternal.IsEqual<False>>
			.SearchFor<CRCaseClass.caseClassID>),
			DescriptionField = typeof(CRCaseClass.description))]
		[PXDefault, PXUIRequired(typeof(FeatureInstalled<FeaturesSet.modernPortalCaseManagement>))]
		public virtual String? CaseClassID { get; set; }
		public abstract class caseClassID : PX.Data.BQL.BqlString.Field<caseClassID> { }
		#endregion

		#region CaseActivityNotificationTemplateID
		/// <summary>
		/// Case Notification Template
		/// </summary>
		[PXSelector(typeof(PX.SM.Notification.notificationID), SubstituteKey = typeof(PX.SM.Notification.name))]
		[PXDBInt]
		[PXUIField(DisplayName = "Case Notification Template")]
		[PXDefault(PersistingCheck = PXPersistingCheck.Nothing)]
		public virtual int? CaseActivityNotificationTemplateID { get; set; }
		public abstract class caseActivityNotificationTemplateID : PX.Data.BQL.BqlInt.Field<caseActivityNotificationTemplateID> { }
		#endregion

		#region ContactClassID
		/// <summary>
		/// The identifier of the contact class.
		/// </summary>
		/// <value>
		/// Corresponds to the value of the <see cref="CRContactClass.ClassID"/> field.
		/// </value>
		[PXDBString(10, IsUnicode = true)]
		[PXUIField(DisplayName = "Default Contact Class")]
		[PXSelector(typeof(SelectFrom<CRContactClass>
			.Where<CRContactClass.isInternal.IsEqual<False>>
			.SearchFor<CRContactClass.classID>),
			DescriptionField = typeof(CRContactClass.description),
			CacheGlobal = true)]
		[PXDefault]
		[PXUIRequired(typeof(FeatureInstalled<FeaturesSet.modernPortalCaseManagement>))]
		public virtual String? ContactClassID { get; set; }
		public abstract class contactClassID : PX.Data.BQL.BqlString.Field<contactClassID> { }
		#endregion

		/// <summary>
		/// Processing Center
		/// </summary>
		#region ProcessingCenterID
		[PXDBString(10, IsUnicode = true)]
		[PXUIField(DisplayName = "Processing Center")]
		[PXSelector(typeof(SelectFrom<CCProcessingCenter>
			.Where<CCProcessingCenter.isActive.IsEqual<True>>
			.SearchFor<CCProcessingCenter.processingCenterID>))]
		[PXDefault]
		[PXUIRequired(typeof(FeatureInstalled<FeaturesSet.modernPortalPayments>))]
		public virtual string? ProcessingCenterID { get; set; }
		public abstract class processingCenterID : PX.Data.BQL.BqlString.Field<processingCenterID> { }
		#endregion


		#region CCPaymentMethodID
		/// <summary>
		/// The identifier of the <see cref="CA.PaymentMethod">payment method</see> to be used to pay for the sales
		/// order.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="CA.PaymentMethod.paymentMethodID"/>
		/// field. By default, the value is the default payment method of the customer.
		/// </value>'
		[PXDBString(10, IsUnicode = true)]
		[PXSelector(typeof(SelectFrom<PaymentMethod>
							.InnerJoin<CCProcessingCenterPmntMethod>
								.On<CCProcessingCenterPmntMethod.paymentMethodID.IsEqual<PaymentMethod.paymentMethodID>>
							.Where<PaymentMethod.isActive.IsEqual<True>
								.And<PaymentMethod.useForAR.IsEqual<True>
								.And<PaymentMethod.paymentType.IsEqual<PaymentMethodType.creditCard>
								.And<CCProcessingCenterPmntMethod.processingCenterID.IsEqual<processingCenterID.FromCurrent>>>>>
			.SearchFor<PaymentMethod.paymentMethodID>),
			DescriptionField = typeof(PaymentMethod.descr))]
		[PXUIField(DisplayName = "Default CC Payment Method")]
		[PXDefault]
		[PXUIRequired(typeof(FeatureInstalled<FeaturesSet.modernPortalPayments>.And<Where<eftPaymentMethodID.IsEqual<Null>>>))]
		[DependentOnField(typeof(processingCenterID), defaultOnSingleOptionInSelector: true)]
		public virtual String? CCPaymentMethodID { get; set; }
		public abstract class ccPaymentMethodID : PX.Data.BQL.BqlString.Field<ccPaymentMethodID> { }
		#endregion

		#region EFTPaymentMethodID
		/// <summary>
		/// The identifier of the <see cref="CA.PaymentMethod">payment method</see> to be used to pay for the sales
		/// order.
		/// </summary>
		/// <value>
		/// The value of this field corresponds to the value of the <see cref="CA.PaymentMethod.paymentMethodID"/>
		/// field. By default, the value is the default payment method of the customer.
		/// </value>'
		[PXDBString(10, IsUnicode = true)]
		[PXSelector(typeof(SelectFrom<PaymentMethod>
							.InnerJoin<CCProcessingCenterPmntMethod>
								.On<CCProcessingCenterPmntMethod.paymentMethodID.IsEqual<PaymentMethod.paymentMethodID>>
							.Where<PaymentMethod.isActive.IsEqual<True>
								.And<PaymentMethod.useForAR.IsEqual<True>
								.And<PaymentMethod.paymentType.IsEqual<PaymentMethodType.eft>
								.And<CCProcessingCenterPmntMethod.processingCenterID.IsEqual<processingCenterID.FromCurrent>>>>>
			.SearchFor<PaymentMethod.paymentMethodID>),
			DescriptionField = typeof(PaymentMethod.descr))]
		[PXUIField(DisplayName = "Default EFT Payment Method")]
		[PXDefault]
		[PXUIRequired(typeof(FeatureInstalled<FeaturesSet.modernPortalPayments>.And<Where<ccPaymentMethodID.IsEqual<Null>>>))]
		[DependentOnField(typeof(processingCenterID), defaultOnSingleOptionInSelector: true)]
		public virtual String? EFTPaymentMethodID { get; set; }
		public abstract class eftPaymentMethodID : PX.Data.BQL.BqlString.Field<eftPaymentMethodID> { }
		#endregion

		#region CCCashAccountID
		/// <summary>
		/// Default CC Cash Account
		/// </summary>
		[CashAccount(typeof(
			Search2<CashAccount.cashAccountID,
				InnerJoin<PaymentMethodAccount,
					On<PaymentMethodAccount.cashAccountID, Equal<CashAccount.cashAccountID>,
					And<PaymentMethodAccount.useForAR.IsEqual<True>>>>,
				Where<PaymentMethodAccount.paymentMethodID, Equal<Current<ccPaymentMethodID>>,
					And<Where<CashAccount.branchID, Equal<Current<defaultBranchID>>,
						Or<CashAccount.restrictVisibilityWithBranch, Equal<False>>>>>>))]
		[PXUIField(DisplayName = "Default CC Cash Account")]
		[PXDefault]
		[PXUIRequired(typeof(FeatureInstalled<FeaturesSet.modernPortalPayments>.And<Where<ccPaymentMethodID, NotEqual<Null>>>))]
		[DependentOnField(typeof(ccPaymentMethodID), defaultOnSingleOptionInSelector: true)]
		public virtual Int32? CCCashAccountID { get; set; }
		public abstract class ccCashAccountID : PX.Data.BQL.BqlInt.Field<ccCashAccountID> { }
		#endregion

		#region EFTCashAccountID
		/// <summary>
		/// Default EFT Cash Account
		/// </summary>
		[CashAccount(typeof(
			Search2<CashAccount.cashAccountID,
					InnerJoin<PaymentMethodAccount,
							On<PaymentMethodAccount.cashAccountID, Equal<CashAccount.cashAccountID>, And<PaymentMethodAccount.useForAR.IsEqual<True>>>>,
						Where<PaymentMethodAccount.paymentMethodID, Equal<Current<eftPaymentMethodID>>,
							And<Where<CashAccount.branchID, Equal<Current<defaultBranchID>>,
								Or<CashAccount.restrictVisibilityWithBranch, Equal<False>>>>>>))]
		[PXUIField(DisplayName = "Default EFT Cash Account")]
		[PXDefault]
		[PXUIRequired(typeof(Where<eftPaymentMethodID.IsNotEqual<Null>>))]
		[DependentOnField(typeof(eftPaymentMethodID), defaultOnSingleOptionInSelector: true)]
		public virtual Int32? EFTCashAccountID { get; set; }
		public abstract class eftCashAccountID : PX.Data.BQL.BqlInt.Field<eftCashAccountID> { }
		#endregion

		#region Portal View
		#region InterfaceTheme
		/// <summary>
		/// Theme for the portal 
		/// </summary>
		[PXDBString(IsUnicode = true, InputMask = "")]
		[PXStringList]
		[PXUIField(DisplayName = "Interface Theme")]
		[PXDefault("Default")]
		public virtual string? InterfaceTheme { get; set; }
		public abstract class interfaceTheme : PX.Data.BQL.BqlString.Field<interfaceTheme> { }
		#endregion

		#region PortalLogo
		/// <summary>
		/// Logo to be shown on the portal.
		/// </summary>
		[PXDBString(IsUnicode = true)]
		[PXUIField(DisplayName = "Portal Logo")]
		public virtual string? PortalLogo { get; set; }
		public abstract class portalLogo : PX.Data.BQL.BqlString.Field<portalLogo> { }
		#endregion

		#region CompanyNameToDisplay
		/// <summary>
		/// A user-friendly name of the portal. 
		/// </summary>
		[PXDBString]
		[PXUIField(DisplayName = "Company Name to Display")]
		public virtual string? CompanyNameToDisplay { get; set; }
		public abstract class companyNameToDisplay : PX.Data.BQL.BqlString.Field<companyNameToDisplay> { }
		#endregion

		#region SignInPageImage
		/// <summary>
		/// Image to be displayed in the sign-in page.
		/// </summary>
		[PXDBString(IsUnicode = true)]
		[PXUIField(DisplayName = "Sign-In Page Image")]
		public virtual string? SignInPageImage { get; set; }
		public abstract class signInPageImage : PX.Data.BQL.BqlString.Field<signInPageImage> { }
		#endregion

		#region PrimaryColor
		/// <summary>
		/// Primary color of the portal. 
		/// </summary>
		[PXString(30)]
		[PXUIField(DisplayName = "Primary Color")]
		[PXGeneralThemeVariable(typeof(interfaceTheme), "--primary-color")]
		public string? PrimaryColor { get; set; }
		public abstract class primaryColor : PX.Data.BQL.BqlString.Field<primaryColor> { }
		#endregion

		#region BackgroundColor
		/// <summary>
		/// Background color of the portal. 
		/// </summary>
		[PXString(30, IsUnicode = true)]
		[PXUIField(DisplayName = "Background Color")]
		[PXGeneralThemeVariable(typeof(interfaceTheme), "--background-color")]
		public string BackgroundColor { get; set; }
		public abstract class backgroundColor : PX.Data.BQL.BqlString.Field<backgroundColor> { }
		#endregion

		#region AddressLookupPluginID
		/// <summary>
		/// Address Lookup Plug-In
		/// </summary>
		/// <value>
		/// <see cref="AddressValidatorPlugin.addressValidatorPluginID"/> of a Address Lookup which will be used. 
		/// </value>
		[PXDBString(15, IsUnicode = true)]
		[PXUIField(DisplayName = "Address Lookup Plug-In", Visibility = PXUIVisibility.SelectorVisible)]
		[PXSelector(typeof(AddressValidatorPlugin.addressValidatorPluginID), DescriptionField = typeof(AddressValidatorPlugin.description), CacheGlobal = true)]
		[PXRestrictor(typeof(Where<AddressValidatorPlugin.isActive.IsEqual<True>
			.And<AddressValidatorPlugin.pluginTypeName.Contains<AddressLookupNamespaceName>>>), CS.Messages.AddressLookupPluginIsNotActive)]
		public virtual string? AddressLookupPluginID { get; set; }
		public abstract class addressLookupPluginID : BqlString.Field<addressLookupPluginID> { }
		#endregion

		#region DefaultScreenID
		/// <summary>
		/// The page that is displayed as a first page when new users log in the portal. 
		/// </summary>
		[PXDBString(8, InputMask = "CC.CC.CC.CC")]
		[PXDefault("SP000000", PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Default Home Form", Visibility = PXUIVisibility.SelectorVisible)]
		[PXSiteMapNodeSelector]
		public virtual string DefaultScreenID { get; set; }
		public abstract class defaultScreenID : PX.Data.BQL.BqlString.Field<defaultScreenID> { }
		#endregion

		#region ShowNavigation
		/// <summary>
		/// Identifies if the navigation panels (both the top and left ones) should be displayed in the portal.
		/// </summary>
		[PXDBBool]
		[PXUIField(DisplayName = "Display Navigation Panels")]
		[PXDefault(true, PersistingCheck = PXPersistingCheck.Nothing)]

		public virtual bool? ShowNavigation { get; set; }
		public abstract class showNavigation : PX.Data.BQL.BqlBool.Field<showNavigation> { }
		#endregion


		#region ShowTopMessage
		/// <summary>
		/// Identifies if a top message should be shown on SP000000.
		/// </summary>
		[PXDBBool]
		[PXUIField(DisplayName = "Display Top Message")]
		[PXDefault(true, PersistingCheck = PXPersistingCheck.Nothing)]

		public virtual bool? ShowTopMessage { get; set; }
		public abstract class showTopMessage : PX.Data.BQL.BqlBool.Field<showTopMessage> { }
		#endregion

		#region TopMessageImage
		/// <summary>
		/// Image to be displayed next to the top message text.
		/// </summary>
		[PXDBString(IsUnicode = true)]
		[PXUIField(DisplayName = "Top Message Image")]
		public virtual string? TopMessageImage { get; set; }
		public abstract class topMessageImage : PX.Data.BQL.BqlString.Field<topMessageImage> { }
		#endregion

		#region TopMessageText
		/// <summary>
		/// Text to be displayed in the top message.
		/// </summary>
		[PXDBString(IsUnicode = true)]
		[PXDefault(SPMessages.TopMessage, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Top Message Text", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string? TopMessageText { get; set; }
		public abstract class topMessageText : PX.Data.BQL.BqlString.Field<topMessageText> { }
		#endregion

		#region ShowGoToCartButton
		/// <summary>
		/// Identifies if the Go to Cart button should be shown on SP000000.
		/// </summary>
		[PXDBBool]
		[PXUIField(DisplayName = "Display Go to Cart Button")]
		[PXDefault(true, PersistingCheck = PXPersistingCheck.Nothing)]

		public virtual bool? ShowGoToCartButton { get; set; }
		public abstract class showGoToCartButton : PX.Data.BQL.BqlBool.Field<showGoToCartButton> { }
		#endregion

		#region GoToCartImage
		/// <summary>
		/// Image to be displayed next to top message text.
		/// </summary>
		[PXDBString(IsUnicode = true)]
		[PXUIField(DisplayName = "Go to Cart Image")]
		public virtual string? GoToCartImage { get; set; }
		public abstract class goToCartImage : PX.Data.BQL.BqlString.Field<goToCartImage> { }
		#endregion

		#region GoToCartText
		/// <summary>
		/// Text to be displayed in the top message.
		/// </summary>
		[PXDBString(IsUnicode = true)]
		[PXDefault(SPMessages.BrowseCatalog, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Go to Cart Text", Visibility = PXUIVisibility.SelectorVisible)]
		public virtual string? GoToCartText { get; set; }
		public abstract class goToCartText : PX.Data.BQL.BqlString.Field<goToCartText> { }
		#endregion
		#endregion

		#region CreatedByID
		[PXDBCreatedByID]
		public virtual Guid? CreatedByID { get; set; }
		public abstract class createdByID : PX.Data.BQL.BqlGuid.Field<createdByID> { }
		#endregion

		#region CreatedByScreenID

		[PXDBCreatedByScreenID]
		public virtual string? CreatedByScreenID { get; set; }
		public abstract class createdByScreenID : PX.Data.BQL.BqlString.Field<createdByScreenID> { }
		#endregion

		#region CreatedDateTime
		[PXDBCreatedDateTime]
		[PXUIField(DisplayName = "Created Date Time")]
		public virtual DateTime? CreatedDateTime { get; set; }
		public abstract class createdDateTime : PX.Data.BQL.BqlDateTime.Field<createdDateTime> { }
		#endregion

		#region LastModifiedByID
		[PXDBLastModifiedByID]
		public virtual Guid? LastModifiedByID { get; set; }
		public abstract class lastModifiedByID : PX.Data.BQL.BqlGuid.Field<lastModifiedByID> { }
		#endregion

		#region LastModifiedByScreenID
		[PXDBLastModifiedByScreenID]
		public virtual string? LastModifiedByScreenID { get; set; }
		public abstract class lastModifiedByScreenID : PX.Data.BQL.BqlString.Field<lastModifiedByScreenID> { }
		#endregion

		#region LastModifiedDateTime
		[PXDBLastModifiedDateTime]
		[PXUIField(DisplayName = "Last Modified Date Time")]
		public virtual DateTime? LastModifiedDateTime { get; set; }
		public abstract class lastModifiedDateTime : PX.Data.BQL.BqlDateTime.Field<lastModifiedDateTime> { }
		#endregion

		#region Tstamp
		[PXDBTimestamp]
		[PXUIField(DisplayName = "Tstamp")]
		public virtual byte[]? Tstamp { get; set; }
		public abstract class tstamp : PX.Data.BQL.BqlByteArray.Field<tstamp> { }
		#endregion

		#region NoteID
		[PXNote]
		public virtual Guid? NoteID { get; set; }
		public abstract class noteID : PX.Data.BQL.BqlGuid.Field<noteID> { }

		#endregion

		#region Selected
		[PXBool]
		[PXDefault(false, PersistingCheck = PXPersistingCheck.Nothing)]
		[PXUIField(DisplayName = "Selected")]
		public virtual bool? Selected { get; set; }
		public abstract class selected : PX.Data.BQL.BqlBool.Field<selected> { }
		#endregion
	}
}
