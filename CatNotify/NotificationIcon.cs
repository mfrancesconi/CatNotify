/*
 * TODO
 * manage smart working day (green during hours)
 * 
 */
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq.Expressions;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Authentication;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Toolkit.Uwp.Notifications;
using NodaTime;
using IWshRuntimeLibrary;

namespace CatNotify
{
	public sealed class NotificationIcon
	{
		private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(CatNotify.NotificationIcon));
		private static string timespanFormat = @"hh\:mm";
		
		private NotifyIcon notifyIcon;
		private ContextMenuStrip notificationMenu;
 		private static NotificationIcon notificationIcon = new NotificationIcon();
		private static object locker = new object();
		private static System.Timers.Timer timer = new System.Timers.Timer(CatSettings.Default.PollingInterval_ms);
		private static bool enabledTimer;
        private static bool enabledSmartWorkingDay = false;
        private static string errors_refresh_notification = String.Empty;
		private static TimeSpan forcedExitTime = new TimeSpan(0, 0, 0);
		private static DateTime lastNotificationDate = DateTime.MinValue;
		private static List<RowData> _infoAll = new List<RowData>();
		private static RowData? _infoToday = new RowData();
		private static List<RowData> _infoTotals = new List<RowData>();
		private static TimeSpan before_800 = new TimeSpan(0, 0, 0);
		private static bool _keepScreenUnlockedEnabled;
        private static bool IS_OWNER { get { return (System.Security.Principal.WindowsIdentity.GetCurrent().Name.ToLower() == "tmt\\maurofr");}  }
        private static string appId = "com.mauro.catnotify";

