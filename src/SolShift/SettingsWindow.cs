using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace SolShift
{
    internal sealed class SettingsWindow : Form
    {
        private static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");
        private readonly TextBox latitude = new TextBox { AccessibleName = "Breitengrad" };
        private readonly TextBox longitude = new TextBox { AccessibleName = "Längengrad" };
        private readonly CheckBox startup = new CheckBox { Text = "Mit &Windows starten", AutoSize = true };

        public SettingsWindow(Location location, bool startWithWindows, Action<Location, bool> save)
        {
            Text = "SolShift – Einstellungen";
            Font = SystemFonts.MessageBoxFont;
            AutoScaleMode = AutoScaleMode.Font;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;

            if (location != null)
            {
                latitude.Text = location.Latitude.ToString("R", German);
                longitude.Text = location.Longitude.ToString("R", German);
            }
            startup.Checked = startWithWindows;

            var layout = new TableLayoutPanel
            {
                AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Fill,
                ColumnCount = 2, RowCount = 5, Padding = new Padding(14)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var hint = new Label
            {
                AutoSize = true, MaximumSize = new Size(330, 0),
                Text = "SolShift stellt das Design anhand der Sonnenzeiten am gewählten Standort um.",
                Margin = new Padding(3, 3, 3, 12)
            };
            layout.Controls.Add(hint, 0, 0);
            layout.SetColumnSpan(hint, 2);
            AddCoordinate(layout, 1, "&Breitengrad (−90 bis 90)", latitude);
            AddCoordinate(layout, 2, "&Längengrad (−180 bis 180)", longitude);
            layout.Controls.Add(startup, 0, 3);
            layout.SetColumnSpan(startup, 2);

            var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Right, WrapContents = false };
            var saveButton = new Button { Text = "&Speichern", AutoSize = true };
            var closeButton = new Button { Text = "Schließen", AutoSize = true };
            saveButton.Click += (sender, args) =>
            {
                try
                {
                    save(SolShift.Location.Parse(latitude.Text, longitude.Text), startup.Checked);
                    Close();
                }
                catch (Exception error) when (error is FormatException || TrayApplication.IsStorageError(error))
                {
                    MessageBox.Show(this, error.Message, "SolShift – Einstellungen", MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                }
            };
            closeButton.Click += (sender, args) => Close();
            buttons.Controls.Add(saveButton);
            buttons.Controls.Add(closeButton);
            layout.Controls.Add(buttons, 0, 4);
            layout.SetColumnSpan(buttons, 2);
            AcceptButton = saveButton;
            CancelButton = closeButton;
            Controls.Add(layout);
        }

        private static void AddCoordinate(TableLayoutPanel layout, int row, string text, TextBox field)
        {
            var label = new Label { Text = text, AutoSize = true, Anchor = AnchorStyles.Left };
            field.Width = 130;
            field.Dock = DockStyle.Fill;
            layout.Controls.Add(label, 0, row);
            layout.Controls.Add(field, 1, row);
        }
    }
}
