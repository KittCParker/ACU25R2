using PX.Data;
using PX.Web.UI;
using System.Collections;

namespace PX.Objects.AM
{
    public class ConfigurationEntry : ConfigurationEntryBase
    {
		public PXSaveClose<AMConfigurationResults> SaveClose;

		#region Views

		public PXSelect<AMConfigTreeNode,
            Where<AMConfigTreeNode.lineNbr,
                Equal<Argument<int?>>,
                And<AMConfigTreeNode.optionLineNbr,
                    Equal<Argument<int?>>>>,
            OrderBy<Asc<AMConfigTreeNode.sortOrder>>> Features;
        public virtual IEnumerable features([PXInt]int? lineNbr, [PXInt]int? optionLineNbr)
        {
            if (lineNbr == null)
            {
                // Get features related to current config.
                var results = CurrentFeatures.Select();

                // Set the icon based on completed status.
                foreach (PXResult<AMConfigResultsFeature, AMConfigurationFeature> feature in results)
                {
                    var resultFeature = (AMConfigResultsFeature)feature;
                    var configurationFeature = (AMConfigurationFeature)feature;

                    var item = new AMConfigTreeNode();
                    item.LineNbr = configurationFeature.LineNbr;
                    item.Label = configurationFeature.Label;
                    item.SortOrder = configurationFeature.SortOrder;

                    string errorMessage;
                    var valid = Results.IsFeatureOptionValid(resultFeature, out errorMessage, false);
                    if (valid)
                    {
                        item.ToolTip = string.Empty;
                        item.Icon = Sprite.Main.GetFullUrl(Sprite.Main.Success);
                    }
                    else
                    {
                        item.ToolTip = errorMessage;
                        item.Icon = Sprite.Main.GetFullUrl(Sprite.Main.Fail);
                    }

                    yield return item;
                }
            }
            else if (optionLineNbr == null)
            {
                // Feature LineNbr is set, but not option. This is a feature node. Get related Options.
                var options = OptionsTree.Select(lineNbr);

                var result = new PXResultset<AMConfigTreeNode>();
                foreach (PXResult<AMConfigResultsOption, AMConfigurationOption> option in options)
                {
                    var resultOption = (AMConfigResultsOption)option;
                    var configOption = (AMConfigurationOption)option;
                    AMConfigTreeNode item = new AMConfigTreeNode();
                    item.LineNbr = resultOption.FeatureLineNbr;
                    item.OptionLineNbr = resultOption.OptionLineNbr;
                    item.Label = configOption.Label;

                    string errorMessage;
                    var valid = Results.ValidateOption(resultOption, out errorMessage);
                    if (valid)
                    {
                        item.ToolTip = string.Empty;
                        item.Icon = Sprite.Control.GetFullUrl(Sprite.Control.Info);
                    }
                    else
                    {
                        item.ToolTip = errorMessage;
                        item.Icon = Sprite.Control.GetFullUrl(Sprite.Control.Error);
                    }

                    yield return item;
                }
            }
        }

        public PXSelect<AMConfigResultsFeature,
            Where<AMConfigResultsFeature.configResultsID,
                Equal<Current<AMConfigurationResults.configResultsID>>,
                And<AMConfigResultsFeature.featureLineNbr,
                    Equal<Argument<int?>>>>> CurrentFeature;
        public virtual IEnumerable currentFeature([PXInt]int? lineNbr)
        {
            return PXSelect<AMConfigResultsFeature,
                Where<AMConfigResultsFeature.configResultsID,
                    Equal<Current<AMConfigurationResults.configResultsID>>,
                    And<AMConfigResultsFeature.featureLineNbr,
                        Equal<Required<AMConfigResultsFeature.featureLineNbr>>>>>.Select(this, lineNbr);
        }

