using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.ComponentModel;
using OkeOke.Common.Data;
using OkeOke.Common;
using System.IO;

namespace OkeOke.Net.Controls
{
   /// <summary>
   /// Interaction logic for WorkerWindow.xaml
   /// </summary>
   public partial class MEncoderWorkerWindow : Window
   {
      public bool Success { get; private set; }
      public String Error { get; private set; }

      private BackgroundWorker _worker = new BackgroundWorker();

      private string _audioFileName;
      private string _videoFileName;
      private string _outputFileName;

      public MEncoderWorkerWindow(string videoFileName, string audioFileName, string outputFileName, string description)
      {
         InitializeComponent();

         _worker.WorkerSupportsCancellation = true;
         _worker.DoWork += new DoWorkEventHandler(_worker_DoWork);
         _worker.RunWorkerCompleted += new RunWorkerCompletedEventHandler(_worker_RunWorkerCompleted);

         this.ContentRendered += new EventHandler(WorkerWindow_ContentRendered);

         _audioFileName = audioFileName;
         _videoFileName = videoFileName;
         _outputFileName = outputFileName;

         txtDescription.Text = description;
      }

      void _worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
      {
         this.Close();
      }

      void WorkerWindow_ContentRendered(object sender, EventArgs e)
      {
         _worker.RunWorkerAsync();
      }

      void _worker_DoWork(object sender, DoWorkEventArgs e)
      {
         string error;
         Success = OkeOke.ZMPlayer.MKVHelper.MergeFiles(_videoFileName, _audioFileName, _outputFileName, out error);
         Error = error;
      }

      private void btnCancel_Click(object sender, RoutedEventArgs e)
      {
         if (_worker.IsBusy)
            _worker.CancelAsync();
         this.Close();
      }
   }
}
