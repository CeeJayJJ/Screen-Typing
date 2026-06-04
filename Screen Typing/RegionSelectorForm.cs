using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Screen_Typing
{
    public partial class RegionSelectorForm : Form
    {

        private Point startPoint;
        private Rectangle selectionRect;
        private bool selecting = false;

        public Rectangle SelectedRegion { get; private set; }

        public RegionSelectorForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            WindowState = FormWindowState.Maximized;
            TopMost = true;

            BackColor = Color.Black;
            Opacity = 0.3;

            DoubleBuffered = true;

            InitializeComponent();
        }

        private void RegionSelectorForm_Load(object sender, EventArgs e)
        {

        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            selecting = true;
            startPoint = e.Location;

            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!selecting)
                return;

            selectionRect = new Rectangle(
                Math.Min(startPoint.X, e.X),
                Math.Min(startPoint.Y, e.Y),
                Math.Abs(e.X - startPoint.X),
                Math.Abs(e.Y - startPoint.Y));

            Invalidate();

            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            selecting = false;

            SelectedRegion = selectionRect;

            DialogResult = DialogResult.OK;

            Close();

            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            using (Pen pen = new Pen(Color.Red, 2))
            {
                e.Graphics.DrawRectangle(pen, selectionRect);
            }
        }
    }
}
