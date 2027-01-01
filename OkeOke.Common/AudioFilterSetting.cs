using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;
using System.IO;
using System.ComponentModel;
using System.Windows.Threading;

namespace OkeOke.Common
{
    [DataContract]
   public class AudioFilterSetting 
#if !SILVERLIGHT
       : ICloneable, INotifyPropertyChanged
#endif
    {
        [DataMember]
        public string Name { get; set; }

        [DataMember]
        public float Eq0 { get; set; }

        [DataMember]
        public float Eq1 { get; set; }

        [DataMember]
        public float Eq2 { get; set; }

        [DataMember]
        public float Eq3 { get; set; }

        [DataMember]
        public float Eq4 { get; set; }

        [DataMember]
        public float Eq5 { get; set; }

        [DataMember]
        public float Eq6 { get; set; }

        [DataMember]
        public float Eq7 { get; set; }

        [DataMember]
        public float Eq8 { get; set; }

        [DataMember]
        public float Eq9 { get; set; }

        [DataMember]
        public float PitchOffset
        {
           get { return _pitchOffset; }
           set
           {
              _pitchOffset = value;
#if !SILVERLIGHT
              OnPropertyChanged("PitchOffset");
#endif
           }
        }
        private float _pitchOffset;

        [DataMember]
        public bool Enable51Audio { get; set; }

        public AudioFilterSetting()
        {
            Reset();
        }

        public void Reset()
        {
            Eq0 = 0;
            Eq1 = 0;
            Eq2 = 0;
            Eq3 = 0;
            Eq4 = 0;
            Eq5 = 0;
            Eq6 = 0;
            Eq7 = 0;
            Eq8 = 0;
            Eq9 = 0;
            PitchOffset = 0;
            Enable51Audio = false;
        }

        public bool IsEqEmpty()
        {
            return this.Eq0 == 0 &&
                this.Eq1 == 0 &&
                this.Eq2 == 0 &&
                this.Eq3 == 0 &&
                this.Eq4 == 0 &&
                this.Eq5 == 0 &&
                this.Eq6 == 0 &&
                this.Eq7 == 0 &&
                this.Eq8 == 0 &&
                this.Eq9 == 0;
        }

        public string GetEqualizerSetting()
        {
            if (IsEqEmpty())
                return null;
            else
                return string.Format("{0:0.00}:{1:0.00}:{2:0.00}:{3:0.00}:{4:0.00}:{5:0.00}:{6:0.00}:{7:0.00}:{8:0.00}:{9:0.00}", Eq0, Eq1, Eq2, Eq3, Eq4, Eq5, Eq6, Eq7, Eq8, Eq9);
        }

        public override string ToString()
        {
            return string.Format("{0:0.00}:{1:0.00}:{2:0.00}:{3:0.00}:{4:0.00}:{5:0.00}:{6:0.00}:{7:0.00}:{8:0.00}:{9:0.00} {10} {11}", Eq0, Eq1, Eq2, Eq3, Eq4, Eq5, Eq6, Eq7, Eq8, Eq9, PitchOffset, Enable51Audio);
        }

        public override int GetHashCode()
        {
            return this.ToString().GetHashCode();
        }

        public override bool Equals(object obj)
        {
            if (obj == null || !(obj is AudioFilterSetting))
                return false;

            AudioFilterSetting comparedTo = obj as AudioFilterSetting;
            return this.Eq0 == comparedTo.Eq0 &&
                this.Eq1 == comparedTo.Eq1 &&
                this.Eq2 == comparedTo.Eq2 &&
                this.Eq3 == comparedTo.Eq3 &&
                this.Eq4 == comparedTo.Eq4 &&
                this.Eq5 == comparedTo.Eq5 &&
                this.Eq6 == comparedTo.Eq6 &&
                this.Eq7 == comparedTo.Eq7 &&
                this.Eq8 == comparedTo.Eq8 &&
                this.Eq9 == comparedTo.Eq9 &&
                this.PitchOffset == comparedTo.PitchOffset &&
                this.Enable51Audio == comparedTo.Enable51Audio;
        }

        public object Clone()
        {
            AudioFilterSetting clone = new AudioFilterSetting();
            clone.Eq0 = this.Eq0;
            clone.Eq1 = this.Eq1;
            clone.Eq2 = this.Eq2;
            clone.Eq3 = this.Eq3;
            clone.Eq4 = this.Eq4;
            clone.Eq5 = this.Eq5;
            clone.Eq6 = this.Eq6;
            clone.Eq7 = this.Eq7;
            clone.Eq8 = this.Eq8;
            clone.Eq9 = this.Eq9;
            clone.Enable51Audio = this.Enable51Audio;
            clone.PitchOffset = this.PitchOffset;

            return clone;
        }

        //public void PersistSetting()
        //{
        //    try
        //    {
        //        DataContractSerializer serializer = new DataContractSerializer(typeof(AudioFilterSetting));
        //        using (StreamWriter writer = new StreamWriter("AudioFilterSetting.xml"))
        //        {
        //            serializer.WriteObject(writer.BaseStream, this);
        //        }
        //    }
        //    catch { }
        //}

        //public static AudioFilterSetting RetriveSetting()
        //{
        //    AudioFilterSetting setting = null;
        //    try
        //    {
        //        DataContractSerializer serializer = new DataContractSerializer(typeof(AudioFilterSetting));
        //        using (StreamReader reader = new StreamReader("AudioFilterSetting.xml"))
        //        {
        //            setting = serializer.ReadObject(reader.BaseStream) as AudioFilterSetting;
        //        }
        //    }
        //    catch 
        //    {
        //        setting = new AudioFilterSetting();
        //    }

        //    return setting;
        //}

#if !SILVERLIGHT
        #region INotifyPropertyChanged Members

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged(string name)
        {
           PropertyChangedEventHandler handler = PropertyChanged;

           if (handler != null)
           {
              //dispatcher only works for wpf, not winform
              Dispatcher currentDispatcher = null;
              DispatcherObject dispatcherInvoker = handler.Target as DispatcherObject;

              if (dispatcherInvoker != null)
              {
                 currentDispatcher = dispatcherInvoker.Dispatcher;

                 if (currentDispatcher.Thread.ManagedThreadId != System.Threading.Thread.CurrentThread.ManagedThreadId)
                 {
                    currentDispatcher.BeginInvoke(handler, this, new PropertyChangedEventArgs(name));
                    return;
                 }
              }

              handler(this, new PropertyChangedEventArgs(name));
           }
        }

        #endregion
#endif
    }
}
