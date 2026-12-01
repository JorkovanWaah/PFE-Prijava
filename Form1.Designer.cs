namespace pwralert
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            name = new Label();
            Components = new GroupBox();
            dataGridView2 = new DataGridView();
            vScrollBar1 = new VScrollBar();
            Ticker = new System.Windows.Forms.Timer(components);
            StatusLabel = new Label();
            splitContainer1 = new SplitContainer();
            LogsBox = new GroupBox();
            LogsText = new RichTextBox();
            Components.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dataGridView2).BeginInit();
            ((System.ComponentModel.ISupportInitialize)splitContainer1).BeginInit();
            splitContainer1.Panel1.SuspendLayout();
            splitContainer1.Panel2.SuspendLayout();
            splitContainer1.SuspendLayout();
            LogsBox.SuspendLayout();
            SuspendLayout();
            // 
            // name
            // 
            name.AutoSize = true;
            name.Font = new Font("Segoe UI Semibold", 27.75F, FontStyle.Bold, GraphicsUnit.Point, 0);
            name.Location = new Point(12, 9);
            name.Name = "name";
            name.Size = new Size(187, 50);
            name.TabIndex = 0;
            name.Text = "PWRAlert";
            // 
            // Components
            // 
            Components.AutoSize = true;
            Components.Controls.Add(dataGridView2);
            Components.Controls.Add(vScrollBar1);
            Components.Dock = DockStyle.Fill;
            Components.Location = new Point(0, 0);
            Components.Name = "Components";
            Components.Size = new Size(356, 308);
            Components.TabIndex = 3;
            Components.TabStop = false;
            Components.Text = "Connected components / data";
            Components.Enter += Components_Enter;
            // 
            // dataGridView2
            // 
            dataGridView2.AccessibleName = "CompTable";
            dataGridView2.AllowUserToAddRows = false;
            dataGridView2.AllowUserToDeleteRows = false;
            dataGridView2.AllowUserToResizeColumns = false;
            dataGridView2.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
            dataGridView2.BackgroundColor = Color.Azure;
            dataGridView2.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridView2.Dock = DockStyle.Fill;
            dataGridView2.Location = new Point(3, 19);
            dataGridView2.Name = "dataGridView2";
            dataGridView2.ReadOnly = true;
            dataGridView2.Size = new Size(350, 286);
            dataGridView2.TabIndex = 5;
            dataGridView2.CellContentClick += dataGridView2_CellContentClick;
            // 
            // vScrollBar1
            // 
            vScrollBar1.Location = new Point(352, 22);
            vScrollBar1.Name = "vScrollBar1";
            vScrollBar1.Size = new Size(18, 299);
            vScrollBar1.TabIndex = 4;
            vScrollBar1.Scroll += vScrollBar1_Scroll;
            // 
            // Ticker
            // 
            Ticker.Interval = 300;
            Ticker.Tick += Ticker_Tick;
            // 
            // StatusLabel
            // 
            StatusLabel.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            StatusLabel.AutoSize = true;
            StatusLabel.Location = new Point(12, 402);
            StatusLabel.Name = "StatusLabel";
            StatusLabel.Size = new Size(67, 15);
            StatusLabel.TabIndex = 4;
            StatusLabel.Text = "StatusLabel";
            StatusLabel.Click += StatusLabel_Click;
            // 
            // splitContainer1
            // 
            splitContainer1.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            splitContainer1.Location = new Point(12, 75);
            splitContainer1.Name = "splitContainer1";
            // 
            // splitContainer1.Panel1
            // 
            splitContainer1.Panel1.Controls.Add(Components);
            // 
            // splitContainer1.Panel2
            // 
            splitContainer1.Panel2.Controls.Add(LogsBox);
            splitContainer1.Size = new Size(734, 308);
            splitContainer1.SplitterDistance = 356;
            splitContainer1.TabIndex = 5;
            // 
            // LogsBox
            // 
            LogsBox.Controls.Add(LogsText);
            LogsBox.Dock = DockStyle.Fill;
            LogsBox.Location = new Point(0, 0);
            LogsBox.Name = "LogsBox";
            LogsBox.Size = new Size(374, 308);
            LogsBox.TabIndex = 6;
            LogsBox.TabStop = false;
            LogsBox.Text = "Logs / Requests";
            // 
            // LogsText
            // 
            LogsText.Dock = DockStyle.Fill;
            LogsText.Location = new Point(3, 19);
            LogsText.Name = "LogsText";
            LogsText.ReadOnly = true;
            LogsText.Size = new Size(368, 286);
            LogsText.TabIndex = 0;
            LogsText.Text = "";
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(758, 426);
            Controls.Add(splitContainer1);
            Controls.Add(StatusLabel);
            Controls.Add(name);
            Name = "Form1";
            Text = "PWRAlert";
            Load += Form1_Load;
            Components.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dataGridView2).EndInit();
            splitContainer1.Panel1.ResumeLayout(false);
            splitContainer1.Panel1.PerformLayout();
            splitContainer1.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)splitContainer1).EndInit();
            splitContainer1.ResumeLayout(false);
            LogsBox.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label name;
        private GroupBox Components;
        private VScrollBar vScrollBar1;
        private DataGridView dataGridView2;
        private System.Windows.Forms.Timer Ticker;
        private Label StatusLabel;
        private SplitContainer splitContainer1;
        private GroupBox LogsBox;
        private RichTextBox LogsText;
        private ComboBox comboBox1;
        private Label label1;
    }
}
