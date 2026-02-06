/*
 * Created by SharpDevelop.
 * User: MauroFr
 * Date: 10/08/2016
 * Time: 10:31
 * 
 * To change this template use Tools | Options | Coding | Edit Standard Headers.
 */
using System;

namespace EmbeddedResources
{
	using System;
	using System.Collections.Generic;
	using System.Runtime.Serialization;
	using System.Xml;
	using System.Xml.Schema;
	using System.Xml.Serialization;

	[Serializable]
	[XmlRoot("SortedList")]
	public class SerializableSortedList<TKey, TValue>
        : SortedList<TKey, TValue>, IXmlSerializable
	{
		private const string DefaultTagItem = "Item";
		private const string DefaultTagKey = "Key";
		private const string DefaultTagValue = "Value";
		private static readonly XmlSerializer KeySerializer = new XmlSerializer(typeof(TKey));
		private static readonly XmlSerializer ValueSerializer = new XmlSerializer(typeof(TValue));

		public SerializableSortedList()
			: base()
		{
		}

		protected virtual string ItemTagName {
			get { return DefaultTagItem; }
		}

		protected virtual string KeyTagName {
			get { return DefaultTagKey; }
		}

		protected virtual string ValueTagName {
			get { return DefaultTagValue; }
		}

		public XmlSchema GetSchema()
		{
			return null;
		}

		public void ReadXml(XmlReader reader)
		{
			bool wasEmpty = reader.IsEmptyElement;

			//reader.Read();

			if (wasEmpty) {
				return;
			}

			/*try {
				while (reader.NodeType != XmlNodeType.EndElement) {
					reader.ReadStartElement(this.ItemTagName);
					try {
						TKey tKey;
						TValue tValue;

						reader.ReadStartElement(this.KeyTagName);
						try {
							tKey = (TKey)KeySerializer.Deserialize(reader);
						} finally {
							reader.ReadEndElement();
						}

						reader.ReadStartElement(this.ValueTagName);
						try {
							tValue = (TValue)ValueSerializer.Deserialize(reader);
						} finally {
							reader.ReadEndElement();
						}

						this.Add(tKey, tValue);
					} finally {
						reader.ReadEndElement();
					}

					reader.MoveToContent();
				}
			} finally {
				reader.ReadEndElement();
			}*/
			
			while (reader.Read()) {
				if (reader.NodeType == XmlNodeType.Element && reader.Name == DefaultTagItem) {
					TKey tKey;
					TValue tValue;
					
					reader.Read(); // \n
					reader.Read();
					
					reader.ReadStartElement(this.KeyTagName);
					try {
						tKey = (TKey)KeySerializer.Deserialize(reader);
					} finally {
						reader.ReadEndElement();
					}

					reader.ReadStartElement(this.ValueTagName);
					try {
						tValue = (TValue)ValueSerializer.Deserialize(reader);
					} finally {
						reader.ReadEndElement();
					}

					this.Add(tKey, tValue);
				}
			}
		}

		public void WriteXml(XmlWriter writer)
		{
			writer.WriteStartElement("DayActivity");
			
			foreach (KeyValuePair<TKey, TValue> keyValuePair in this) {
				writer.WriteStartElement(this.ItemTagName);
				try {
					writer.WriteStartElement(this.KeyTagName);
					try {
						KeySerializer.Serialize(writer, keyValuePair.Key);
					} finally {
						writer.WriteEndElement();
					}

					writer.WriteStartElement(this.ValueTagName);
					try {
						ValueSerializer.Serialize(writer, keyValuePair.Value);
					} finally {
						writer.WriteEndElement();
					}
				} finally {
					writer.WriteEndElement();
				}
			}
			writer.WriteEndElement();
		}
	}
}
