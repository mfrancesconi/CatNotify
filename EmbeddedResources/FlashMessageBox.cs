/*
 * Created by SharpDevelop.
 * User: maurofr
 * Date: 11/03/2016
 * Time: 10:19
 * 
 * https://social.msdn.microsoft.com/Forums/vstudio/en-US/3e530f81-75f7-4268-b13b-184ef1ab07ed/blinking-messagebox?forum=wpf
 */
using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace EmbeddedResources
{
	public class FlashMessageBox
	{
	    [StructLayout (LayoutKind.Sequential)]
	    struct FLASHWINFO
	    {
	        public UInt32 cbSize;
	        public IntPtr hwnd;
	        public Int32 dwFlags;
	        public UInt32 uCount;
	        public Int32 dwTimeout;
	    }
	 
	    enum FlashWindowFlags
	    {
	        // stop flashing
	        FLASHW_STOP = 0,
	 
	        // flash the window title
	        FLASHW_CAPTION = 1,
	 
	        // flash the taskbar button
	        FLASHW_TRAY = 2,
	 
	        // 1 | 2
	        FLASHW_ALL = 3,
	 
	        // flash continuously
	        FLASHW_TIMER = 4,
	 
	        // flash until the window comes to the foreground
	        FLASHW_TIMERNOFG = 12
	    }
	 
	    [DllImport ("user32.dll" )]
	    static extern Int32 FlashWindowEx(ref FLASHWINFO pwfi);
	 
	    [DllImport ("user32.dll" , CharSet = CharSet.Auto, SetLastError = true )]
	    static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);
	 
	    [DllImport ("user32.dll" )]
	    [return : MarshalAs (UnmanagedType.Bool)]
	    static extern bool EnumThreadWindows(uint threadId, EnumThreadWindowsProc lpfn, IntPtr lParam);
	 
	    [DllImport ("Kernel32.Dll" )]
	    public static extern uint GetCurrentThreadId();
	 
	    delegate DialogResult ShowMessageBoxDelegate (MessageBoxData data);
	    delegate bool EnumThreadWindowsProc (IntPtr ptr, uint lParam);
	 
	    static void Flash(IntPtr handle, FlashWindowFlags flags)
	    {
	        FLASHWINFO fw = new FLASHWINFO ();
	 
	        fw.cbSize = Convert.ToUInt32(Marshal.SizeOf(typeof (FLASHWINFO )));
	        fw.hwnd = handle;
	        fw.dwFlags = (int )flags;
	        fw.uCount = UInt32.MaxValue;
	 
	        FlashWindowEx(ref fw);
	    }
	 
	    static volatile bool _inMessageBoxLoad = false ;
	    static volatile string _caption = String.Empty;
	    static volatile IntPtr _messageBoxHandle = IntPtr.Zero;
	    static volatile uint _messageBoxLoaderThreadId;
	 
	    static bool EnumWindowsFunc(IntPtr hwnd, uint lParam)
	    {
	        StringBuilder sb = new StringBuilder (1024);
	        GetWindowText(hwnd, sb, sb.Capacity);
	        if (sb.ToString() == _caption) {
	            _messageBoxHandle = hwnd;
	            return false ;
	        }
	 
	        return true ;
	    }
	 
	    static DialogResult ShowMessageBox(MessageBoxData data)
	    {
	        _messageBoxLoaderThreadId = GetCurrentThreadId();
	        _inMessageBoxLoad = true ;
	        return MessageBox.Show(data.Text, data.Caption, data.Buttons, data.Icon, data.DefaultButton);
	    }
	 
	    struct MessageBoxData
	    {
	        public string Text { get ; set ; }
	        public string Caption { get ; set ; }
	        public MessageBoxButtons Buttons { get ; set ; }
	        public MessageBoxIcon Icon { get ; set ; }
	        public MessageBoxDefaultButton DefaultButton { get ; set ; }
	    }
	 
	    public static DialogResult Show(string text)
	    {
	        return Show(text, String.Empty);
	    }
	 
	    public static DialogResult Show(string text, string caption)
	    {
	        return Show(text, caption, MessageBoxButtons.OK);
	    }
	 
	    public static DialogResult Show(string text, string caption, MessageBoxButtons buttons)
	    {
	        return Show(text, caption, buttons, MessageBoxIcon.Information);
	    }
	 
	    public static DialogResult Show(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
	    {
	        return Show(text, caption, buttons, icon, MessageBoxDefaultButton.Button1);
	    }
	 
	    public static DialogResult Show(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon, MessageBoxDefaultButton defaultButton)
	    {
	        _caption = caption;
	        ShowMessageBoxDelegate del = new ShowMessageBoxDelegate (ShowMessageBox);
	        IAsyncResult ar = del.BeginInvoke(new MessageBoxData { Text = text, Caption = caption, Buttons = buttons, Icon = icon, DefaultButton = defaultButton }, null , null );
	 
	        while (!_inMessageBoxLoad) {
	        }
	 
	        // wait briefly to allow message box function to be called
	        Thread.Sleep(25);
	 
	        EnumThreadWindows(_messageBoxLoaderThreadId, new EnumThreadWindowsProc (EnumWindowsFunc), IntPtr.Zero);
	 
	        Flash(_messageBoxHandle, FlashWindowFlags.FLASHW_ALL);
	        DialogResult result = del.EndInvoke(ar);
	        Flash(_messageBoxHandle, FlashWindowFlags.FLASHW_STOP);
	 
	        return result;
	    }
	}
}
