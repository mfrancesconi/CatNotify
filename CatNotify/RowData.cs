/*
 * Created by SharpDevelop.
 * User: MauroFr
 * Date: 06/09/2017
 * Time: 17:14
 * 
 * To change this template use Tools | Options | Coding | Edit Standard Headers.
 */
using System;
using System.Collections.Generic;

namespace CatNotify
{
	/// <summary>
	/// Description of RowData.
	/// </summary>
	public class RowData
	{
		private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(CatNotify.NotificationIcon));
		
		public string raw_Giorno { get; set; }
		public bool HasValue_raw_Giorno {
			get {
				return !String.IsNullOrEmpty(raw_Giorno);
			}
		}
		public string raw_Timbrature { get; set; }
		public string raw_Verso { get; set; }
		public string raw_Anomalie { get; set; }
		public string raw_Causali { get; set; }
		public string raw_Ore { get; set; }
		
		public string giornoSettimanaTestuale;
		public DateTime giorno;
		public List<bool> entrate = new List<bool>();
		public List<TimeOnly> timbrature = new List<TimeOnly>();
		
		public RowData()
		{
			raw_Giorno = String.Empty;
            raw_Timbrature = String.Empty;
			raw_Verso = String.Empty;
			raw_Anomalie = String.Empty;
			raw_Causali = String.Empty;
			raw_Ore = String.Empty;
			giornoSettimanaTestuale = String.Empty;
        }
		
		public void setProp(int propNo, string value)
		{
			log.Debug("setProp: " + propNo.ToString() + ", " + value);
			
			switch (propNo) {
				case 0:
					raw_Giorno = value;
					System.Diagnostics.Debug.WriteLine("value case 0: " + value);
					if (raw_Giorno.Length == 13 && !raw_Giorno.Contains("Tot.") && !raw_Giorno.Contains("LAVORO REMOTO")) { //!raw_Giorno.Contains("Tot.") Removed ending Totals
						string tmp_giornoSettimanaTestuale = raw_Giorno.Substring(0, 2);
						switch (tmp_giornoSettimanaTestuale) {
							case "Lu":
								giornoSettimanaTestuale = "Lunedì";
								break;
							case "Ma":
								giornoSettimanaTestuale = "Martedì";
								break;
							case "Me":
								giornoSettimanaTestuale = "Mercoledì";
								break;
							case "Gi":
								giornoSettimanaTestuale = "Giovedì";
								break;
							case "Ve":
								giornoSettimanaTestuale = "Venerdì";
								break;
							case "Sa":
								giornoSettimanaTestuale = "Sabato";
								break;
							case "Do":
								giornoSettimanaTestuale = "Domenica";
								break;
							default:
								giornoSettimanaTestuale = "";
								break;
						}
						
						try {
							int tmp_giorno = int.Parse(raw_Giorno.Substring(3, 2));
							int tmp_mese = int.Parse(raw_Giorno.Substring(6, 2));
							int tmp_anno = int.Parse(raw_Giorno.Substring(9, 4));
						
							giorno = new DateTime(tmp_anno, tmp_mese, tmp_giorno);
						} catch (Exception ex) {
							log.Error(ex.StackTrace);
						}
					}
					break;
				case 1:
					raw_Timbrature = value.Replace("*", ""); // * present when forced by HR
					System.Diagnostics.Debug.WriteLine("value case 1: " + value);
					if (raw_Timbrature != "" && raw_Timbrature != "Nessuna timbratura" && raw_Timbrature.Length > 4) { //raw_Timbrature.Length > 4 for ending cumulative data
						if (raw_Timbrature.Split(':').Length - 1 >= 1) { //Not total
							for (int i = 0; i < raw_Timbrature.Length / 5; i++) {
								string partialTimbratura = raw_Timbrature.Replace("A", "").Substring(i * 5, 5);
								int tmp_hours = int.Parse(partialTimbratura.Substring(0, 2));
								string split_char = partialTimbratura.Substring(2, 1);
								int tmp_minutes = int.Parse(partialTimbratura.Substring(3, 2));
								timbrature.Add(new TimeOnly(tmp_hours, tmp_minutes, 0));
							}
						} else {
							//skip
						}
					}
					break;
				case 2:
					raw_Verso = value;
					System.Diagnostics.Debug.WriteLine("value case 2: " + value);
					foreach (string tmp_verso in raw_Verso.Split(new char[] {' '}, StringSplitOptions.RemoveEmptyEntries)) {
						switch (tmp_verso.TrimEnd()) {
							case "Entrata":
								entrate.Add(true);
								break;
							case "Uscita":
								entrate.Add(false);
								break;
							default:
								throw new Exception("Verso value not managed: " + tmp_verso);
						}
					}
					break;
				case 3:
					raw_Anomalie = value;
					break;
				case 4:
					raw_Causali = value;
					break;
				case 5:
					raw_Ore = value;
					break;
					
				default:
					throw new Exception("Cannot set RowData Property");
			}
		}
	}
}
