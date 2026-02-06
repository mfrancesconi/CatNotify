/*
 * Created by SharpDevelop.
 * User: MauroFr
 * Date: 25/07/2017
 * Time: 14:35
 * 
 * To change this template use Tools | Options | Coding | Edit Standard Headers.
 */
namespace EmbeddedResources
{
	partial class SetTimeForm
	{
		/// <summary>
		/// Designer variable used to keep track of non-visual components.
		/// </summary>
		private System.ComponentModel.IContainer components = null;
		private System.Windows.Forms.DateTimePicker timeDateTimePicker;
		private System.Windows.Forms.Button buttonCancel;
		private System.Windows.Forms.Button buttonOk;
		
		/// <summary>
		/// Disposes resources used by the form.
		/// </summary>
		/// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
		protected override void Dispose(bool disposing)
		{
			if (disposing) {
				if (components != null) {
					components.Dispose();
				}
			}
			base.Dispose(disposing);
		}
		
		/// <summary>
		/// This method is required for Windows Forms designer support.
		/// Do not change the method contents inside the source code editor. The Forms designer might
		/// not be able to load this method if it was changed manually.
		/// </summary>
		private void InitializeComponent()
		{
			this.timeDateTimePicker = new System.Windows.Forms.DateTimePicker();
			this.buttonCancel = new System.Windows.Forms.Button();
			this.buttonOk = new System.Windows.Forms.Button();
			this.SuspendLayout();
			// 
			// timeDateTimePicker
			// 
			this.timeDateTimePicker.Anchor = System.Windows.Forms.AnchorStyles.Top;
			this.timeDateTimePicker.CustomFormat = "HH:mm";
			this.timeDateTimePicker.Format = System.Windows.Forms.DateTimePickerFormat.Custom;
			this.timeDateTimePicker.Location = new System.Drawing.Point(52, 12);
			this.timeDateTimePicker.Name = "timeDateTimePicker";
			this.timeDateTimePicker.ShowUpDown = true;
			this.timeDateTimePicker.Size = new System.Drawing.Size(79, 20);
			this.timeDateTimePicker.TabIndex = 0;
			this.timeDateTimePicker.Value = new System.DateTime(2017, 7, 27, 0, 0, 0, 0);
			// 
			// buttonCancel
			// 
			this.buttonCancel.Location = new System.Drawing.Point(16, 53);
			this.buttonCancel.Name = "buttonCancel";
			this.buttonCancel.Size = new System.Drawing.Size(75, 23);
			this.buttonCancel.TabIndex = 1;
			this.buttonCancel.Text = "Cancel";
			this.buttonCancel.UseVisualStyleBackColor = true;
			this.buttonCancel.Click += new System.EventHandler(this.ButtonCancelClick);
			// 
			// buttonOk
			// 
			this.buttonOk.Location = new System.Drawing.Point(97, 53);
			this.buttonOk.Name = "buttonOk";
			this.buttonOk.Size = new System.Drawing.Size(75, 23);
			this.buttonOk.TabIndex = 2;
			this.buttonOk.Text = "OK";
			this.buttonOk.UseVisualStyleBackColor = true;
			this.buttonOk.Click += new System.EventHandler(this.ButtonOkClick);
			// 
			// SetTimeForm
			// 
			this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.ClientSize = new System.Drawing.Size(184, 88);
			this.Controls.Add(this.buttonOk);
			this.Controls.Add(this.buttonCancel);
			this.Controls.Add(this.timeDateTimePicker);
			this.Name = "SetTimeForm";
			this.ShowIcon = false;
			this.ShowInTaskbar = false;
			this.Text = "Forced Exit";
			this.TopMost = true;
			this.ResumeLayout(false);

		}
	}
}
