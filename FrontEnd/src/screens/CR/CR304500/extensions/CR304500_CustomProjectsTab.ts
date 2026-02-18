// Import core Modern UI types used to define fields, views, and grids
import {
    PXFieldState,      // Represents a single field (column / control) state
    PXView,            // Base class for client-side view models (grid rows)
    viewInfo,          // Decorator that binds a view/collection to a UI container
    gridConfig,        // Decorator that configures how a grid behaves
    GridPreset,        // Built-in grid presets (ReadOnly, Details, Inquiry, etc.)
    createCollection   // Creates a client-side collection bound to a server PXSelect
} from "client-controls";

// Import the generated Modern UI screen model for CR304500 (Sales Quotes)
// and the header view model so we can extend it
import { CR304500, CRQuoteHeader } from "src/screens/CR/CR304500/CR304500";


/**
 * ----------------------------------------------------------------------
 * Screen extension: CR304500 (Sales Quotes)
 * ----------------------------------------------------------------------
 * This class augments the generated CR304500 screen model.
 * The name/pattern is important: the Modern UI build tool
 * detects this and merges it into the screen definition.
 */
export interface CR304500_ModernUIExample extends CR304500 { }

export class CR304500_ModernUIExample {

    /**
     * CustomProjects
     *
     * - Binds to the server-side graph view:
     *     public PXSelectReadonly<PMProject> CustomProjects;
     *
     * - gridConfig:
     *     Uses the ReadOnly preset (no inserts/edits/deletes)
     *
     * - viewInfo:
     *     Declares the UI container name that this collection
     *     is associated with (used by the grid in HTML)
     *
     * - createCollection(PMProject):
     *     Tells Modern UI to use the PMProject client-side
     *     view model (defined below) for grid columns
     */
    @gridConfig({ preset: GridPreset.ReadOnly })
    @viewInfo({ containerName: "Project(CustomProjects)" })
    CustomProjectss = createCollection(PMProject);
}


/**
 * ----------------------------------------------------------------------
 * Header extension: CRQuoteHeader
 * ----------------------------------------------------------------------
 * This extends the quote header view model to expose
 * the custom DAC field UsrExample to Modern UI.
 */
export interface CRQuoteHeader_ModernUIExample
    extends CRQuoteHeader { }

export class CRQuoteHeader_ModernUIExample {

    /**
     * UsrExample
     *
     * - Represents CRQuoteExt.UsrExample (DAC extension field)
     * - Allows Modern UI to:
     *     - Render the checkbox
     *     - Bind visibility/enabled logic (e.g. show/hide tabs)
     */
    UsrExample: PXFieldState;
}


/**
 * ----------------------------------------------------------------------
 * Client-side view model for PMProject rows
 * ----------------------------------------------------------------------
 * This is NOT a DAC.
 * This class defines which columns appear in the grid
 * and how Modern UI maps server data to the UI.
 */
export class PMProject extends PXView {

    /**
     * ContractCD
     *
     * - Maps to PMProject.ContractCD
     * - Displayed as a grid column
     */
    ContractCD: PXFieldState;

    /**
     * Status
     *
     * - Maps to PMProject.Status
     * - Displayed as a grid column
     */
    Status: PXFieldState;
}
