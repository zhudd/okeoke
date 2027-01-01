using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Runtime.Serialization;
using System.ComponentModel;
using System.Windows.Threading;

namespace OkeOke.Common
{
   [DataContract]
   public class MixerSetting
#if !SILVERLIGHT
       : INotifyPropertyChanged, ICloneable 
#endif
   {
      #region volume adjust
      [DataMember]
      public double AccVolumeAdjust { get; set; }

      [DataMember]
      public double MyPerfVolumeAdjust { get; set; }
      #endregion

      #region effect setting
      [DataMember]
      public int Bass { get; set; }

      [DataMember]
      public int Treble { get; set; }

      [DataMember]
      public double Pitch { get; set; }

      [DataMember]
      public bool EnableChorus { get { return _enableChorus; } set { _enableChorus = value; 
#if !SILVERLIGHT 
         OnPropertyChanged("EnableChorus"); 
#endif 
      } }
      private bool _enableChorus;

      [DataMember]
      public bool EnableEcho { get { return _enableEcho; } set { _enableEcho = value;
#if !SILVERLIGHT
         OnPropertyChanged("EnableEcho");
#endif
         } }
      private bool _enableEcho;

      [DataMember]
      public bool EnableNoiseReduce { get { return _enableNoiseReduce; } set { _enableNoiseReduce = value;
#if !SILVERLIGHT
         OnPropertyChanged("EnableNoiseReduce"); 
#endif
         } }
      private bool _enableNoiseReduce;

      [DataMember]
      public double NoiseStartTime { get; set; }

      [DataMember]
      public double NoiseDuration { get; set; }

      [DataMember]
      public double NoiseReductionAmount { get; set; }

      [DataMember]
      public ChorusSetting ChorusSetting { get; set; }

      [DataMember]
      public EchoSetting EchoSetting { get; set; }

      [DataMember]
      public bool EnableAllPassFilter 
      {
         get { return _enableAllPassFilter; } 
         set 
         { 
            _enableAllPassFilter = value; 
#if !SILVERLIGHT
            OnPropertyChanged("EnableAllPassFilter");
#endif            
         }
      }
      private bool _enableAllPassFilter;

      /// <summary>
      /// khz
      /// </summary>
      [DataMember]
      public double AllPassFilterStartFreq { get; set; }

      /// <summary>
      /// khz
      /// </summary>
      [DataMember]
      public double AllPassFilterEndFreq { get; set; }

      [DataMember]
      public bool EnableContrast { get { return _enableContrast; } set { _enableContrast = value;
#if !SILVERLIGHT
         OnPropertyChanged("EnableContrast"); 
#endif         
         } }
      private bool _enableContrast;

      /// <summary>
      /// 0-100, 75 default
      /// </summary>
      [DataMember]
      public int ContrastEnhancementAmount { get; set; }

      #endregion

      public MixerSetting()
      {
         AccVolumeAdjust = 0.707;
         MyPerfVolumeAdjust = 0.707;

         Bass = 7;
         Treble = 7;
         ChorusSetting = new ChorusSetting(1);
         EchoSetting = new EchoSetting(1);

         EnableNoiseReduce = false;
         NoiseStartTime = 0;
         NoiseDuration = 2;
         NoiseReductionAmount = 0.3;

         EnableContrast = false;
         ContrastEnhancementAmount = 75;

         EnableAllPassFilter = false;
         AllPassFilterStartFreq = 0;
         AllPassFilterEndFreq = 22;
      }

#if !SILVERLIGHT
      #region INotifyPropertyChanged Members

      public event PropertyChangedEventHandler PropertyChanged;

      public void OnPropertyChanged(string name)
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

      public object Clone()
      {
         MixerSetting clone = new MixerSetting();
         clone.AccVolumeAdjust = this.AccVolumeAdjust;
         clone.MyPerfVolumeAdjust = this.MyPerfVolumeAdjust;
         clone.Bass = this.Bass;
         clone.Treble = this.Treble;
         clone.ChorusSetting = this.ChorusSetting.Clone() as ChorusSetting;
         clone.EchoSetting = this.EchoSetting.Clone() as EchoSetting;
         clone.EnableNoiseReduce = this.EnableNoiseReduce;
         clone.NoiseStartTime = this.NoiseStartTime;
         clone.NoiseDuration = this.NoiseDuration;
         clone.NoiseReductionAmount = this.NoiseReductionAmount;
         clone.EnableContrast = this.EnableContrast;
         clone.ContrastEnhancementAmount = this.ContrastEnhancementAmount;
         clone.EnableAllPassFilter = this.EnableAllPassFilter;
         clone.AllPassFilterStartFreq = this.AllPassFilterStartFreq;
         clone.AllPassFilterEndFreq = this.AllPassFilterEndFreq;

         return clone;
      }
   }

