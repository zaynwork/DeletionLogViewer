using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace DeletionLogViewer
{
    public partial class MainForm : Form
    {
        public MainForm()
        {
            InitializeComponent();
            ConfigureRichTextBox();
        }

        private void ConfigureRichTextBox()
        {
            richTextBox1.Font = new Font("Consolas", 9.5f);
            richTextBox1.WordWrap = false;
            richTextBox1.ScrollBars = RichTextBoxScrollBars.Both;
            richTextBox1.Dock = DockStyle.Fill;
        }

        private void btnLoadFile_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "SDelete Logs|sdelete_*.txt";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    if (ValidateSDeleteLog(ofd.FileName))
                    {
                        // Extract and display date/time from filename
                        ExtractDateTimeFromFilename(ofd.FileName);

                        // Clean and resave the file
                        string cleanFilePath = CleanAndResaveFile(ofd.FileName);
                        DisplayCleanFile(cleanFilePath);
                    }
                }
            }
        }

        private void ExtractDateTimeFromFilename(string filePath)
        {
            try
            {
                string filename = Path.GetFileNameWithoutExtension(filePath);

                // Expected format: sdelete_YYYYMMDD_HHMMSS.txt
                string[] parts = filename.Split('_');
                if (parts.Length >= 3)
                {
                    string datePart = parts[1]; // YYYYMMDD
                    string timePart = parts[2]; // HHMMSS

                    // Parse date (YYYYMMDD)
                    if (datePart.Length == 8 && int.TryParse(datePart, out _))
                    {
                        DateTime date = DateTime.ParseExact(datePart, "yyyyMMdd", null);
                        lblDate.Text = date.ToString("yyyy-MM-dd");
                    }

                    // Parse time (HHMMSS)
                    if (timePart.Length == 6 && int.TryParse(timePart, out _))
                    {
                        DateTime time = DateTime.ParseExact(timePart, "HHmmss", null);
                        lblTime.Text = time.ToString("HH:mm:ss");
                    }
                }
            }
            catch
            {
                // If parsing fails, clear the labels
                lblDate.Text = "N/A";
                lblTime.Text = "N/A";
            }
        }

        private bool ValidateSDeleteLog(string filePath)
        {
            // Validate filename pattern (case-insensitive)
            string fileName = Path.GetFileName(filePath);
            if (!fileName.StartsWith("sdelete_", StringComparison.OrdinalIgnoreCase) ||
                !fileName.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Invalid file!.\nPlease try again...",
                              "Rejected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            // Quick content validation for "SDelete" marker
            try
            {
                string firstLines = File.ReadLines(filePath).Take(1).Aggregate((a, b) => a + b);
                if (!firstLines.Contains("S"))
                {
                    MessageBox.Show("Invalid file!.\nPlease try again...",
                                  "Rejected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
            }
            catch
            {
                MessageBox.Show("Could not read file for validation",
                              "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            return true;
        }

        private string CleanAndResaveFile(string originalPath)
        {
            string tempPath = Path.GetTempFileName();

            try
            {
                using (StreamReader reader = new StreamReader(originalPath,
                       Encoding.GetEncoding(Encoding.UTF8.CodePage,
                       new EncoderReplacementFallback("?"),
                       new DecoderReplacementFallback("?")), true))
                {
                    using (StreamWriter writer = new StreamWriter(tempPath, false, Encoding.UTF8))
                    {
                        string line;
                        while ((line = reader.ReadLine()) != null)
                        {
                            writer.WriteLine(CleanLine(line));
                        }
                    }
                }
                return tempPath;
            }
            catch (Exception ex)
            {
                File.Delete(tempPath);
                throw new Exception("Failed to clean file: " + ex.Message);
            }
        }

        private string CleanLine(string line)
        {
            StringBuilder cleanLine = new StringBuilder();
            foreach (char c in line)
            {
                if (!char.IsControl(c) || c == '\t' || c == '\n' || c == '\r')
                {
                    cleanLine.Append(c);
                }
            }
            return cleanLine.ToString();
        }

        private void DisplayCleanFile(string filePath)
        {
            try
            {
                richTextBox1.Text = File.ReadAllText(filePath, Encoding.UTF8);

                if (richTextBox1.TextLength == 0)
                {
                    MessageBox.Show("Warning: File appears empty after cleaning",
                                  "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else
                {
                    HighlightSDeleteContent();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error displaying file: {ex.Message}",
                              "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                try { File.Delete(filePath); } catch { }
            }
        }

        private void HighlightSDeleteContent()
        {
            HighlightText("SDelete", Color.Blue, FontStyle.Bold);
            HighlightText("...deleted", Color.Red, FontStyle.Regular);
            HighlightText("Files deleted:", Color.DarkGreen, FontStyle.Bold);
        }

        private void HighlightText(string text, Color color, FontStyle style)
        {
            int pos = 0;
            while (pos < richTextBox1.TextLength)
            {
                pos = richTextBox1.Find(text, pos, RichTextBoxFinds.None);
                if (pos < 0) break;

                richTextBox1.SelectionStart = pos;
                richTextBox1.SelectionLength = text.Length;
                richTextBox1.SelectionColor = color;
                richTextBox1.SelectionFont = new Font(richTextBox1.Font, style);
                pos += text.Length;
            }
        }
    }
}