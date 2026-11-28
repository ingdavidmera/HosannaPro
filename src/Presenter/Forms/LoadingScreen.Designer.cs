/*
 *   HosannaPro
 *   The open source lyrics and image projection software for churches
 *   
 *   This program is free software; you can redistribute it and/or
 *   modify it under the terms of the GNU General Public License
 *   as published by the Free Software Foundation; either version 2
 *   of the License, or (at your option) any later version.
 *
 *   This program is distributed in the hope that it will be useful,
 *   but WITHOUT ANY WARRANTY; without even the implied warranty of
 *   MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 *   GNU General Public License for more details.
 *
 *   You should have received a copy of the GNU General Public License
 *   along with this program; if not, write to the Free Software
 *   Foundation, Inc., 51 Franklin Street, Fifth Floor, Boston, MA  02110-1301, USA.
 *
 */

namespace Presentador.Forms
{
	partial class LoadingScreen
	{
		/// <summary>
		/// Required designer variable.
		/// </summary>
		private System.ComponentModel.IContainer components = null;

		/// <summary>
		/// Clean up any resources being used.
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
		/// Required method for Designer support - do not modify
		/// the contents of this method with the code editor.
		/// </summary>
		private void InitializeComponent()
		{
            this.logoPicture = new DevExpress.XtraEditors.PictureEdit();
            this.label1 = new DevExpress.XtraEditors.LabelControl();
            this.progress = new DevExpress.XtraEditors.MarqueeProgressBarControl();
            ((System.ComponentModel.ISupportInitialize)this.logoPicture.Properties).BeginInit();
            ((System.ComponentModel.ISupportInitialize)this.progress.Properties).BeginInit();
            this.SuspendLayout();
            //
            // logoPicture
            //
            this.logoPicture.Dock = System.Windows.Forms.DockStyle.Fill;
            this.logoPicture.Image = global::Presentador.Properties.Resources.StartupBanner;
            this.logoPicture.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.logoPicture.Name = "logoPicture";
            this.logoPicture.Properties.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
            this.logoPicture.Properties.ReadOnly = true;
            this.logoPicture.Properties.ShowMenu = false;
            this.logoPicture.Properties.SizeMode = DevExpress.XtraEditors.Controls.PictureSizeMode.Zoom;
            this.logoPicture.TabStop = false;
            // 
            // label1
            // 
            this.label1.Appearance.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.label1.Appearance.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.label1.Appearance.ForeColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.label1.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
            this.label1.AutoSizeMode = DevExpress.XtraEditors.LabelAutoSizeMode.None;
            this.label1.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.label1.Height = 32;
            this.label1.Name = "label1";
            this.label1.TabIndex = 1;
            this.label1.Text = "Iniciando HosannaPro…";
            //
            // progress
            //
            this.progress.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.progress.Height = 12;
            this.progress.Name = "startupProgress";
            this.progress.TabStop = false;
            // 
            // LoadingScreen
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.ClientSize = new System.Drawing.Size(640, 404);
            this.ControlBox = false;
            this.Controls.Add(this.logoPicture);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.progress);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "LoadingScreen";
            this.Icon = global::Presentador.Properties.Resources.AppIcon;
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Cargando...";
            this.TopMost = true;
            ((System.ComponentModel.ISupportInitialize)this.logoPicture.Properties).EndInit();
            ((System.ComponentModel.ISupportInitialize)this.progress.Properties).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

		}

		#endregion

        private DevExpress.XtraEditors.PictureEdit logoPicture;
        private DevExpress.XtraEditors.LabelControl label1;
        private DevExpress.XtraEditors.MarqueeProgressBarControl progress;
	}
}