   [DataContract]
   public class EchoSetting
#if !SILVERLIGHT
      : ICloneable
#endif
   {
      [DataMember]
      public double GainIn { get; set; }

      [DataMember]
      public double GainOut { get; set; }

      [DataMember]
      public bool UseDefaultOption { get; set; }

      [DataMember]
      public List<EchoOption> Options { get; set; }

      public EchoSetting()
      {
         GainIn = 0.8;
         GainOut = 0.9;

         UseDefaultOption = true;

         Options = new List<EchoOption>();
         Options.Add(new EchoOption());
      }

      public EchoSetting(int sampleID) : this()
      {
         switch (sampleID)
         {
            case 1:
               GainIn = 0.8;
               GainOut = 0.88;
               Options[0].Delay = 6;
               Options[0].Decay = 0.4;
               break;
            case 2:
               GainIn = 0.8;
               GainOut = 0.88;
               Options[0].Delay = 60;
               Options[0].Decay = 0.4;
               break;
            case 3:
               GainIn = 0.8;
               GainOut = 0.9;
               Options[0].Delay = 1000;
               Options[0].Decay = 0.3;
               break;
         } 
      }

      public override string ToString()
      {
         StringBuilder settingString = new StringBuilder();
         settingString.AppendFormat("echo {0:0.00} {1:0.00} ", GainIn, GainOut);

         if (UseDefaultOption)
            settingString.AppendFormat("{0} ", Options[0].ToString());
         else
            Options.ForEach((o) => settingString.AppendFormat("{0} ", o.ToString()));

         return settingString.ToString();
      }

      public object Clone()
      {
         EchoSetting clone = new EchoSetting();
         clone.GainIn = this.GainIn;
         clone.GainOut = this.GainOut;
         clone.UseDefaultOption = this.UseDefaultOption;
         clone.Options = (from o in this.Options select new EchoOption() { Decay =o.Decay, Delay = o .Delay }).ToList();
         return clone;
      }
   }

   [DataContract]
   public class EchoOption
   {
      [DataMember]
      public double Delay { get; set; }

      [DataMember]
      public double Decay { get; set; }

      public EchoOption()
      {
         Delay = 500;
         Decay = 0.35;
      }

      public override string ToString()
      {
         return string.Format("{0:0.00} {1:0.00} ", Delay, Decay);
      }
   }

   [DataContract]
   public class ChorusSetting
#if !SILVERLIGHT
      : ICloneable
#endif
   {
      [DataMember]
      public double GainIn { get; set; }

      [DataMember]
      public double GainOut { get; set; }

      [DataMember]
      public bool UseDefaultOption { get; set; }

      [DataMember]
      public List<ChorusOption> Options { get; set; }

      public ChorusSetting()
      {
         GainIn = 0.7;
         GainOut = 0.9;
         UseDefaultOption = true;
         Options = new List<ChorusOption>();
      }

      public ChorusSetting(int numDelays)
      {
         UseDefaultOption = false;
         Options = new List<ChorusOption>();
         switch (numDelays)
         {
            case 1:
               GainIn = 0.7;
               Options.Add(new ChorusOption(1, 1));
               break;
            case 2:
               GainIn = 0.6;
               Options.Add(new ChorusOption(1, 2));
               Options.Add(new ChorusOption(2, 2));
               break;
            case 3:
               GainIn = 0.5;
               Options.Add(new ChorusOption(1, 3));
               Options.Add(new ChorusOption(2, 3));
               Options.Add(new ChorusOption(3, 3));
               break;
         }
         GainOut = 0.9;
      }

      public override string ToString()
      {
         StringBuilder settingString = new StringBuilder();
         settingString.AppendFormat("chorus {0:0.00} {1:0.00} ", GainIn, GainOut);
         if (!UseDefaultOption)
            Options.ForEach((o) => settingString.AppendFormat("{0} ", o.ToString()));

         return settingString.ToString();
      }

      public object Clone()
      {
         ChorusSetting clone = new ChorusSetting();
         clone.GainIn = this.GainIn;
         clone.GainOut = this.GainOut;
         clone.UseDefaultOption = this.UseDefaultOption;
         clone.Options = (from o in this.Options select new ChorusOption() { Depth = o.Depth, Modulation = o.Modulation, Speed = o.Speed,  Decay = o.Decay, Delay = o.Delay }).ToList();
         return clone;
      }
   }

   public enum Modulation { Sinusoidal, Triangular }

   [DataContract]
   public class ChorusOption
   {
      [DataMember]
      public double Delay { get; set; }

      [DataMember]
      public double Decay { get; set; }

      [DataMember]
      public double Speed { get; set; }

      [DataMember]
      public double Depth { get; set; }

      [DataMember]
      public Modulation Modulation { get; set; }

      public ChorusOption()
         : this(1, 1)
      {
      }

      public ChorusOption(int index, int total)
      {
         if (index > total)
            throw new Exception("Total number of chorus settings is less than index");

         switch (total)
         {
            case 1:
               Delay = 55;
               Decay = 0.4;
               Speed = 0.25;
               Depth = 2;
               Modulation = Modulation.Triangular;
               break;
            case 2:
               switch (index)
               {
                  case 1:
                     Delay = 50;
                     Decay = 0.4;
                     Speed = 0.25;
                     Depth = 2;
                     Modulation = Modulation.Triangular;
                     break;
                  case 2:
                     Delay = 60;
                     Decay = 0.32;
                     Speed = 0.4;
                     Depth = 1.3;
                     Modulation = Modulation.Sinusoidal;
                     break;
               }
               break;
            case 3:
               switch (index)
               {
                  case 1:
                     Delay = 50;
                     Decay = 0.4;
                     Speed = 0.25;
                     Depth = 2;
                     Modulation = Modulation.Triangular;
                     break;
                  case 2:
                     Delay = 60;
                     Decay = 0.32;
                     Speed = 0.4;
                     Depth = 2.3;
                     Modulation = Modulation.Triangular;
                     break;
                  case 3:
                     Delay = 40;
                     Decay = 0.3;
                     Speed = 0.3;
                     Depth = 1.3;
                     Modulation = Modulation.Sinusoidal;
                     break;
               }
               break;
         }
      }

      public override string ToString()
      {
         return string.Format("{0:0.00} {1:0.00} {2:0.00} {3:0.00} {4}", Delay, Decay, Speed, Depth, Modulation == Modulation.Sinusoidal ? "-s" : "-t");
      }
   }
}
