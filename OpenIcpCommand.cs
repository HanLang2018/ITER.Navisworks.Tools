using System;
using System.Diagnostics;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using NavApp = Autodesk.Navisworks.Api.Application;
using NavDocument = Autodesk.Navisworks.Api.Document;
using NavModelItem = Autodesk.Navisworks.Api.ModelItem;

namespace ITER.Navisworks.Tools
{
    // ================================================================
    // Open in ICP
    // 1. Read the name of the selected Navisworks item
    // 2. Detect Tag (Reference Text) and ICP UID, e.g.
    //    "26CHH2-ZJ-9046 8ULNPD" -> Tag 26CHH2-ZJ-9046, UID 8ULNPD
    // 3. Show a dialog: Tag and UID can be edited by the user
    // 4. Open https://icp.iter.org/view/machine-component/{UID}/cad-documents
    // Called from MainPlugin.ExecuteCommand("ITER_Open_ICP_Command")
    // ================================================================
    public static class OpenIcpCommand
    {
        // Number of parent levels to check when the selected node has no UID
        private const int MaxParentLevels = 3;

        public static void Execute()
        {
            string originalName = "";
            string tag = "";
            string uid = "";
            string source = "Nothing selected in Navisworks. Enter Tag and UID manually.";

            NavDocument doc = NavApp.ActiveDocument;

            if (doc != null && doc.CurrentSelection.SelectedItems.Count > 0)
            {
                NavModelItem selected = doc.CurrentSelection.SelectedItems.First;
                originalName = selected.DisplayName ?? "";

                IcpNameParser.Parse(originalName, out tag, out uid);

                if (uid.Length == 6)
                {
                    source = "Detected from the selected item.";
                }
                else
                {
                    source = "No UID found in the selected item name. Please check and edit.";

                    NavModelItem node = selected.Parent;
                    for (int level = 1; level <= MaxParentLevels && node != null; level++, node = node.Parent)
                    {
                        string pTag, pUid;
                        IcpNameParser.Parse(node.DisplayName ?? "", out pTag, out pUid);
                        if (pUid.Length == 6)
                        {
                            originalName = node.DisplayName;
                            tag = pTag;
                            uid = pUid;
                            source = "Detected from a parent node (" + level + " level(s) up). Please check.";
                            break;
                        }
                    }
                }
            }

            using (var dlg = new IcpConfirmDialog(originalName, tag, uid, source))
            {
                dlg.ShowDialog();
            }
        }
    }

    // ================================================================
    // URL builder
    // ================================================================
    internal static class IcpUrl
    {
        private const string Base = "https://icp.iter.org/view/machine-component/";

        public static string Build(string uid)
        {
            return Base + uid + "/cad-documents";
        }
    }

    // ================================================================
    // Name parser (also used by CenterPointRenderPlugin for tag labels)
    // ================================================================
    internal static class IcpNameParser
    {
        // Tag like 26CHH2-ZJ-9046 / 5200CC-VG-0177, optionally followed by a 6-char UID
        private static readonly Regex TagUid = new Regex(
            @"(?<tag>\b[0-9A-Z]{4,8}-[A-Z]{1,4}-[0-9]{3,5}\b)(?:\s+(?<uid>[0-9A-Z]{6})\b)?",
            RegexOptions.Compiled);

        private static readonly Regex UidFormat = new Regex(@"^[0-9A-Z]{6}$", RegexOptions.Compiled);

        public static void Parse(string text, out string tag, out string uid)
        {
            tag = "";
            uid = "";

            Match m = TagUid.Match((text ?? "").Trim().ToUpperInvariant());
            if (m.Success)
            {
                tag = m.Groups["tag"].Value;
                uid = m.Groups["uid"].Success ? m.Groups["uid"].Value : "";
            }
        }

        public static bool IsValidUid(string uid)
        {
            return UidFormat.IsMatch(uid ?? "");
        }
    }

    // ================================================================
    // Confirmation dialog (Tag and UID editable)
    // ================================================================
    internal class IcpConfirmDialog : Form
    {
        private readonly TextBox txtOriginal = new TextBox();
        private readonly TextBox txtTag = new TextBox();
        private readonly TextBox txtUid = new TextBox();
        private readonly TextBox txtUrl = new TextBox();
        private readonly Label lblStatus = new Label();
        private readonly Button btnOpen = new Button();

