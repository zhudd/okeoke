using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ComponentModel;
using System.Threading;

namespace OkeOke.ZMPlayer.Utilities
{
   class VolumeFader : BackgroundWorker
   {
      /// <summary>
      /// Target volume
      /// </summary>
      public double TargetVolume 
      {
         get { return _targetVolume; }
         set
         {
            if (this.IsBusy)
               this.CancelAsync();

            if (!this.IsBusy)
            {
               _targetVolume = value;
                
               try
               {
                  this.RunWorkerAsync();
               }
               catch { }
            }
            else
            {
               Thread t = new Thread(() =>
                  {
                     int count = 0;
                     while (this.IsBusy & count < 150)
                     {
                        Thread.Sleep(20);
                        count++;
                     }
                     _targetVolume = value;
                     if (!this.IsBusy)
                     {
                        try
                        {
                           this.RunWorkerAsync();
                        }
                        catch { }
                     }
                  });

               t.Start();
            }
         }
      }
      private double _targetVolume;

      /// <summary>
      /// Time in ms used to fade in/out
      /// </summary>
      public double Duration { get; set; }

      private ConsoleMPlayer _mPlayer;

      private VolumeFader()
      { }

      public VolumeFader(ConsoleMPlayer mPlayer)
      {
         this.WorkerSupportsCancellation = true;

         TargetVolume = 0;
         Duration = 2000;
         _mPlayer = mPlayer;
      }

      protected override void OnDoWork(DoWorkEventArgs e)
      {
         int count = 0;
         int maxCount = Convert.ToInt32( Duration / 100);
         double volume = 0;
         double delta = (TargetVolume - volume) / maxCount;
         while (count < maxCount)
         {
            if (this.CancellationPending)
               break;
            count++;
            volume += delta;
            _mPlayer.SetVolume(volume);

            if (volume >= TargetVolume)
               break;

            Thread.Sleep(100);
         }         
      }
   }
}
