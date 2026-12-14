using System;
using Autodesk.Navisworks.Api;
using Autodesk.Navisworks.Api.Plugins;

namespace ITER.Navisworks.Tools
{
    [Plugin(
        "ITER_CenterPoint_Render",
        "ITER",
        DisplayName = "ITER Center Point Renderer",
        ToolTip = "Displays Bounding Box center markers")]
    public class CenterPointRenderPlugin : RenderPlugin
    {
        // ============================================================
        // Marker visibility
        // ============================================================
        public bool IsVisible { get; set; } = false;

        // ============================================================
        // Overlay Render
        // ============================================================
        public override void OverlayRender(
            View view,
            Autodesk.Navisworks.Api.Graphics graphics)
        {
            // --------------------------------------------------------
            // Marker disabled
            // --------------------------------------------------------
            if (!IsVisible)
                return;

            // --------------------------------------------------------
            // Get active document
            // --------------------------------------------------------
            Document document =
                Autodesk.Navisworks.Api.Application.ActiveDocument;

            if (document == null)
                return;

            // --------------------------------------------------------
            // Get selected Items
            // --------------------------------------------------------
            ModelItemCollection selectedItems =
                document.CurrentSelection.SelectedItems;

            if (selectedItems == null ||
                selectedItems.Count == 0)
            {
                return;
            }

            // --------------------------------------------------------
            // Marker appearance
            // --------------------------------------------------------
            graphics.Color(
                Color.FromByteRGB(255, 0, 0),
                1.0);

            graphics.LineWidth(3);

            // --------------------------------------------------------
            // Process selected Items
            // --------------------------------------------------------
            foreach (ModelItem item in selectedItems)
            {
                if (item == null)
                    continue;

                // ----------------------------------------------------
                // Get Bounding Box
                // ----------------------------------------------------
                BoundingBox3D boundingBox =
                    item.BoundingBox();

                if (boundingBox == null)
                    continue;

                // ----------------------------------------------------
                // Calculate Bounding Box Center
                // ----------------------------------------------------
                Point3D center =
                    new Point3D(
                        (boundingBox.Min.X +
                         boundingBox.Max.X) / 2.0,
                        (boundingBox.Min.Y +
                         boundingBox.Max.Y) / 2.0,
                        (boundingBox.Min.Z +
                         boundingBox.Max.Z) / 2.0
                    );

                // ----------------------------------------------------
                // Project 3D point to screen
                // ----------------------------------------------------
                ProjectionResult projection =
                    view.ProjectPoint(
                        center,
                        false,
                        true);

                // ----------------------------------------------------
                // Screen coordinates
                // ----------------------------------------------------
                double x = projection.X;
                double y = projection.Y;

                // ----------------------------------------------------
                // Marker size
                // ----------------------------------------------------
                double size = 8.0;

                // ----------------------------------------------------
                // Horizontal line
                // ----------------------------------------------------
                Point2D left =
                    new Point2D(
                        x - size,
                        y);

                Point2D right =
                    new Point2D(
                        x + size,
                        y);

                // ----------------------------------------------------
                // Vertical line
                // ----------------------------------------------------
                Point2D top =
                    new Point2D(
                        x,
                        y - size);

                Point2D bottom =
                    new Point2D(
                        x,
                        y + size);

                // ----------------------------------------------------
                // Draw red cross
                // ----------------------------------------------------
                graphics.Line(
                    left,
                    right);

                graphics.Line(
                    top,
                    bottom);
            }
        }
    }
}