        public IcpConfirmDialog(string originalName, string tag, string uid, string source)
        {
            Text = "Open in ICP";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            Font = new Font("Segoe UI", 9F);
            ClientSize = new Size(540, 380);

            var lblSource = new Label { Left = 15, Top = 12, Width = 510, Height = 20, Text = source };
            lblSource.ForeColor = Color.DimGray;

            var lblOriginal = new Label { Left = 15, Top = 38, Width = 510, Text = "Navisworks item name (read only):" };
            txtOriginal.SetBounds(15, 60, 510, 24);
            txtOriginal.ReadOnly = true;
            txtOriginal.Text = originalName;

            var lblTag = new Label { Left = 15, Top = 98, Width = 300, Text = "Tag / Reference Text (editable):" };
            txtTag.SetBounds(15, 120, 300, 24);
            txtTag.CharacterCasing = CharacterCasing.Upper;
            txtTag.Text = tag;

            var lblUid = new Label { Left = 330, Top = 98, Width = 195, Text = "ICP UID, 6 characters (editable):" };
            txtUid.SetBounds(330, 120, 195, 24);
            txtUid.CharacterCasing = CharacterCasing.Upper;
            txtUid.MaxLength = 6;
            txtUid.Text = uid;

            var lblUrl = new Label { Left = 15, Top = 158, Width = 510, Text = "Page to open:" };
            txtUrl.SetBounds(15, 180, 510, 24);
            txtUrl.ReadOnly = true;

            btnOpen.SetBounds(15, 222, 150, 32);
            btnOpen.Text = "Open in ICP";
            var btnCopyTag = new Button { Left = 175, Top = 222, Width = 110, Height = 32, Text = "Copy Tag" };
            var btnCopyUrl = new Button { Left = 295, Top = 222, Width = 110, Height = 32, Text = "Copy URL" };
            var btnClose = new Button { Left = 415, Top = 222, Width = 110, Height = 32, Text = "Close" };

            lblStatus.SetBounds(15, 268, 510, 100);

            txtUid.TextChanged += (s, e) => UpdateState();
            txtTag.TextChanged += (s, e) => UpdateState();
            btnOpen.Click += (s, e) => OpenIcp();
            btnCopyTag.Click += (s, e) => CopyText(txtTag.Text.Trim(), "Tag");
            btnCopyUrl.Click += (s, e) => CopyText(txtUrl.Text, "URL");
            btnClose.Click += (s, e) => Close();

            AcceptButton = btnOpen;
            CancelButton = btnClose;

            Controls.AddRange(new Control[]
            {
                lblSource, lblOriginal, txtOriginal,
                lblTag, txtTag, lblUid, txtUid,
                lblUrl, txtUrl,
                btnOpen, btnCopyTag, btnCopyUrl, btnClose,
                lblStatus
            });

            UpdateState();
        }

        private void UpdateState()
        {
            string uid = txtUid.Text.Trim();

            if (IcpNameParser.IsValidUid(uid))
            {
                txtUrl.Text = IcpUrl.Build(uid);
                btnOpen.Enabled = true;
                lblStatus.ForeColor = Color.DarkGreen;
                lblStatus.Text = "Check the Tag and UID, then click Open in ICP (or press Enter).\r\n" +
                                 "If ICP shows no page, the component probably does not exist in ICP yet.";
            }
            else
            {
                txtUrl.Text = "";
                btnOpen.Enabled = false;
                lblStatus.ForeColor = Color.DarkRed;
                lblStatus.Text = uid.Length == 0
                    ? "No ICP UID. Enter the 6-character UID (e.g. 8ULNPD).\r\n" +
                      "If there is no UID, the component probably does not exist in ICP yet."
                    : "The UID must be exactly 6 letters or digits.";
            }
        }

        private void OpenIcp()
        {
            if (txtUrl.Text.Length == 0)
                return;

            try
            {
                Process.Start(new ProcessStartInfo(txtUrl.Text) { UseShellExecute = true });
                Close();
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.DarkRed;
                lblStatus.Text = "Cannot open the browser: " + ex.Message;
            }
        }

        private void CopyText(string text, string what)
        {
            if (string.IsNullOrEmpty(text))
            {
                lblStatus.ForeColor = Color.DarkRed;
                lblStatus.Text = "No " + what + " to copy.";
                return;
            }

            try
            {
                Clipboard.SetText(text);
                lblStatus.ForeColor = Color.DarkGreen;
                lblStatus.Text = what + " copied to clipboard: " + text;
            }
            catch (Exception ex)
            {
                lblStatus.ForeColor = Color.DarkRed;
                lblStatus.Text = "Cannot copy: " + ex.Message;
            }
        }
    }
}
