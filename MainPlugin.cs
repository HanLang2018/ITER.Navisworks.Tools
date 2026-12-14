using System;
using System.Windows.Forms;
using Autodesk.Navisworks.Api;
using Autodesk.Navisworks.Api.Plugins;

namespace ITER.Navisworks.Tools
{
    [Plugin(
        "ITER_Navisworks_Tools",
        "ITER",
        DisplayName = "ITER Navisworks Tools",
        ToolTip = "ITER Navisworks Tools")]
    [RibbonLayout("ITER.Navisworks.Tools.xaml")]
    [RibbonTab(
        "ITER_Tools_Tab",
        DisplayName = "ITER Tools")]

    // ============================================================
    // COORDINATES COMMAND (formerly "Test")
    // Icon = 16x16 png, LargeIcon = 32x32 png (files next to the DLL)
    // ============================================================
    [Command(
        "ITER_Test_Command",
        DisplayName = "Coordinates",
        Icon = "ITER_Coordinates_16.png",
        LargeIcon = "ITER_Coordinates_32.png",
        ToolTip = "Show selected Item Bounding Box center coordinates",
        ExtendedToolTip = "Show the Bounding Box center coordinates of the selected Item",
        LoadForCanExecute = true)]

    // ============================================================
    // CENTER MARKER COMMAND
    // ============================================================
    [Command(
        "ITER_Toggle_Marker_Command",
        DisplayName = "Center Marker",
        Icon = "ITER_Marker_16.png",
        LargeIcon = "ITER_Marker_32.png",
        ToolTip = "Show or hide center markers with item tags",
        ExtendedToolTip = "Show or hide the Bounding Box center cross and the tag of the selected Items",
        LoadForCanExecute = true)]

    // ============================================================
    // OPEN IN ICP COMMAND
    // ============================================================
    [Command(
        "ITER_Open_ICP_Command",
        DisplayName = "Open in ICP",
        Icon = "ITER_ICP_16.png",
        LargeIcon = "ITER_ICP_32.png",
        ToolTip = "Open selected component in ICP",
        ExtendedToolTip = "Open ICP CAD documents for the selected component",
        LoadForCanExecute = true)]
    public class MainPlugin : CommandHandlerPlugin
    {
        // ============================================================
        // EXECUTE COMMAND
        // ============================================================
        public override int ExecuteCommand(
            string commandId,
            params string[] parameters)
        {
            if (commandId == "ITER_Test_Command")
            {
                ShowSelectedItemBoxCenter();
            }

            if (commandId == "ITER_Toggle_Marker_Command")
            {
                ToggleCenterPointMarkers();
            }

            if (commandId == "ITER_Open_ICP_Command")
            {
                OpenIcpCommand.Execute();
            }

            return 0;
        }

        // ============================================================
        // COMMAND STATE
        // ============================================================
        public override CommandState CanExecuteCommand(
            string commandId)
        {
            CommandState state = new CommandState
            {
                IsVisible = true,
                IsEnabled = true
            };

            return state;
        }

        // ============================================================
        // COORDINATES
        // Show Bounding Box center coordinates
        // ============================================================
        private void ShowSelectedItemBoxCenter()
        {
            Document document =
                Autodesk.Navisworks.Api.Application.ActiveDocument;

            if (document == null)
            {
                MessageBox.Show(
                    "No active Navisworks document.",
                    "ITER Navisworks Tools",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            ModelItemCollection selectedItems =
                document.CurrentSelection.SelectedItems;

            if (selectedItems == null ||
                selectedItems.Count == 0)
            {
                MessageBox.Show(
                    "Please select one or more Items in Navisworks first.",
                    "ITER Navisworks Tools",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            string message = "";
            int index = 1;

            foreach (ModelItem item in selectedItems)
            {
                if (item == null)
                    continue;

                string itemName = item.DisplayName;
                if (string.IsNullOrWhiteSpace(itemName))
                {
                    itemName = "(Unnamed Item)";
                }

                BoundingBox3D boundingBox = item.BoundingBox();

                if (boundingBox == null)
                {
                    message +=
                        index + ". " + itemName + "\r\n" +
                        "No valid Bounding Box.\r\n\r\n";
                    index++;
                    continue;
                }

                Point3D minPoint = boundingBox.Min;
                Point3D maxPoint = boundingBox.Max;

                double centerX = (minPoint.X + maxPoint.X) / 2.0;
                double centerY = (minPoint.Y + maxPoint.Y) / 2.0;
                double centerZ = (minPoint.Z + maxPoint.Z) / 2.0;

                message +=
                    index + ". " + itemName + "\r\n\r\n" +
                    "Bounding Box Center:\r\n" +
                    "X = " + centerX.ToString("F3") + "\r\n" +
                    "Y = " + centerY.ToString("F3") + "\r\n" +
                    "Z = " + centerZ.ToString("F3") + "\r\n\r\n";

                index++;
            }

            MessageBox.Show(
                message,
                "ITER Navisworks Tools - Bounding Box Centers",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        // ============================================================
        // TOGGLE CENTER MARKERS
        // ============================================================
        private void ToggleCenterPointMarkers()
        {
            Document document =
                Autodesk.Navisworks.Api.Application.ActiveDocument;

            if (document == null)
            {
                MessageBox.Show(
                    "No active Navisworks document.",
                    "ITER Navisworks Tools",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            // Full plugin ID = Plugin Name + "." + Developer ID
            PluginRecord pluginRecord =
                Autodesk.Navisworks.Api.Application.Plugins.FindPlugin(
                    "ITER_CenterPoint_Render.ITER");

            if (pluginRecord == null)
            {
                MessageBox.Show(
                    "Center Point Render Plugin was not found.\r\n\r\n" +
                    "Expected Plugin ID:\r\n" +
                    "ITER_CenterPoint_Render.ITER",
                    "ITER Navisworks Tools",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            CenterPointRenderPlugin renderPlugin =
                pluginRecord.LoadedPlugin as CenterPointRenderPlugin;

            if (renderPlugin == null)
            {
                renderPlugin =
                    pluginRecord.LoadPlugin() as CenterPointRenderPlugin;
            }

            if (renderPlugin == null)
            {
                MessageBox.Show(
                    "Unable to load Center Point Render Plugin.",
                    "ITER Navisworks Tools",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            renderPlugin.IsVisible = !renderPlugin.IsVisible;

            document.ActiveView.RequestDelayedRedraw(
                ViewRedrawRequests.OverlayRender);
        }
    }
}
