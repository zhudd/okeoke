using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OkeOke.Common;
using System.IO;

namespace OkeOke.Net.Utilities
{
   class AudioMixer
   {
      static public void MixAudio(
         string _myPerform, 
         string _accAudioFile,
         MixerSetting _mixerSetting,
         string _saveFileName, 
         double _duration,
         double _startTime,
         bool _mixWithAccAudio, 
         out string errorMessage)
      {
         errorMessage = null;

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
               //TODO: post msg about getting noise profile

               string profilePath = System.IO.Path.Combine(StaticAccessor.Configuration.TempFolderFullPath, "speech.noise-profile");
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
            //TODO: N_ApplyEffectsToRecording

            if (applyTrim)
            {
               cmdArgs = string.Format(" -G -r 44100 \"{0}\" \"{1}\" {2} trim {3:0.00} {4:0.00}", 
                  _myPerform, temp1Path, BuildEffectArgs(_mixerSetting), _startTime, _duration);
            }
            else
            {
               cmdArgs = string.Format(" -G -r 44100 \"{0}\" \"{1}\" {2}",
                  _myPerform, temp1Path, BuildEffectArgs(_mixerSetting));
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
                  //TODO: N_TrimAccompanyAudio

                  cmdArgs = string.Format(" -G  -r 44100 \"{0}\" \"{1}\" {2} trim {3:0.00} {4:0.00}", _accAudioFile,
                    System.IO.Path.Combine(StaticAccessor.Configuration.TempFolderFullPath, tempAccFile),
                    string.Empty, _startTime, _duration);

                  success = OkeOke.ZMPlayer.SoXHelper.SoXCommand(cmdArgs, StaticAccessor.Configuration.TempFolderFullPath, out error);

                  if (!success)
                  {
                     throw new Exception(error);
                  }
               }


               //TODO: N_MixingFiles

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
                     errorMessage = string.Format(Properties.Resources.P_FailedToMoveMixedFile, ex.Message);
                     success = false;
                  }
               }
            }
         }
         catch (Exception ex)
         {
            LocalLog.WriteMessage(ex);
            errorMessage = string.Format(Properties.Resources.P_FailedToMoveMixedFile, ex.Message);
            success = false;
         }
         finally
         {
            try { if (System.IO.File.Exists(temp1Path)) System.IO.File.Delete(temp1Path); }
            catch { }

            try { if (System.IO.File.Exists(temp2Path)) System.IO.File.Delete(temp2Path); }
            catch { }

            try { if (System.IO.File.Exists(tempAccFilePath)) System.IO.File.Delete(tempAccFilePath); }
            catch { }
         }
      }

      static private string BuildEffectArgs(MixerSetting mixerSetting)
      {
         StringBuilder cmd = new StringBuilder();

         if (mixerSetting.EnableAllPassFilter)
         {
            cmd.AppendFormat(" allpass {0:0.00}k {1:0.00}k  ", mixerSetting.AllPassFilterStartFreq + (mixerSetting.AllPassFilterEndFreq - mixerSetting.AllPassFilterStartFreq) / 2,
              mixerSetting.AllPassFilterEndFreq - mixerSetting.AllPassFilterStartFreq);
         }

         if (mixerSetting.EnableContrast)
         {
            cmd.AppendFormat(" contrast {0} ", mixerSetting.ContrastEnhancementAmount);
         }

         if (mixerSetting.Pitch != 0)
         {
            cmd.AppendFormat("pitch {0:00} ", mixerSetting.Pitch);
         }

         if (mixerSetting.Bass != 0)
         {
            cmd.AppendFormat("bass {0:00} ", mixerSetting.Bass);
         }

         if (mixerSetting.Treble != 0)
         {
            cmd.AppendFormat("treble {0:00} ", mixerSetting.Treble);
         }

         if (mixerSetting.EnableChorus)
         {
            cmd.AppendFormat("{0} ", mixerSetting.ChorusSetting);
         }

         if (mixerSetting.EnableEcho)
         {
            cmd.AppendFormat("{0}  ", mixerSetting.EchoSetting);
         }

         if (mixerSetting.EnableNoiseReduce)
         {
            cmd.AppendFormat(" noisered speech.noise-profile {0:0.00}  ", mixerSetting.NoiseReductionAmount);
         }

         cmd.Append("norm ");

         return cmd.ToString().Trim();
      }
   }
}
