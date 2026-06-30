namespace ArmRegistrSalesApp
{
    partial class SalesForm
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
        private System.Windows.Forms.Button btnImport;
        private System.Windows.Forms.Button btnReport;
        private System.Windows.Forms.Button btnRefresh;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.DataGridView dgvSales;
        private System.Windows.Forms.OpenFileDialog openFileDialog1;

        private void InitializeComponent()
        {
            this.topPanel = new System.Windows.Forms.Panel();
            this.btnImport = new System.Windows.Forms.Button();
            this.btnReport = new System.Windows.Forms.Button();
            this.btnRefresh = new System.Windows.Forms.Button();
            this.lblStatus = new System.Windows.Forms.Label();
            this.dgvSales = new System.Windows.Forms.DataGridView();
            this.openFileDialog1 = new System.Windows.Forms.OpenFileDialog();
            ((System.ComponentModel.ISupportInitialize)(this.dgvSales)).BeginInit();
            this.topPanel.SuspendLayout();
            this.SuspendLayout();

            // topPanel
            this.topPanel.Dock = System.Windows.Forms.DockStyle.Top;
            this.topPanel.Height = 56;
            this.topPanel.Padding = new System.Windows.Forms.Padding(10);
            this.topPanel.Controls.Add(this.btnImport);
            this.topPanel.Controls.Add(this.btnReport);
            this.topPanel.Controls.Add(this.btnRefresh);
            this.topPanel.Controls.Add(this.lblStatus);

            // btnImport
            this.btnImport.Text = "Импортировать файл (CSV/Excel)...";
            this.btnImport.Location = new System.Drawing.Point(10, 12);
            this.btnImport.Size = new System.Drawing.Size(230, 32);
            this.btnImport.Click += new System.EventHandler(this.btnImport_Click);

            // btnReport
            this.btnReport.Text = "Отчёт по кварталам";
            this.btnReport.Location = new System.Drawing.Point(250, 12);
            this.btnReport.Size = new System.Drawing.Size(170, 32);
            this.btnReport.Click += new System.EventHandler(this.btnReport_Click);

            // btnRefresh
            this.btnRefresh.Text = "Обновить";
            this.btnRefresh.Location = new System.Drawing.Point(430, 12);
            this.btnRefresh.Size = new System.Drawing.Size(100, 32);
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);

            // lblStatus
            this.lblStatus.AutoSize = true;
            this.lblStatus.Location = new System.Drawing.Point(545, 20);
            this.lblStatus.Text = string.Empty;
            this.lblStatus.ForeColor = System.Drawing.Color.DarkGreen;

            // dgvSales
            this.dgvSales.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgvSales.ReadOnly = true;
            this.dgvSales.AllowUserToAddRows = false;
            this.dgvSales.AllowUserToDeleteRows = false;
            this.dgvSales.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvSales.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;

            // openFileDialog1
            this.openFileDialog1.Filter = "Файлы данных (*.csv;*.xlsx)|*.csv;*.xlsx|Все файлы (*.*)|*.*";
            this.openFileDialog1.Title = "Выбор файла для импорта";

            // SalesForm
            this.ClientSize = new System.Drawing.Size(1000, 600);
            this.Controls.Add(this.dgvSales);
            this.Controls.Add(this.topPanel);
            this.Text = "ООО «АРМ-Регистр» — учёт продаж лицензий на ПО";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Load += new System.EventHandler(this.SalesForm_Load);

            ((System.ComponentModel.ISupportInitialize)(this.dgvSales)).EndInit();
            this.topPanel.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
