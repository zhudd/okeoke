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
   public partial class WorkerWindow : Window
   {
      public string MixedFileName { get; set; }

      private BackgroundWorker _worker = new BackgroundWorker();

      private bool _saveOrgAudio = false;
      private bool _saveAccAudio = false;
      private bool _mixAudio = false;

      private KTV _ktv;
      private string _myPerform;
      private string _accAudioFile;
      
      private MixerSetting _mixerSetting;
      private string _saveFileName;

      private double _startTime;
      private double _duration;
      private bool _mixWithAccAudio;

      private WorkerWindow()
      {
         InitializeComponent();

         _worker.WorkerSupportsCancellation = true;
         _worker.DoWork += new DoWorkEventHandler(_worker_DoWork);
         _worker.RunWorkerCompleted += new RunWorkerCompletedEventHandler(_worker_RunWorkerCompleted);

         this.ContentRendered += new EventHandler(WorkerWindow_ContentRendered);
      }

      void _worker_RunWorkerCompleted(object sender, RunWorkerCompletedEventArgs e)
      {
         this.Close();
      }

      public WorkerWindow(KTV ktv, string description, string saveFileName, bool saveOrgAudio)
         : this()
      {
         _ktv = ktv;
         _saveFileName = saveFileName;
         _saveOrgAudio = saveOrgAudio;
         _saveAccAudio = !saveOrgAudio;
         txtDescription.Text = description;
      }

      public WorkerWindow(string accAudioFile, string myPerform, MixerSetting mixerSetting, string description, string saveFileName, 
         double startTime, double duration, bool mixWithAccAudio)
         : this()
      {
         _mixAudio = true;
         txtDescription.Text = description;

         _saveFileName = saveFileName;

         _mixerSetting = mixerSetting;

         _myPerform = myPerform;
         _accAudioFile = accAudioFile;

         _startTime = startTime;
         _duration = duration;
         _mixWithAccAudio = mixWithAccAudio;
      }

      void WorkerWindow_ContentRendered(object sender, EventArgs e)
      {
         _worker.RunWorkerAsync();
      }

      void _worker_DoWork(object sender, DoWorkEventArgs e)
      {
         if (_saveOrgAudio)
            SaveOrgAudio();
         else if (_saveAccAudio)
            SaveAccAudio();
         else if (_mixAudio)
            MixAudio();
      }

      private void btnCancel_Click(object sender, RoutedEventArgs e)
      {
         if(_worker.IsBusy)
            _worker.CancelAsync();
         this.Close();
      }

      private void SaveOrgAudio()
      {
         string error;
         OkeOke.ZMPlayer.AudioSaver.SaveAudio(System.IO.Path.GetFullPath(_ktv.Path), _ktv.AidOrg == null ? 0 : _ktv.AidOrg.Value, _saveFileName, 
            StaticAccessor.Configuration.TempFolderFullPath, out error);
      }

      private void SaveAccAudio()
      {
         string error;
         OkeOke.ZMPlayer.AudioSaver.SaveAudio(System.IO.Path.GetFullPath(_ktv.Path), _ktv.AidOrg == null ? 0 : _ktv.AidAcc.Value, _saveFileName, 
            StaticAccessor.Configuration.TempFolderFullPath, out error);
      }

      public void MixAudio()
      {
         bool success = false;
         string temp2Path = null;
         string temp1Path = null;
         string tempAccFilePath = null;
         try
         {
            //_accAudioFile, _myPerform, _saveFileName, _mixerSetting,
            string cmdArgs = null;
            string error;
            bool applyTrim = (_duration > 0 && _startTime >= 0);

            string tempAccFile = System.IO.Path.GetRandomFileName() + ".wav";
            tempAccFilePath = System.IO.Path.Combine(StaticAccessor.Configuration.TempFolderFullPath, tempAccFile);

            string temp1Name = System.IO.Path.GetRandomFileName() + ".wav";
            temp1Path = System.IO.Path.Combine(StaticAccessor.Configuration.TempFolderFullPath, temp1Name);

            if (_mixerSetting.EnableNoiseReduce)
            {
               //apply effect to myPerform
               this.Dispatcher.BeginInvoke(new Action(() =>
               {
                  lblStepInfo.Content = Properties.Resources.N_GettingNoiseProfile;
               }));

               string profilePath = System.IO.Path.Combine(StaticAccessor.Configuration.TempFolderFullPath,  "speech.noise-profile");
               if (System.IO.File.Exists(profilePath))
                  System.IO.File.Delete(profilePath);

               //sox speech.wav -n trim 0 1.5 noiseprof speech.noise-profile
               cmdArgs = string.Format(" \"{0}\" -n trim {1:0.00} {2:0.00} noiseprof speech.noise-profile", _myPerform, _mixerSetting.NoiseStartTime, _mixerSetting.NoiseDuration);
                
               success = OkeOke.ZMPlayer.SoXHelper.SoXCommand(cmdArgs, StaticAccessor.Configuration.TempFolderFullPath, out error);

               if (!success)
               {
                  throw new Exception(error);
               }
            }

            //apply effect to myPerform
            this.Dispatcher.BeginInvoke(new Action(() =>
            {
               lblStepInfo.Content = Properties.Resources.N_ApplyEffectsToRecording;
            }));
            if (applyTrim)
            {
               cmdArgs = string.Format(" -G -r 44100 \"{0}\" \"{1}\" {2} trim {3:0.00} {4:0.00}", _myPerform, temp1Path, BuildEffectArgs(), _startTime, _duration);
            }
            else
            {
               cmdArgs = string.Format(" -G -r 44100 \"{0}\" \"{1}\" {2}", _myPerform, temp1Path, BuildEffectArgs());
            }
            success = OkeOke.ZMPlayer.SoXHelper.SoXCommand(cmdArgs, StaticAccessor.Configuration.TempFolderFullPath, out error);

            if (!File.Exists(temp1Path))
            {
               success = false;
               //error = 
            }
            else 
            {
               FileInfo info = new FileInfo(temp1Path);
               if (info.Length < 2048)
               {
                  //retry without -G
                  cmdArgs = cmdArgs.Replace(" -G ", string.Empty);
                  success = OkeOke.ZMPlayer.SoXHelper.SoXCommand(cmdArgs, StaticAccessor.Configuration.TempFolderFullPath, out error);
                  if (!File.Exists(temp1Path))
                  {
                     success = false;
                     //error = 
                  }
               }
            }

            if (!success)
            {
               throw new Exception(error);
            }

            if (!_mixWithAccAudio)
            {
               System.IO.File.Move(temp1Path, _saveFileName);
            }
            else
            {
               if (applyTrim)
               {
                  this.Dispatcher.BeginInvoke(new Action(() =>
                  {
                     lblStepInfo.Content = Properties.Resources.N_TrimAccompanyAudio;
                  }));

                  //

                  cmdArgs = string.Format(" -G  -r 44100 \"{0}\" \"{1}\" {2} trim {3:0.00} {4:0.00}", _accAudioFile,
                    System.IO.Path.Combine(StaticAccessor.Configuration.TempFolderFullPath, tempAccFile),
                    string.Empty, _startTime, _duration);

                  success = OkeOke.ZMPlayer.SoXHelper.SoXCommand(cmdArgs, StaticAccessor.Configuration.TempFolderFullPath, out error);

                  if (!success)
                  {
                     throw new Exception(error);
                  }
               }


               this.Dispatcher.BeginInvoke(new Action(() =>
               {
                  lblStepInfo.Content = Properties.Resources.N_MixingFiles;
               }));

               //mix tempfile with acc audio
               string temp2Name = System.IO.Path.GetRandomFileName() + System.IO.Path.GetExtension(_saveFileName);
               temp2Path = System.IO.Path.Combine(StaticAccessor.Configuration.TempFolderFullPath, temp2Name);
               cmdArgs = string.Format(" -m -v {0:0.00} \"{1}\" -v {2:0.00} \"{3}\" \"{4}\"",
                  _mixerSetting.AccVolumeAdjust,
                  applyTrim ? tempAccFilePath : _accAudioFile,
                  _mixerSetting.MyPerfVolumeAdjust,
                  temp1Path,
                  temp2Path);
               success = OkeOke.ZMPlayer.SoXHelper.SoXCommand(cmdArgs, StaticAccessor.Configuration.TempFolderFullPath, out error);

               if (!success)
               {
                  throw new Exception(error);
               }
               else
               {
                  try
                  {
                     if (System.IO.File.Exists(_saveFileName))
                        System.IO.File.Delete(_saveFileName);

                     System.IO.File.Move(temp2Path, _saveFileName);
                  }
                  catch (Exception ex)
                  {
                     MessageBox.Show(string.Format(Properties.Resources.P_FailedToMoveMixedFile, ex.Message), Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);                        
                     success = false;
                  }
               }
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            //MessageBox.Show(ex.Message);
            success = false;
         }
         finally 
         {
            try { if(System.IO.File.Exists(temp1Path)) System.IO.File.Delete(temp1Path); }
            catch { }

            try { if (System.IO.File.Exists(temp2Path)) System.IO.File.Delete(temp2Path); }
            catch { }

            try { if (System.IO.File.Exists(tempAccFilePath)) System.IO.File.Delete(tempAccFilePath); }
            catch { }
         }
      }

      private string BuildEffectArgs()
      {
         StringBuilder cmd = new StringBuilder();
         
         if (_mixerSetting.EnableAllPassFilter)
         {
            cmd.AppendFormat(" allpass {0:0.00}k {1:0.00}k  ", _mixerSetting.AllPassFilterStartFreq + (_mixerSetting.AllPassFilterEndFreq - _mixerSetting.AllPassFilterStartFreq) / 2,
              _mixerSetting.AllPassFilterEndFreq - _mixerSetting.AllPassFilterStartFreq);
         }

         if (_mixerSetting.EnableContrast)
         {
            cmd.AppendFormat(" contrast {0} ", _mixerSetting.ContrastEnhancementAmount);
         }

         if (_mixerSetting.Pitch != 0)
         {
            cmd.AppendFormat("pitch {0:00} ", _mixerSetting.Pitch);
         }

         if (_mixerSetting.Bass != 0)
         {
            cmd.AppendFormat("bass {0:00} ", _mixerSetting.Bass);
         }

         if (_mixerSetting.Treble != 0)
         {
            cmd.AppendFormat("treble {0:00} ", _mixerSetting.Treble);
         }

         if (_mixerSetting.EnableChorus)
         {
            cmd.AppendFormat("{0} ", _mixerSetting.ChorusSetting);
         }

         if (_mixerSetting.EnableEcho)
         {
            cmd.AppendFormat("{0}  ", _mixerSetting.EchoSetting);
         }

         if (_mixerSetting.EnableNoiseReduce)
         {
            cmd.AppendFormat(" noisered speech.noise-profile {0:0.00}  ", _mixerSetting.NoiseReductionAmount);
         }

         cmd.Append("norm ");

         return cmd.ToString().Trim();
      }
   }
}
