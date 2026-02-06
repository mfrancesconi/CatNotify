/*
 * Created by SharpDevelop.
 * User: MauroFr
 * Date: 25/07/2017
 * Time: 14:35
 * 
 * To change this template use Tools | Options | Coding | Edit Standard Headers.
 */
using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace EmbeddedResources
{
	public partial class SetTimeForm : Form
	{

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] 
		public TimeSpan Time { get; set; }
			
		public SetTimeForm()
		{
			InitializeComponent();

			StartPosition = FormStartPosition.CenterScreen;			
			//Set time to 0
			timeDateTimePicker.Value = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 0, 0, 0);
		}
		void ButtonOkClick(object sender, EventArgs e)
		{
			this.DialogResult=DialogResult.OK;
			Time = timeDateTimePicker.Value.TimeOfDay;
			this.Close();
		}
		void ButtonCancelClick(object sender, EventArgs e)
		{
			this.DialogResult=DialogResult.Cancel;
			timeDateTimePicker.Value = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 0, 0, 0);
			Time = timeDateTimePicker.Value.TimeOfDay;
			this.Close();
		}
	}
}
