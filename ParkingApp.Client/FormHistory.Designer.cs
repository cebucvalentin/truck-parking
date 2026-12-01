namespace ParkingApp.Client
{
    partial class FormHistory
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.TextBox txtFiltruPlaca;
        private System.Windows.Forms.Button btnCauta;
        private System.Windows.Forms.DataGridView dgvIstoric;
        private System.Windows.Forms.Label lblTitlu;
        private System.Windows.Forms.Label lblEroare;
        private System.Windows.Forms.Button btnAnterior;
        private System.Windows.Forms.Button btnUrmator;
        private System.Windows.Forms.Label lblPagina;
        private System.Windows.Forms.Button btnExportCSV;
        private System.Windows.Forms.DateTimePicker dtpDe;
        private System.Windows.Forms.DateTimePicker dtpPana;
        private System.Windows.Forms.CheckBox chkDe;
        private System.Windows.Forms.CheckBox chkPana;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.txtFiltruPlaca = new System.Windows.Forms.TextBox();
            this.btnCauta = new System.Windows.Forms.Button();
            this.dgvIstoric = new System.Windows.Forms.DataGridView();
            this.lblTitlu = new System.Windows.Forms.Label();
            this.lblEroare = new System.Windows.Forms.Label();
            this.btnAnterior = new System.Windows.Forms.Button();
            this.btnUrmator = new System.Windows.Forms.Button();
            this.lblPagina = new System.Windows.Forms.Label();
            this.btnExportCSV = new System.Windows.Forms.Button();
            this.dtpDe = new System.Windows.Forms.DateTimePicker();
            this.dtpPana = new System.Windows.Forms.DateTimePicker();
            this.chkDe = new System.Windows.Forms.CheckBox();
            this.chkPana = new System.Windows.Forms.CheckBox();

            ((System.ComponentModel.ISupportInitialize)(this.dgvIstoric)).BeginInit();
            this.SuspendLayout();
            //
            // lblTitlu
            //
            this.lblTitlu.AutoSize = true;
            this.lblTitlu.Font = new System.Drawing.Font("Segoe UI", 15F, System.Drawing.FontStyle.Bold);
            this.lblTitlu.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(43)))), ((int)(((byte)(73)))));
            this.lblTitlu.Location = new System.Drawing.Point(24, 16);
            this.lblTitlu.Name = "lblTitlu";
            this.lblTitlu.Size = new System.Drawing.Size(150, 28);
            this.lblTitlu.TabIndex = 0;
            this.lblTitlu.Text = "Istoric Parcare";
            //
            // txtFiltruPlaca
            //
            this.txtFiltruPlaca.CharacterCasing = System.Windows.Forms.CharacterCasing.Upper;
            this.txtFiltruPlaca.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.txtFiltruPlaca.Location = new System.Drawing.Point(24, 56);
            this.txtFiltruPlaca.Name = "txtFiltruPlaca";
            this.txtFiltruPlaca.PlaceholderText = "Filtrează după plăcuță…";
            this.txtFiltruPlaca.Size = new System.Drawing.Size(180, 25);
            this.txtFiltruPlaca.TabIndex = 1;
            //
            // btnCauta
            //
            this.btnCauta.BackColor = System.Drawing.Color.SteelBlue;
            this.btnCauta.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnCauta.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnCauta.ForeColor = System.Drawing.Color.White;
            this.btnCauta.Location = new System.Drawing.Point(210, 55);
            this.btnCauta.Name = "btnCauta";
            this.btnCauta.Size = new System.Drawing.Size(90, 27);
            this.btnCauta.TabIndex = 2;
            this.btnCauta.Text = "Caută";
            this.btnCauta.UseVisualStyleBackColor = false;
            this.btnCauta.Click += new System.EventHandler(this.btnCauta_Click);
            //
            // chkDe
            //
            this.chkDe.AutoSize = true;
            this.chkDe.Location = new System.Drawing.Point(320, 59);
            this.chkDe.Name = "chkDe";
            this.chkDe.Size = new System.Drawing.Size(35, 19);
            this.chkDe.TabIndex = 3;
            this.chkDe.Text = "De";
            this.chkDe.UseVisualStyleBackColor = true;
            //
            // dtpDe
            //
            this.dtpDe.Enabled = false;
            this.dtpDe.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.dtpDe.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpDe.Location = new System.Drawing.Point(360, 56);
            this.dtpDe.Name = "dtpDe";
            this.dtpDe.Size = new System.Drawing.Size(110, 25);
            this.dtpDe.TabIndex = 4;
            //
            // chkPana
            //
            this.chkPana.AutoSize = true;
            this.chkPana.Location = new System.Drawing.Point(485, 59);
            this.chkPana.Name = "chkPana";
            this.chkPana.Size = new System.Drawing.Size(50, 19);
            this.chkPana.TabIndex = 5;
            this.chkPana.Text = "Până";
            this.chkPana.UseVisualStyleBackColor = true;
            //
            // dtpPana
            //
            this.dtpPana.Enabled = false;
            this.dtpPana.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.dtpPana.Format = System.Windows.Forms.DateTimePickerFormat.Short;
            this.dtpPana.Location = new System.Drawing.Point(540, 56);
            this.dtpPana.Name = "dtpPana";
            this.dtpPana.Size = new System.Drawing.Size(110, 25);
            this.dtpPana.TabIndex = 6;
            //
            // btnExportCSV
            //
            this.btnExportCSV.BackColor = System.Drawing.Color.ForestGreen;
            this.btnExportCSV.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnExportCSV.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnExportCSV.ForeColor = System.Drawing.Color.White;
            this.btnExportCSV.Location = new System.Drawing.Point(665, 55);
            this.btnExportCSV.Name = "btnExportCSV";
            this.btnExportCSV.Size = new System.Drawing.Size(135, 27);
            this.btnExportCSV.TabIndex = 7;
            this.btnExportCSV.Text = "📊 Descarcă CSV";
            this.btnExportCSV.UseVisualStyleBackColor = false;
            this.btnExportCSV.Click += new System.EventHandler(this.btnExportCSV_Click);
            //
            // lblEroare
            //
            this.lblEroare.AutoSize = true;
            this.lblEroare.ForeColor = System.Drawing.Color.Crimson;
            this.lblEroare.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblEroare.Location = new System.Drawing.Point(24, 92);
            this.lblEroare.Name = "lblEroare";
            this.lblEroare.Size = new System.Drawing.Size(0, 15);
            this.lblEroare.TabIndex = 8;
            this.lblEroare.Visible = false;
            //
            // dgvIstoric
            //
            this.dgvIstoric.BackgroundColor = System.Drawing.Color.White;
            this.dgvIstoric.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dgvIstoric.AllowUserToAddRows = false;
            this.dgvIstoric.ReadOnly = true;
            this.dgvIstoric.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgvIstoric.Location = new System.Drawing.Point(24, 115);
            this.dgvIstoric.Name = "dgvIstoric";
            this.dgvIstoric.Size = new System.Drawing.Size(776, 380);
            this.dgvIstoric.TabIndex = 9;
            //
            // btnAnterior
            //
            this.btnAnterior.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnAnterior.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnAnterior.Location = new System.Drawing.Point(24, 505);
            this.btnAnterior.Name = "btnAnterior";
            this.btnAnterior.Size = new System.Drawing.Size(110, 30);
            this.btnAnterior.TabIndex = 10;
            this.btnAnterior.Text = "‹ Mai noi";
            this.btnAnterior.UseVisualStyleBackColor = true;
            this.btnAnterior.Click += new System.EventHandler(this.btnAnterior_Click);
            //
            // lblPagina
            //
            this.lblPagina.AutoSize = true;
            this.lblPagina.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.lblPagina.Location = new System.Drawing.Point(150, 513);
            this.lblPagina.Name = "lblPagina";
            this.lblPagina.Size = new System.Drawing.Size(80, 15);
            this.lblPagina.TabIndex = 11;
            this.lblPagina.Text = "Pagina 1 din 1";
            this.lblPagina.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // btnUrmator
            //
            this.btnUrmator.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnUrmator.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.btnUrmator.Location = new System.Drawing.Point(690, 505);
            this.btnUrmator.Name = "btnUrmator";
            this.btnUrmator.Size = new System.Drawing.Size(110, 30);
            this.btnUrmator.TabIndex = 12;
            this.btnUrmator.Text = "Mai vechi ›";
            this.btnUrmator.UseVisualStyleBackColor = true;
            this.btnUrmator.Click += new System.EventHandler(this.btnUrmator_Click);
            //
            // FormHistory
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(824, 560);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Controls.Add(this.lblTitlu);
            this.Controls.Add(this.txtFiltruPlaca);
            this.Controls.Add(this.btnCauta);
            this.Controls.Add(this.chkDe);
            this.Controls.Add(this.dtpDe);
            this.Controls.Add(this.chkPana);
            this.Controls.Add(this.dtpPana);
            this.Controls.Add(this.btnExportCSV);
            this.Controls.Add(this.lblEroare);
            this.Controls.Add(this.dgvIstoric);
            this.Controls.Add(this.btnAnterior);
            this.Controls.Add(this.lblPagina);
            this.Controls.Add(this.btnUrmator);
            this.Name = "FormHistory";
            this.Text = "Istoric Parcare";
            ((System.ComponentModel.ISupportInitialize)(this.dgvIstoric)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
