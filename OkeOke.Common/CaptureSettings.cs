using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;

namespace OkeOke.Common
{
   [DataContract]
   public class CaptureSettings 
#if !SILVERLIGHT
      : ICloneable
#endif
   {
      public static CaptureSettings Instance
      {
         get
         {
            if (_instance == null)
            {
               //TODO
               _instance = new CaptureSettings();
            }

            return _instance;
         }
      }
      private static CaptureSettings _instance;
      
      /// <summary>
      /// e.g. webcam
      /// </summary>
      [DataMember]
      public string SelectedVideoDevice { get; set; }

      /// <summary>
      /// default to Microsoft Video 1
      /// </summary>
      [DataMember]
      public string SelectedVideoCompressor { get; set; }

      /// <summary>
      /// e.g. webcam
      /// </summary>
      [DataMember]
      public string SelectedAudioDevice { get; set; }

      /// <summary>
      /// default to null
      /// </summary>
      [DataMember]
      public string SelectedAudioCompressor { get; set; }

      /// <summary>
      /// FrameRate
      /// </summary>
      [DataMember]
      public int? FrameRate { get; set; }

      /// <summary>
      ///  FrameWidth
      /// </summary>
      [DataMember]
      public int? FrameWidth { get; set; }

      /// <summary>
      ///  FrameHeight
      /// </summary>
      [DataMember]
      public int? FrameHeight { get; set; }

      /// <summary>
      ///  FrameHeight
      /// </summary>
      [DataMember]
      public bool IsFrameWidth320 { get; set; }

      public CaptureSettings()
      {
         IsFrameWidth320 = true;
      }

      public object Clone()
      {
         return this.MemberwiseClone();
      }

      public override bool Equals(object obj)
      {
         CaptureSettings comparedTo = obj as CaptureSettings;
         if (comparedTo == null)
            return false;

         return this.FrameHeight == comparedTo.FrameHeight &&
            this.FrameRate == comparedTo.FrameRate &&
            this.FrameWidth == comparedTo.FrameWidth &&
            this.IsFrameWidth320 == comparedTo.IsFrameWidth320 &&
            this.SelectedAudioCompressor == comparedTo.SelectedAudioCompressor &&
            this.SelectedAudioDevice == comparedTo.SelectedAudioDevice &&
            this.SelectedVideoCompressor == comparedTo.SelectedVideoCompressor &&
            this.SelectedVideoDevice == comparedTo.SelectedVideoDevice;
      }
   }
}
