namespace ArmRegistrSalesApp
{
    partial class ReportForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private System.Windows.Forms.Panel topPanel;
        private System.Windows.Forms.Label lblYear;
        private System.Windows.Forms.ComboBox cmbYear;
        private System.Windows.Forms.Button btnCalculate;
        private System.Windows.Forms.Label lblTotal;
        private System.Windows.Forms.DataGridView dgvReport;

        private void InitializeComponent()
        {
            this.topPanel = new System.Windows.Forms.Panel();
            this.lblYear = new System.Windows.Forms.Label();
            this.cmbYear = new System.Windows.Forms.ComboBox();
            this.btnCalculate = new System.Windows.Forms.Button();
            this.lblTotal = new System.Windows.Forms.Label();
            this.dgvReport = new System.Windows.Forms.DataGridView();
            ((System.ComponentModel.ISupportInitialize)(this.dgvReport)).BeginInit();
            this.topPanel.SuspendLayout();
            this.SuspendLayout();

            // topPanel
            this.topPanel.Dock = System.Windows.Forms.DockStyle.Top;
            this.topPanel.Height = 60;
            this.topPanel.Controls.Add(this.lblYear);
            this.topPanel.Controls.Add(this.cmbYear);
            this.topPanel.Controls.Add(this.btnCalculate);
            this.topPanel.Controls.Add(this.lblTotal);

            // lblYear
            this.lblYear.AutoSize = true;
            this.lblYear.Text = "Отчётный год:";
            this.lblYear.Location = new System.Drawing.Point(12, 20);

            // cmbYear
            this.cmbYear.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbYear.Location = new System.Drawing.Point(110, 16);
            this.cmbYear.Size = new System.Drawing.Size(100, 28);

            // btnCalculate
            this.btnCalculate.Text = "Рассчитать";
            this.btnCalculate.Location = new System.Drawing.Point(225, 14);
            this.btnCalculate.Size = new System.Drawing.Size(120, 32);
            this.btnCalculate.Click += new System.EventHandler(this.btnCalculate_Click);

            // lblTotal
            this.lblTotal.AutoSize = true;
            this.lblTotal.Font = new System.Drawing.Font(this.Font, System.Drawing.FontStyle.Bold);
            this.lblTotal.Location = new System.Drawing.Point(370, 20);
            this.lblTotal.Text = string.Empty;

            // dgvReport
            this.dgvReport.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvReport.ReadOnly = true;
            this.dgvReport.AllowUserToAddRows = false;
            this.dgvReport.AllowUserToDeleteRows = false;
            this.dgvReport.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;

            // ReportForm
            this.ClientSize = new System.Drawing.Size(1100, 480);
            this.Controls.Add(this.dgvReport);
            this.Controls.Add(this.topPanel);
            this.Text = "Отчёт о выручке по кварталам";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Load += new System.EventHandler(this.ReportForm_Load);

            ((System.ComponentModel.ISupportInitialize)(this.dgvReport)).EndInit();
            this.topPanel.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
