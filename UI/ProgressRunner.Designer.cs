namespace mc.UI
{
    partial class ProgressRunner<T>
    {
        private System.ComponentModel.IContainer components = null;

        private System.Windows.Forms.Panel panelTop;
        private System.Windows.Forms.Label lblCaption;
        private System.Windows.Forms.Label lblDescription;
        private System.Windows.Forms.ProgressBar progressBar1;
        private mc.UI.Controls.ProgressSpinner progressSpinner1;
        private System.Windows.Forms.Button btnCancel;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
                components.Dispose();

            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();

            this.panelTop = new System.Windows.Forms.Panel();
            this.lblCaption = new System.Windows.Forms.Label();
            this.lblDescription = new System.Windows.Forms.Label();
            this.progressBar1 = new System.Windows.Forms.ProgressBar();
            this.progressSpinner1 = new mc.UI.Controls.ProgressSpinner();
            this.btnCancel = new System.Windows.Forms.Button();

            this.panelTop.SuspendLayout();
            this.SuspendLayout();

            // 
            // panelTop
            // 
            this.panelTop.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelTop.Height = 58;
            this.panelTop.Padding = new System.Windows.Forms.Padding(12, 8, 12, 4);
            this.panelTop.Controls.Add(this.lblDescription);
            this.panelTop.Controls.Add(this.lblCaption);

            // 
            // lblCaption
            // 
            this.lblCaption.AutoSize = false;
            this.lblCaption.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblCaption.Height = 20;
            this.lblCaption.Text = "Operacja";
            this.lblCaption.Font =
                new System.Drawing.Font(
                    "Segoe UI",
                    10F,
                    System.Drawing.FontStyle.Bold);

            // 
            // lblDescription
            // 
            this.lblDescription.AutoSize = false;
            this.lblDescription.Dock = System.Windows.Forms.DockStyle.Top;
            this.lblDescription.Height = 20;
            this.lblDescription.Text = "Przygotowanie...";

            // 
            // progressBar1
            // 
            this.progressBar1.Location =
                new System.Drawing.Point(12, 68);

            this.progressBar1.Size =
                new System.Drawing.Size(360, 18);

            this.progressBar1.Minimum = 0;
            this.progressBar1.Maximum = 100;
            this.progressBar1.Value = 0;

            this.progressBar1.Style =
                System.Windows.Forms.ProgressBarStyle.Continuous;

            // 
            // progressSpinner1
            // 
            this.progressSpinner1.Location =
                new System.Drawing.Point(176, 68);

            this.progressSpinner1.Size =
                new System.Drawing.Size(32, 32);

            this.progressSpinner1.SegmentCount = 12;
            this.progressSpinner1.Radius = 8;
            this.progressSpinner1.LineLength = 5;
            this.progressSpinner1.LineWidth = 3;
            this.progressSpinner1.SpinnerColor =
                System.Drawing.Color.DimGray;

            this.progressSpinner1.Visible = false;

            // 
            // btnCancel
            // 
            this.btnCancel.Anchor =
                System.Windows.Forms.AnchorStyles.Bottom |
                System.Windows.Forms.AnchorStyles.Right;

            this.btnCancel.Location =
                new System.Drawing.Point(292, 110);

            this.btnCancel.Size =
                new System.Drawing.Size(80, 28);

            this.btnCancel.Text = "Anuluj";
            this.btnCancel.UseVisualStyleBackColor = true;

            this.btnCancel.Click +=
                new System.EventHandler(
                    this.btnCancel_Click);

            // 
            // Progress
            // 
            this.AutoScaleDimensions =
                new System.Drawing.SizeF(7F, 15F);

            this.AutoScaleMode =
                System.Windows.Forms.AutoScaleMode.Font;

            this.ClientSize =
                new System.Drawing.Size(384, 150);

            this.Controls.Add(this.progressSpinner1);
            this.Controls.Add(this.progressBar1);
            this.Controls.Add(this.btnCancel);
            this.Controls.Add(this.panelTop);

            this.FormBorderStyle =
                System.Windows.Forms.FormBorderStyle.FixedDialog;

            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowIcon = false;
            this.ShowInTaskbar = false;

            this.StartPosition =
                System.Windows.Forms.FormStartPosition.CenterParent;

            this.Text = "Postęp";

            this.panelTop.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