        public PXSelectJoin<AMConfigResultsOption,
            InnerJoin<AMConfigurationOption,
                On<AMConfigResultsOption.configurationID,
                    Equal<AMConfigurationOption.configurationID>,
                    And<AMConfigResultsOption.revision,
                        Equal<AMConfigurationOption.revision>,
                        And<AMConfigResultsOption.featureLineNbr,
                            Equal<AMConfigurationOption.configFeatureLineNbr>,
                            And<AMConfigResultsOption.optionLineNbr,
                                Equal<AMConfigurationOption.lineNbr>>>>>>,
            Where<AMConfigResultsOption.configResultsID,
                Equal<Current<AMConfigResultsFeature.configResultsID>>,
                And<AMConfigResultsOption.featureLineNbr,
                    Equal<Optional<AMConfigResultsFeature.featureLineNbr>>,
                    And<Where2<
                        Where<AMConfigResultsOption.included,
                            Equal<True>>,
                        Or<AMConfigResultsOption.ruleValid,
                            Equal<False>>>>>>> OptionsTree;

		#endregion

		public ConfigurationEntry()
		{
			Results.AllowDelete =

				Options.AllowInsert =
					Options.AllowDelete =

						Attributes.AllowInsert =
							Attributes.AllowDelete = false;
		}

		#region Handlers

		protected override void _(Events.FieldUpdated<AMConfigResultsOption.included> e)
		{
			OptionsTree.View.Clear();
			base._(e);
		}

		protected virtual void _(Events.RowSelected<AMConfigurationResults> e)
		{
			var sender = e.Cache;
			var row = (AMConfigurationResults)e.Row;
			if (row == null)
			{
				return;
			}

			AMProdItem prodItem = ProdItemRef.Select();
			var canFinish = prodItem == null || prodItem.Released == false;

			// All header records not allowed for update/insert in UI
			PXUIFieldAttribute.SetEnabled(sender, row, false);

			var isTestConfig = row.IsConfigurationTesting.GetValueOrDefault() ||
							   ConfigFilter?.Current?.ShowCanTestPersist == true;
			if (isTestConfig)
			{
				PXUIFieldAttribute.SetEnabled<AMConfigurationResults.customerID>(sender, row, true);
				PXUIFieldAttribute.SetVisible<AMConfigurationResults.customerID>(sender, row, true);
				PXUIFieldAttribute.SetEnabled<AMConfigurationResults.isConfigurationTesting>(sender, row, true);
				PXUIFieldAttribute.SetVisible<AMConfigurationResults.isConfigurationTesting>(sender, row, true);
				PXUIFieldAttribute.SetEnabled<AMConfigurationResults.siteID>(sender, row, true);
				PXUIFieldAttribute.SetVisible<AMConfigurationResults.siteID>(sender, row, true);
			}

			PXUIFieldAttribute.SetVisible<AMConfigResultsOption.inventoryID>(Options.Cache, null, isTestConfig);
			PXUIFieldAttribute.SetVisible<AMConfigResultsOption.subItemID>(Options.Cache, null, isTestConfig);

			Options.AllowUpdate =
				Results.AllowUpdate =
					Attributes.AllowUpdate = !row.Closed.GetValueOrDefault() && !row.Completed.GetValueOrDefault() && canFinish;

			Finish.SetEnabled(!row.Closed.GetValueOrDefault() && canFinish);
			Finish.SetCaption(row.Completed != true ? Messages.Finish : Messages.Unfinish);

			Save.SetEnabled(!row.IsConfigurationTesting.GetValueOrDefault());
			// There is no way to bring the configuration back when testing so disable
			Cancel.SetEnabled(!isTestConfig);
			SaveClose.SetCaption(!isTestConfig ? Messages.SaveAndClose : Messages.CloseTesting);
			ShowAll.SetCaption(OptionsSelectFilter.Current.ShowAll.GetValueOrDefault() ? PX.Objects.CA.Messages.HideTran : Messages.ShowAll);
		}

		#endregion

		

	}
}