        #region Initialize icon and menu
        public NotificationIcon()
		{
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            notifyIcon = new NotifyIcon();
			notifyIcon.BalloonTipTitle = "Cat Notify";
			notifyIcon.BalloonTipText = String.Empty;

			notificationMenu = new ContextMenuStrip();

            InitializeMenu(notificationMenu);

            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(NotificationIcon));
			notifyIcon.ContextMenuStrip = notificationMenu;
        }
		
		private void InitializeMenu(ContextMenuStrip notificationMenu)
		{
			enabledTimer = true; //verify if possible to move the variable set in initialization

            log.Info(System.Security.Principal.WindowsIdentity.GetCurrent().Name.ToLower() + " started application on " + System.Environment.MachineName + " machine");

            ToolStripMenuItem miLinks = new ToolStripMenuItem("|Links|");
            miLinks.DropDownItems.Add(new ToolStripMenuItem("Presenze", image: null, onClick: (object ? o, EventArgs e) => OpenURL(@"http://presenze.telital.com/presenze/")));
            miLinks.DropDownItems.Add(new ToolStripMenuItem("Tempo", image: null, onClick : (object? o, EventArgs e) => OpenURL(@"https://pmo.telit.com/secure/Tempo.jspa")));
			miLinks.DropDownItems.Add( new ToolStripMenuItem("PMO Validation", image: null, onClick: (object? o, EventArgs e) => OpenURL(@"https://pmoprjtt.telit.com")) );
            miLinks.DropDownItems.Add(new ToolStripSeparator());

            ToolStripMenuItem miWork = new ToolStripMenuItem("Work");
			miWork.DropDownItems.Add(new ToolStripMenuItem("JIRA Dashboard", image: null, onClick: (object? o, EventArgs e) => OpenURL(@"https://pmo.telit.com/secure/Dashboard.jspa")));
            miWork.DropDownItems.Add(new ToolStripMenuItem("Wiki", image: null, onClick: (object? o, EventArgs e) => OpenURL(@"https://pmowiki.telit.com/")));
            miWork.DropDownItems.Add(new ToolStripMenuItem("Wiki IoT && Location R&&D", image: null, onClick: (object? o, EventArgs e) => OpenURL(@"https://pmowiki.telit.com/pages/viewpage.action?pageId=118884271")));
            miWork.DropDownItems.Add(new ToolStripMenuItem("Qualcomm Support", image: null, onClick: (object? o, EventArgs e) => OpenURL(@"https://support.qualcomm.com/")));
            miWork.DropDownItems.Add(new ToolStripMenuItem("AT Creator", image: null, onClick: (object? o, EventArgs e) => OpenURL(@"https://atguide.telit.com/")));
			
			miLinks.DropDownItems.Add(miWork);
            miLinks.DropDownItems.Add(new ToolStripMenuItem("Telit SharePoint", image: null, onClick: (object? o, EventArgs e) => OpenURL(@"https://telitsp.tmt.telital.com/Pages/Home.aspx")));
            miLinks.DropDownItems.Add(new ToolStripMenuItem("IT HelpDesk", image: null, onClick: (object? o, EventArgs e) => OpenURL(@"https://helpdesk.telit.com/front/helpdesk.public.php")));
            miLinks.DropDownItems.Add(new ToolStripMenuItem("Office Online", image: null, onClick: (object? o, EventArgs e) => OpenURL(@"https://login.microsoftonline.com")));

            notificationMenu.Items.Add(new ToolStripMenuItem("Enabled", image: null, onClick: menuDisableEnableClick));
            ((ToolStripMenuItem)notificationMenu.Items[0]).CheckOnClick = true;
            ((ToolStripMenuItem)notificationMenu.Items[0]).CheckState = (enabledTimer ? CheckState.Checked : CheckState.Unchecked);
            notificationMenu.Items.Add(new ToolStripMenuItem("Keep Screen Unlocked", image: null, onClick: menuDisableKeepScreenUnlockedClick));
            ((ToolStripMenuItem)notificationMenu.Items[1]).CheckOnClick = false;
            ((ToolStripMenuItem)notificationMenu.Items[1]).Enabled = IS_OWNER;
			((ToolStripMenuItem)notificationMenu.Items[1]).Visible = IS_OWNER;
            notificationMenu.Items.Add(new ToolStripMenuItem("Smart Working (SW)", image: null, onClick: smartWorkingDayEnabledClick));
            notificationMenu.Items.Add(new ToolStripMenuItem("Forced Exit Time", image: null, onClick: forceExitTimeClick));
            notificationMenu.Items.Add(new ToolStripMenuItem("View Timbrature Raw", image: null, onClick: menuTimbratureClick));
            notificationMenu.Items.Add(new ToolStripSeparator());
            notificationMenu.Items.Add(miLinks);
            notificationMenu.Items.Add(new ToolStripMenuItem("Refresh", image: null, onClick: refreshDataClick));
            notificationMenu.Items.Add(new ToolStripMenuItem("Exit", image: null, onClick: menuExitClick));
        }
        #endregion

        #region Main - Program entry point
        /// <summary>Program entry point.</summary>
        /// <param name="args">Command Line Arguments</param>
        [STAThread]
		public static void Main(string[] args)
		{
            EnsureShortcut(appId, "CatNotify"); //Needed to ensure that Baloon is shown

            if (isLicenceValid()) {
                timer.Elapsed += timer_Elapsed;
			
				bool isFirstInstance;
				// Please use a unique name for the mutex to prevent conflicts with other programs
				using (Mutex mtx = new Mutex(true, "CatNotify", out isFirstInstance)) {
					if (isFirstInstance) {
						notificationIcon.notifyIcon.Icon = EmbeddedResources.Manager.watching;
						notificationIcon.notifyIcon.Visible = true;
					
						timer.Start();
					
						Application.Run();
						notificationIcon.notifyIcon.Dispose();
					} else {
						// The application is already running
						// TODO: Display message box or change focus to existing application instance
					}
				} // releases the Mutex
			} else {
				MessageBox.Show("Licensing error", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error, MessageBoxDefaultButton.Button1, MessageBoxOptions.DefaultDesktopOnly, false);
				log.Error("License error");
			}
		}
		
		internal static bool isLicenceValid()
		{
			if
			( //Licence NOT valid if current year > specified year AND user not in list
				DateTime.Now.Year > 2029 ||
				System.Security.Principal.WindowsIdentity.GetCurrent().Name.ToLower() != "tmt\\maurofr" &&
				System.Security.Principal.WindowsIdentity.GetCurrent().Name.ToLower() != "tmt\\alessandropp" &&
                System.Security.Principal.WindowsIdentity.GetCurrent().Name.ToLower() != "tmt\\antonioro"
            )
				return false;
			
			return true;
		}
		#endregion
		
		#region Event Handlers
		private void menuDisableEnableClick(object? sender, EventArgs e)
		{
			if (enabledTimer) {
				timer.Stop();
				notificationIcon.notifyIcon.Icon = Icon.FromHandle(EmbeddedResources.Manager.disabled.GetHicon());
				setRandomQuote();
				
				notificationMenu.Items[0].Enabled = true;
				notificationMenu.Items[1].Enabled = false;
                notificationMenu.Items[1].Visible = IS_OWNER;
                notificationMenu.Items[2].Enabled = false;
				notificationMenu.Items[3].Enabled = false;
				notificationMenu.Items[4].Enabled = false;
                notificationMenu.Items[5].Enabled = false;
                notificationMenu.Items[6].Enabled = true;
			} else {
				timer.Start();
				
				try{
					UpdatePartialData();
				} catch (Exception)
				{}
				
				notificationMenu.Items[0].Enabled = true;
				notificationMenu.Items[1].Enabled = true && IS_OWNER;
				notificationMenu.Items[1].Visible = IS_OWNER;
                notificationMenu.Items[2].Enabled = true;
				notificationMenu.Items[3].Enabled = true;
				notificationMenu.Items[4].Enabled = true;
				notificationMenu.Items[5].Enabled = true;
                notificationMenu.Items[6].Enabled = true;
            }

            enabledTimer = !enabledTimer;
            ((ToolStripMenuItem)notificationMenu.Items[0]).CheckState = (enabledTimer ? CheckState.Checked : CheckState.Unchecked);
        }
        private void smartWorkingDayEnabledClick(object? sender, EventArgs e)
        {
			enabledSmartWorkingDay = (enabledSmartWorkingDay ? false : true);
			((ToolStripMenuItem)notificationMenu.Items[2]).CheckState = enabledSmartWorkingDay?CheckState.Checked:CheckState.Unchecked;
        }
        private void menuDisableKeepScreenUnlockedClick(object? sender, EventArgs e)
		{
			if (sender == null)
				return;

			//Status is before user action (if user enable it, incoming status is disabled)
			((ToolStripMenuItem)sender).CheckState = (((ToolStripMenuItem)sender).CheckState != CheckState.Checked) ? CheckState.Checked : CheckState.Unchecked;

            //managed in the main polling thread (to work properly must be set periodically)
            _keepScreenUnlockedEnabled = (((ToolStripMenuItem)sender).CheckState == CheckState.Checked ? true : false);
        }
        private void menuAboutClick(object? sender, EventArgs e)
		{
			//MessageBox.Show("About This Application");
		}
		private void refreshDataClick(object? sender, EventArgs e)
		{
			try {
				_infoAll = GetData();
				_infoToday = _infoAll.Find(x => x.giorno == DateTime.Now.Date);
				_infoTotals = _infoAll.FindAll(x => (x.giorno == DateTime.MinValue && (x.HasValue_raw_Giorno)));
			
				ShowBaloon();
			} catch (AuthenticationException ex) {
				notificationIcon.notifyIcon.Text = "Login error";
                new Microsoft.Toolkit.Uwp.Notifications.ToastContentBuilder()
					.AddText("\u26A0\uFE0F Warning")
					.AddText("Errors in GetData() execution: " + ex.Message)
					.Show();
            }
        }
		private void menuExitClick(object? sender, EventArgs e)
		{
			log.Info("Exiting application");
			Application.Exit();
		}
		static void timer_Elapsed(object? sender, System.Timers.ElapsedEventArgs e)
		{
			if(_keepScreenUnlockedEnabled) {
				//EmbeddedResources.NativeMethods.SystemIdleTimerReset();
				EmbeddedResources.NativeMethods.SetThreadExecutionState(EmbeddedResources.NativeMethods.EXECUTION_STATE.ES_DISPLAY_REQUIRED | EmbeddedResources.NativeMethods.EXECUTION_STATE.ES_CONTINUOUS);
			} else {
				EmbeddedResources.NativeMethods.SetThreadExecutionState(EmbeddedResources.NativeMethods.EXECUTION_STATE.ES_CONTINUOUS);
			}
			
			try
			{
				_infoAll = GetData();
				_infoToday = _infoAll.Find(x => x.giorno == DateTime.Now.Date);
				_infoTotals = _infoAll.FindAll(x => (x.giorno == DateTime.MinValue && (x.HasValue_raw_Giorno)));
			
				UpdatePartialData();
			}
			catch (AuthenticationException)
			{
				notificationIcon.notifyIcon.Text = "Login error";
			}
		}
		private void menuTimbratureClick(object? sender, EventArgs e)
		{
			if (!enabledSmartWorkingDay)
			{
				try
				{
					_infoAll = GetData();
					_infoToday = _infoAll.Find(x => x.giorno == DateTime.Now.Date);
					_infoTotals = _infoAll.FindAll(x => (x.giorno == DateTime.MinValue && (x.HasValue_raw_Giorno)));

					string tmp_timbrature = String.Empty;

					int i = 0;

                    if (_infoToday == null)
                        return;

                    foreach (TimeOnly t in _infoToday.timbrature)
					{
						if(_infoToday.entrate[i])
						{
							tmp_timbrature += (_infoToday.entrate[i] ? "\U0001F7E2" : ""); // unicode for green circle
							tmp_timbrature += t.ToString(@"HH\:mm");
							tmp_timbrature += "  ";

                        }
						else
						{
                            tmp_timbrature += t.ToString(@"HH\:mm");
                            tmp_timbrature += (_infoToday.entrate[i] ? "" : "\U0001F534"); // unicode for red circle
                            tmp_timbrature += " \U0001F374 "; // unicode for lunch time
                        }
						
						i++;
					}

					if (_infoToday.entrate.Count > 2)
					{
                        TimeSpan pausa = _infoToday.timbrature[2].ToTimeSpan().Subtract(_infoToday.timbrature[1].ToTimeSpan());
						if (pausa < new TimeSpan(0, 30, 0))
						{
							pausa = new TimeSpan(0, 30, 0); //minimum
						}
						tmp_timbrature += "\n\t            (" + (pausa).ToString(timespanFormat) + ")";
					}

					if (!String.IsNullOrEmpty(tmp_timbrature))
					{
						new Microsoft.Toolkit.Uwp.Notifications.ToastContentBuilder().AddText(tmp_timbrature).Show();
					}
				}
				catch (AuthenticationException)
				{
					notificationIcon.notifyIcon.Text = "Login error";
				}
			}
		}
		private void forceExitTimeClick(object? sender, EventArgs e)
		{
			using (EmbeddedResources.SetTimeForm setTimeForm = new EmbeddedResources.SetTimeForm()) {
				setTimeForm.ShowDialog();
				
				if (setTimeForm.DialogResult == DialogResult.OK) {
					forcedExitTime = setTimeForm.Time;
					lastNotificationDate = DateTime.MinValue;
				} 
			}
		}
		#endregion
		
		private static List<RowData> GetData(bool previousMonth = false)
		{
			lock (locker)
			{
				List<RowData> rowsData = new List<RowData>();

				try
				{
					using (WebClient client = new WebClient())
					{

						string response = client.DownloadString(String.Format(CatSettings.Default.SiteUrl, Environment.UserName, (previousMonth ? DateTime.Now.AddMonths(-1).Month : DateTime.Now.Month), (previousMonth && DateTime.Now.Month == 1) ? DateTime.Now.AddYears(-1).Year : DateTime.Now.Year, CatSettings.Default.Password));
						//log.Debug(Environment.NewLine + response + Environment.NewLine);
						if (!response.Contains("Login fallito"))
						{
							var htmlDoc = new HtmlAgilityPack.HtmlDocument();
							htmlDoc.LoadHtml(response);
							//Debug.WriteLine(response);
							Debug.WriteLine("----");

							int tableNo = 0;
							foreach (HtmlAgilityPack.HtmlNode table in htmlDoc.DocumentNode.SelectNodes("//tbody"))
							{
								++tableNo;
								if (tableNo == 2)
								{
									RowData rowData;
									foreach (HtmlAgilityPack.HtmlNode row in table.SelectNodes("tr"))
									{
										rowData = new RowData();
										int cellNo = 0;
										foreach (HtmlAgilityPack.HtmlNode cell in row.SelectNodes("th|td"))
										{ //Exception is thrown here
											rowData.setProp(cellNo, (cell.InnerText == "&nbsp" ? "" : cell.InnerText));
											if (cell.InnerText != "&nbsp")
											{
												log.Debug(cell.InnerText);
											}
											cellNo++;
										}

										rowsData.Add(rowData);
									}
								}
							}

							return rowsData;
						}
						else
						{
							rowsData = new List<RowData>();
							log.Warn("Unsuccessful login " + Environment.UserName + " " + CatSettings.Default.Password);
							throw new AuthenticationException("Login not successful");
						}
					}

				}
				catch (NullReferenceException ex)
				{
                    rowsData = new List<RowData>();
                    log.Warn("Exception during GetData() execution: " + ex.Message);
					//Removed Baloon notification because it can create too many messages during the day
                    /*new Microsoft.Toolkit.Uwp.Notifications.ToastContentBuilder()
                        .AddText("\u26A0\uFE0F Warning")
						.AddText("Errors in GetData() execution: " + ex.Message)
						.Show();*/
                }

				return rowsData;
            }
		}
		private static void setRandomQuote()
		{
			switch (DateTime.Now.Month) {
				case 1:
					notificationIcon.notifyIcon.Text = "Il dado è tratto";
					break;
				case 2:
					notificationIcon.notifyIcon.Text = "Quando sarai nell'arena ricorda chi è il vero nemico";
					break;
				case 3:
					notificationIcon.notifyIcon.Text = "Ricordati delle idi di marzo";
					break;
				case 4:
					notificationIcon.notifyIcon.Text = "Non si ricordano i giorni, si ricordano gli attimi";
					break;
				case 5:
					notificationIcon.notifyIcon.Text = "What you reap, is what you sow";
					break;
				case 6:
					notificationIcon.notifyIcon.Text = "La rabbia è un dono";
					break;
				case 7:
					notificationIcon.notifyIcon.Text = "Il talento sta nelle scelte";
					break;
				case 8:
					notificationIcon.notifyIcon.Text = "Siamo fatti della stessa sostanza dei sogni";
					break;
				case 9:
					notificationIcon.notifyIcon.Text = "Memento audere semper";
					break;
				case 10:
					notificationIcon.notifyIcon.Text = "Solo le persone supeficiali non giudicano dalle apparenze";
					break;
				case 11:
					notificationIcon.notifyIcon.Text = "Noi mortali non siamo che ombre e polvere. Ombre e polvere, Massimo!";
					break;
				case 12:
					notificationIcon.notifyIcon.Text = "Per arrivare all'alba non c'è altra via che la notte";
					break;
				default:
					notificationIcon.notifyIcon.Text = "";
					break;
			}
		}
		
		private static void ShowBaloon()
		{
			UpdatePartialData();

			if (String.IsNullOrEmpty(errors_refresh_notification)) {
                new Microsoft.Toolkit.Uwp.Notifications.ToastContentBuilder().AddText(message).Show();
            } else {
                new Microsoft.Toolkit.Uwp.Notifications.ToastContentBuilder().AddText(errors_refresh_notification).Show();
            }
		}
		
		private static string message = "";
		private static TimeSpan missingToWork = new TimeSpan();
		private static void UpdatePartialData()
		{
			message = "";
			errors_refresh_notification = "";
			bool someErrorsInData = false;
			bool avalaibility_required = false;
			int totBuoni = 0;
			
			if (DateTime.Now.Day == 1 || DateTime.Now.Day == 6 || DateTime.Now.Day == 7 || (DateTime.Now.Day == 8 && DateTime.Now.DayOfWeek == DayOfWeek.Monday)) { //meal tickets
				var tmp_rowDataPreviousMonth = GetData(true);
				foreach (var r in tmp_rowDataPreviousMonth) {
					if (r.raw_Causali.Contains("PASTO")) {
						totBuoni++;
					}
				}
			}
						
			notificationIcon.notifyIcon.Icon = EmbeddedResources.Manager.watching; //Resets icon for Disable function

			if (_infoToday == null)
				return;
				
			if (forcedExitTime.CompareTo(new TimeSpan(0, 0, 0)) == 0 && !enabledSmartWorkingDay) {
				if (_infoToday.entrate.Count == 0) {
					message += "\t\tNessuna timbratura";
					missingToWork = new TimeSpan(8, 30, 0).Add(CatSettings.Default.DefaultAddedWorkingTime); //with lunch
				} else if (_infoToday.entrate.Count == 1) {
					before_800 = (new TimeSpan(8, 0, 0) - _infoToday.timbrature[0].ToTimeSpan() > new TimeSpan(0, 0, 0) ? (new TimeSpan(8, 0, 0) - _infoToday.timbrature[0].ToTimeSpan()) : new TimeSpan(0, 0, 0)); //Time worked before 8:00
					if (_infoToday.entrate[0] == true) {   //Standard
						missingToWork = (new TimeSpan(8, 30, 0).Add(CatSettings.Default.DefaultAddedWorkingTime) - (DateTime.Now.TimeOfDay.Subtract(new TimeSpan(0, 1, DateTime.Now.TimeOfDay.Seconds)) - _infoToday.timbrature[0].ToTimeSpan()) + before_800);
						//message += "Entrata \t\t" + _infoToday.timbrature[0].ToString(timespanFormat);
						message += "\t\t" + missingToWork.ToString(timespanFormat) + " missing\n";
						message += "Exit time \t" + (DateTime.Now.TimeOfDay.Subtract(new TimeSpan(0, 1, DateTime.Now.TimeOfDay.Seconds)) + missingToWork).ToString(timespanFormat) + " ((30min lunch))";
					} else { //
						//Warning: wrong direction is managed
						message += "Warning";
						errors_refresh_notification = "Wrong timbratura direction (" + _infoToday.entrate.Count + " count)";
						someErrorsInData = true;
					}
				} else if (_infoToday.entrate.Count == 2) {
					if (_infoToday.entrate[0] == true && _infoToday.entrate[1] == false) {//Standard
						missingToWork = (new TimeOnly(8, 30, 0).ToTimeSpan().Add(CatSettings.Default.DefaultAddedWorkingTime) - (_infoToday.timbrature[1].ToTimeSpan() - _infoToday.timbrature[0].ToTimeSpan()));
						message += "You're eating lunch (used " + (DateTime.Now.TimeOfDay - _infoToday.timbrature[1].ToTimeSpan()).ToString(timespanFormat) + ")\n";
					} else {
						//ERRORS
						message += "Warning";
						errors_refresh_notification = "Wrong timbratura sequence (" + _infoToday.entrate.Count + " count)";
						someErrorsInData = true;
					}
				} else if (_infoToday.entrate.Count == 3 ) {
					before_800 = new TimeSpan(0, 0, 0);
					if (_infoToday.entrate[0] == true) {
						before_800 = (new TimeSpan(8, 0, 0) - _infoToday.timbrature[0].ToTimeSpan() > new TimeSpan(0, 0, 0) ? new TimeSpan(8, 0, 0) - _infoToday.timbrature[0].ToTimeSpan() : new TimeSpan(0, 0, 0)); //Time worked before 8:00
					}
					
					if (_infoToday.entrate[0] == true && _infoToday.entrate[1] == false && _infoToday.entrate[2] == true) {//Standard
                        TimeSpan ts_pausa = new TimeSpan(0, 0, 0);
						if (_infoToday.timbrature[2].ToTimeSpan() - _infoToday.timbrature[1].ToTimeSpan() < new TimeSpan(0, 30, 0)) {
							ts_pausa = new TimeSpan(0, 30, 0); //minimum
						} else {
							ts_pausa = _infoToday.timbrature[2].ToTimeSpan() - _infoToday.timbrature[1].ToTimeSpan();
						}
						missingToWork = new TimeSpan(8, 0, 0).Add(CatSettings.Default.DefaultAddedWorkingTime) + ts_pausa - (DateTime.Now.TimeOfDay.Subtract(new TimeSpan(0, 1, DateTime.Now.TimeOfDay.Seconds)) - _infoToday.timbrature[0].ToTimeSpan()) + before_800;
						message += "Exit time \t" + (_infoToday.timbrature[0].ToTimeSpan() + new TimeSpan(8, 0, 0).Add(CatSettings.Default.DefaultAddedWorkingTime) + ts_pausa + before_800).ToString(timespanFormat);
					} else {
						//ERRORS
						message += "Warning";
						errors_refresh_notification = "Wrong timbratura sequence (" + _infoToday.entrate.Count + " count)";
						someErrorsInData = true;
					}
				} else if (_infoToday.entrate.Count == 4) {
					if (_infoToday.entrate[0] == true && _infoToday.entrate[1] == false && _infoToday.entrate[2] == true && _infoToday.entrate[3] == false) {//Standard
						message += @"You're @home  worked " + ((_infoToday.timbrature[3] - _infoToday.timbrature[2]) + (_infoToday.timbrature[1] - _infoToday.timbrature[0])).ToString(timespanFormat);
					} else {
						//ERRORS
						message += "Warning";
						errors_refresh_notification = "Wrong timbratura sequence (" + _infoToday.entrate.Count + " count)";
						someErrorsInData = true;
					}
				} else if (_infoToday.entrate.Count > 4) {
					//Something wrong? Find double??
					message += "More than 4 timbrature!";
					someErrorsInData = true;
				} else {
					message += "Warning";
					errors_refresh_notification = "Wrong timbratura sequence (" + _infoToday.entrate.Count + " count)";
					someErrorsInData = true;
				}
			}
			else if (!enabledSmartWorkingDay)
			{ //forced exit time
				missingToWork = forcedExitTime.Add(new TimeSpan(0, 0, 0)) - (DateTime.Now.TimeOfDay.Subtract(new TimeSpan(0, 1, DateTime.Now.TimeOfDay.Seconds)));
				message += "FORCED exit time \t" + (forcedExitTime).ToString(timespanFormat);
			}
			else
			{
                message += "SW day: \t\t[ 9:30 - 12:30   14:00 - 16:30 ]\n";

				if (DateTime.Now.TimeOfDay <= new TimeSpan(9, 30, 0))
                {
					missingToWork = new TimeSpan(16, 30, 0) - DateTime.Now.TimeOfDay;
					message += "\t\t" + (new TimeSpan(9, 30, 0) - DateTime.Now.TimeOfDay).ToString(timespanFormat) + " to availability (morning)\n";
					message += "\t\tAvailability NOT required\n";
                }
				else if (DateTime.Now.TimeOfDay > new TimeSpan(9, 30, 0) && DateTime.Now.TimeOfDay <= new TimeSpan(12, 30, 0))
                { //SW morning
                    missingToWork = new TimeSpan(5, 30, 0) - (DateTime.Now.TimeOfDay - new TimeSpan(9, 30, 0));
                    message += "\t\t" + (new TimeSpan(12, 30, 0) - DateTime.Now.TimeOfDay).ToString(timespanFormat) + " to lunch\n";
					avalaibility_required = true;
                    message += "\t\tAvailability REQUIRED\n";
                }
                else if(DateTime.Now.TimeOfDay > new TimeSpan(12, 30, 0) && DateTime.Now.TimeOfDay <= new TimeSpan(14, 0, 0))
                { // SW lunch
                    missingToWork = new TimeSpan(2, 30, 0);
                    message += "\t\t" + (new TimeSpan(14, 0, 0) - DateTime.Now.TimeOfDay).ToString(timespanFormat) + " to availability (afternoon)\n";
                    message += "\t\tAvailability NOT required\n";
                }
                else if (DateTime.Now.TimeOfDay > new TimeSpan(14, 0, 0) && DateTime.Now.TimeOfDay <= new TimeSpan(16, 30, 0))
                {
                    missingToWork = new TimeSpan(2, 30, 0) - (DateTime.Now.TimeOfDay - new TimeSpan(14, 0, 0));
                    message += "\t\t" + (new TimeSpan(16, 30, 0) - DateTime.Now.TimeOfDay).ToString(timespanFormat) + " to free time\n";
                    avalaibility_required = true;
                    message += "\t\tAvailability REQUIRED\n";
                }
				else
				{
                    missingToWork = new TimeSpan(16, 30, 0) - DateTime.Now.TimeOfDay;
                    message += "\t\tExtra time: " + (-missingToWork).ToString(timespanFormat) + " ! \n";
                    message += "\t\tAvailability NOT required\n";
                }
            }
		
			Period sinceHire = Period.Between(LocalDateTime.FromDateTime(CatSettings.Default.Hire_date), LocalDateTime.FromDateTime(DateTime.Now));
			try
			{
				message += "\nSince hire \t" + sinceHire.Years + " years, " + sinceHire.Months + " months, " + sinceHire.Days + " days";
				message += "\nMonth extra \t" + _infoTotals.Find(x => x.raw_Giorno == "Tot. straord.").raw_Timbrature + " h";
				message += "\n";
			}
			catch (Exception ex)
			{
				message += "Error reading timbrature\n" + ex.Message + "\n";
			}

            if (DateTime.Now.Day == 1 || DateTime.Now.Day == 6 || DateTime.Now.Day == 7 || (DateTime.Now.Day == 8 && DateTime.Now.DayOfWeek == DayOfWeek.Monday)) { //meal tickets
				message += "\n - TICKETS (" + new DateTimeFormatInfo().GetAbbreviatedMonthName(DateTime.Now.AddMonths(-1).Month) + ")  \t#" + totBuoni + "   ( " + CatSettings.Default.BuonoPastoPrice * totBuoni + "€ )";
			}
			
			System.Globalization.CultureInfo currentCulture = System.Globalization.CultureInfo.CurrentCulture;
			int weekNo = currentCulture.Calendar.GetWeekOfYear(DateTime.Now.Date, currentCulture.DateTimeFormat.CalendarWeekRule, currentCulture.DateTimeFormat.FirstDayOfWeek);
			string weekMessage = (CatSettings.Default.ShowCurrentWeekInfo ? "wk." + weekNo.ToString("00") : "");			
			if (_infoToday.timbrature.Count > 0) {
				string defaultOvertime = (CatSettings.Default.DefaultAddedWorkingTime.Equals(TimeSpan.Zero) ? "" : "+" + CatSettings.Default.DefaultAddedWorkingTime.ToString(timespanFormat));
				message += "\n" + weekMessage + "\t\t\t   " + (defaultOvertime == "" ? "\t" : "") + "@" + _infoToday.timbrature[0].ToString(timespanFormat) + defaultOvertime;
			} else {
				message += "\n" + weekMessage;
			}

			if (!enabledSmartWorkingDay)
			{
				if (missingToWork.CompareTo(new TimeSpan(8, 0, 0).Add(CatSettings.Default.DefaultAddedWorkingTime)) > 0)
				{
					notificationIcon.notifyIcon.Text = "No work done";
				}
				else
				{
					notificationIcon.notifyIcon.Text = (missingToWork < new TimeSpan(0, 0, 0) ? ((-(missingToWork - before_800)).ToString(timespanFormat)) + " extra" : missingToWork.ToString(timespanFormat) + " left");
				}

				if (CatSettings.Default.EnableFinalAlertBaloon && (lastNotificationDate.Date != DateTime.Now.Date))
				{ // Not already shown
					if (missingToWork <= new TimeSpan(0, 0, 0))
					{
						lastNotificationDate = DateTime.Now;
						new Microsoft.Toolkit.Uwp.Notifications.ToastContentBuilder().AddText("Tempus fugit!").Show();
					}
				}

				if (enabledTimer)
				{
					if (!someErrorsInData)
					{
						SetIcon(missingToWork);
					}
					else
					{
						notificationIcon.notifyIcon.Icon = EmbeddedResources.Manager.unknown;
						notificationIcon.notifyIcon.Text = "Errors in data";
					}
				}
			}
			else
			{
                //Smart working Day
                notificationIcon.notifyIcon.Text = "Smart Working";
                if (avalaibility_required)
				{
					notificationIcon.notifyIcon.Icon = Icon.FromHandle(EmbeddedResources.Manager.work_from_home.GetHicon());
				}
				else
				{
                    notificationIcon.notifyIcon.Icon = Icon.FromHandle(EmbeddedResources.Manager.work_from_home_END.GetHicon());
                }
            }
		}
		
		//TODO: Something wrong when timbratura before 8:00 (shows Flag also after 16:30) ONLY TO VERIFY!!
		private static void SetIcon(TimeSpan tmp_missing)
		{		
			if (tmp_missing <= new TimeSpan(-2, 0, 0)) {
				notificationIcon.notifyIcon.Icon = Icon.FromHandle(EmbeddedResources.Manager.owl.GetHicon());
			} else if (tmp_missing <= new TimeSpan(-1, 0, 0)) {
				notificationIcon.notifyIcon.Icon = EmbeddedResources.Manager.superman;
			} else if (tmp_missing <= new TimeSpan(0, 0, 0)) {
				notificationIcon.notifyIcon.Icon = (_keepScreenUnlockedEnabled ? EmbeddedResources.Manager.minus_0_p : EmbeddedResources.Manager.circle_green);
			} else if (tmp_missing <= new TimeSpan(0, 30, 0)) {
				if (tmp_missing > new TimeSpan(0, 15, 0))
				{
					notificationIcon.notifyIcon.Icon = EmbeddedResources.Manager.finishFlag;
				}
				else
				{
                    notificationIcon.notifyIcon.Icon = EmbeddedResources.Manager.finishFlag2;
                }
			} else if (tmp_missing <= new TimeSpan(1, 30, 0)) {
				notificationIcon.notifyIcon.Icon = (_keepScreenUnlockedEnabled ? EmbeddedResources.Manager.minus_1_p : EmbeddedResources.Manager.minus_1);
			} else if (tmp_missing <= new TimeSpan(2, 30, 0)) {
				notificationIcon.notifyIcon.Icon = (_keepScreenUnlockedEnabled ? EmbeddedResources.Manager.minus_2_p : EmbeddedResources.Manager.minus_2);
			} else if (tmp_missing <= new TimeSpan(3, 30, 0)) {
				notificationIcon.notifyIcon.Icon = (_keepScreenUnlockedEnabled ? EmbeddedResources.Manager.minus_3_p : EmbeddedResources.Manager.minus_3);
			} else if (tmp_missing <= new TimeSpan(4, 30, 0)) {
				notificationIcon.notifyIcon.Icon = (_keepScreenUnlockedEnabled ? EmbeddedResources.Manager.minus_4_p : EmbeddedResources.Manager.minus_4);
			} else if (tmp_missing <= new TimeSpan(5, 30, 0)) {
				notificationIcon.notifyIcon.Icon = (_keepScreenUnlockedEnabled ? EmbeddedResources.Manager.minus_5_p : EmbeddedResources.Manager.minus_5);
			} else if (tmp_missing <= new TimeSpan(6, 30, 0)) {
				notificationIcon.notifyIcon.Icon = (_keepScreenUnlockedEnabled ? EmbeddedResources.Manager.minus_6_p : EmbeddedResources.Manager.minus_6);
			} else if (tmp_missing <= new TimeSpan(7, 30, 0)) {
				notificationIcon.notifyIcon.Icon = (_keepScreenUnlockedEnabled ? EmbeddedResources.Manager.minus_7_p : EmbeddedResources.Manager.minus_7);
			} else if (tmp_missing <= new TimeSpan(8, 0, 0)) {
				notificationIcon.notifyIcon.Icon = (_keepScreenUnlockedEnabled ? EmbeddedResources.Manager.minus_8_p : EmbeddedResources.Manager.minus_8);
			}
		}

        static void EnsureShortcut(string appId, string shortcutNam)
        {
            string shortcutPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                "Programs",
                "CatNotify.lnk");

            if (!System.IO.File.Exists(shortcutPath))
            {
                WshShell shell = new WshShell();
                IWshShortcut shortcut = (IWshShortcut)shell.CreateShortcut(shortcutPath);
                shortcut.TargetPath = Environment.ProcessPath;
                shortcut.Arguments = "";
                shortcut.Description = "CatNotify App";
                shortcut.WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory;
                shortcut.Save();

                // Associa AppID al collegamento
                Windows.UI.Notifications.ToastNotificationManager.CreateToastNotifier(appId);
            }
        }

        public static void OpenURL(string target, IWin32Window? owner = null)
        {
            if (string.IsNullOrWhiteSpace(target))
            {
                MessageBox.Show(owner, "Missing target.", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = target,
                    UseShellExecute = true // required on .NET 5+ to delegate to the OS shell
                };
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                MessageBox.Show(owner,
                    $"Unable to open:\n{target}\n\nDetails: {ex.Message}",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
