using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Tesseract;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Screen_Typing
{

    public partial class Form1 : Form
    {
        private bool isPaused = false;

        private string lastText = "";
        private bool isRunning = false;

        private string bufferedText = "";
        private string lastTypedText = "";

        public Form1()
        {
            InitializeComponent();
        }

        private bool ValidateRegion()
        {
            if (!regionSelected ||
                numWidth.Value <= 0 ||
                numHeight.Value <= 0)
            {
                MessageBox.Show(
                    "Please select a capture region first.",
                    "No Region Selected",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return false;
            }

            return true;
        }


        private bool regionSelected = false;

        private void PasteText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            IDataObject backup = Clipboard.GetDataObject();

            Clipboard.SetText(text.ToUpper());

            SendKeys.SendWait("^v");

            
        }


        private void ReplaceTypedText(string text)
        {
            SendKeys.SendWait("^a");
            SendKeys.SendWait("{BACKSPACE}");
            SendKeys.SendWait(text);
        }

        private void TypeText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            SendKeys.SendWait(text);
        }

        private string GetNewText(string oldText, string newText)
        {
            if (string.IsNullOrEmpty(oldText))
                return newText;

            if (newText.StartsWith(oldText))
            {
                return newText.Substring(oldText.Length);
            }

            // fallback if OCR jumps / changes completely
            return newText;
        }

        private Bitmap ResizeImage(Bitmap original, int scale)
        {
            Bitmap resized = new Bitmap(
                original.Width * scale,
                original.Height * scale);

            using (Graphics g = Graphics.FromImage(resized))
            {
                g.InterpolationMode =
                    System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;

                g.DrawImage(
                    original,
                    0,
                    0,
                    resized.Width,
                    resized.Height);
            }

            return resized;
        }

        private string ReadTextFromBitmap(Bitmap bmp)
        {
            try
            {
                using (var engine =
                       new TesseractEngine("./tessdata", "eng",
                       EngineMode.Default))
                {
                    // Only recognize letters and spaces
                    engine.SetVariable(
                        "tessedit_char_whitelist",
                        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz ");

                    using (var img = PixConverter.ToPix(bmp))
                    {
                        using (var page = engine.Process(
                            img,
                            PageSegMode.SingleLine))
                        {
                            string text = page.GetText();

                            // Keep only letters and spaces
                            text = System.Text.RegularExpressions.Regex.Replace(
                                text,
                                @"[^A-Za-z\s]",
                                "");

                            // Normalize spaces
                            text = System.Text.RegularExpressions.Regex.Replace(
                                text,
                                @"\s+",
                                " ");

                            return text.Trim();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return "OCR Error: " + ex.Message;
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.F1)
            {
                isPaused = !isPaused;

                if (isPaused)
                {
                    ocrTimer.Stop();
                    lblStatus.Text = "Paused (F1)";
                }
                else
                {
                    ocrTimer.Start();
                    lblStatus.Text = "Resumed (F1)";
                }

                return true; // IMPORTANT: stops further processing
            }

            if (keyData == Keys.Up)
            {
                numInterval.Value = Math.Min(numInterval.Value + 100, numInterval.Maximum);
                ocrTimer.Interval = (int)numInterval.Value;
                lblStatus.Text = $"Interval: {numInterval.Value} ms";
                return true;
            }

            if (keyData == Keys.Down)
            {
                numInterval.Value = Math.Max(numInterval.Value - 100, numInterval.Minimum);
                ocrTimer.Interval = (int)numInterval.Value;
                lblStatus.Text = $"Interval: {numInterval.Value} ms";
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }



        private void label7_Click(object sender, EventArgs e)
        {

        }

        private void toolStrip1_ItemClicked(object sender, ToolStripItemClickedEventArgs e)
        {

        }

        private void btnSelectRegion_Click(object sender, EventArgs e)
        {
            using (RegionSelectorForm selector = new RegionSelectorForm())
            {
                if (selector.ShowDialog() == DialogResult.OK)
                {
                    Rectangle region = selector.SelectedRegion;

                    numX.Value = region.X;
                    numY.Value = region.Y;
                    numWidth.Value = region.Width;
                    numHeight.Value = region.Height;
                    regionSelected = true;

                    lblStatus.Text = $"Selected: {region.Width} x {region.Height}";
                    btnStart.Enabled = true;
                }
            }
        }

        private Bitmap CaptureRegion(Rectangle region)
        {
            Bitmap bmp = new Bitmap(region.Width, region.Height);

            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(
                    region.Location,
                    Point.Empty,
                    region.Size);
            }

            return bmp;
        }

        private void btnCapture_Click(object sender, EventArgs e)
        {

        if (!ValidateRegion())
        return;

        Rectangle region = new Rectangle(
        (int)numX.Value,
        (int)numY.Value,
        (int)numWidth.Value,
        (int)numHeight.Value);

            Bitmap screenshot = CaptureRegion(region);

            picPreview.Image = screenshot;

            lblStatus.Text = "Screenshot Captured";
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            btnStart.Enabled = false;
            this.KeyDown += new KeyEventHandler(Form1_KeyDown);
        }

        private void btnOCRTest_Click(object sender, EventArgs e)
        {


            if (!ValidateRegion())
                return;


            Rectangle region = new Rectangle(
        (int)numX.Value,
        (int)numY.Value,
        (int)numWidth.Value,
        (int)numHeight.Value);

            Bitmap screenshot = CaptureRegion(region);

            picPreview.Image = screenshot;

            string text = ReadTextFromBitmap(screenshot);

            rtbOutput.Text = text;

            lblStatus.Text = "OCR Complete";
        }

        private async void btnStart_Click(object sender, EventArgs e)
        {
            if (!ValidateRegion())
                return;


            isRunning = false;
            ocrTimer.Stop();

            for (int i = 3; i > 0; i--)
            {
                lblStatus.Text = $"Starting in {i}...";
                await Task.Delay(1000);
            }

            ocrTimer.Interval = (int)numInterval.Value;

            isRunning = true;
            ocrTimer.Start();

            lblStatus.Text = "OCR Running";
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            isRunning = false;

            ocrTimer.Stop();

            lblStatus.Text = "Stopped";
        }

        private void ocrTimer_Tick(object sender, EventArgs e)
        {
            if (!ValidateRegion())
            {
                ocrTimer.Stop();
                isRunning = false;
                return;
            }



            if (isPaused)
                return;

            if (!isRunning)
                return;

            Rectangle region = new Rectangle(
                (int)numX.Value,
                (int)numY.Value,
                (int)numWidth.Value,
                (int)numHeight.Value);

            // THIS LINE MUST EXIST
            Bitmap screenshot = CaptureRegion(region);

            Bitmap enlarged = ResizeImage(screenshot, 2);

            picPreview.Image = enlarged;


            string text = ReadTextFromBitmap(screenshot).ToUpper();

            // Keep only letters and spaces
            text = System.Text.RegularExpressions.Regex.Replace(
                text,
                @"[^A-Z\s]",
                "");

            // Remove extra spaces
            text = System.Text.RegularExpressions.Regex.Replace(
                text,
                @"\s+",
                " ").Trim();



            if (text == lastText)
                return;

            lastText = text;

            rtbOutput.Text = text;

            if (chkAutoType.Checked)
            {
                PasteText(text);
            }


        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {

        }

        private void btnClearText_Click(object sender, EventArgs e)
        {
            rtbOutput.Clear();
        }
    }
}
