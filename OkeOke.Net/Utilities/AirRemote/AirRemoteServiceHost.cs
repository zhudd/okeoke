using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using System.ServiceModel.Description;
using System.Threading;
using System.Windows;

namespace OkeOke.Net
{
   class AirRemoteServiceHost : IDisposable
   {
      static Thread _workerThread;
      static EventWaitHandle _stopEvent = new EventWaitHandle(false, EventResetMode.ManualReset);

      static ServiceHost _host;

      static AirRemoteService _service;

      static public void Start()
      {
         _workerThread = new Thread(_start);
         _workerThread.Start();
      }

      static public void Stop()
      {
         try
         {
            _stopEvent.Set();
            if (_workerThread != null && _workerThread.ThreadState == ThreadState.Running)
            {
               bool success = _workerThread.Join(TimeSpan.FromSeconds(15));
               if (!success)
               {
                  LocalLog.WriteMessage("Stop AirRemoteServiceHost thread is timed out");
               }
            }
         }
         catch { }
      }

      static public bool Initialize(out string errorMessage)
      {
         _stopEvent.Reset();
         errorMessage = null;
         try
         {
            string address = string.Format("net.tcp://{0}:{1}/AirRemoteService", 
               StaticAccessor.Configuration.AirRemoteHost, StaticAccessor.Configuration.AirRemotePort);
            _service = new AirRemoteService();
            
            Type serviceType = typeof(IAirRemoteService);
            _host = new ServiceHost(_service, new Uri[] { new Uri(address) });

            // Create NetTcpBinding endpoint at http://localhost:{0}/AirRemoteService/  
            NetTcpBinding binding = new NetTcpBinding();
            binding.MaxBufferSize = 65536;
            binding.MaxBufferPoolSize = 524288;
            binding.MaxReceivedMessageSize = 65536;
            binding.TransferMode = TransferMode.Streamed;
            binding.ReaderQuotas.MaxBytesPerRead = 65536;
            binding.ReaderQuotas.MaxArrayLength = 65536;
            binding.ReaderQuotas.MaxDepth = 32;
            binding.ReaderQuotas.MaxStringContentLength = 8192;
            binding.ReaderQuotas.MaxNameTableCharCount = 16384;
            binding.PortSharingEnabled = false;
            binding.Security.Mode = SecurityMode.None;
       
            //  allowCookies="false" bypassProxyOnLocal="false" hostNameComparisonMode="StrongWildcard"
            //  maxBufferSize="65536" maxBufferPoolSize="524288" maxReceivedMessageSize="65536"
            //  messageEncoding="Text" textEncoding="utf-8" transferMode="Streamed"
            //  useDefaultWebProxy="true">
            //<readerQuotas maxDepth="32" maxStringContentLength="8192" maxArrayLength="16384"
            //    maxBytesPerRead="4096" maxNameTableCharCount="16384" />

            _host.AddServiceEndpoint(serviceType, binding, "");
            ServiceDebugBehavior debug = _host.Description.Behaviors.Find<ServiceDebugBehavior>();
            if (debug == null)
            {
               _host.Description.Behaviors.Add(new ServiceDebugBehavior() { IncludeExceptionDetailInFaults = true });
            }
            else
            {
               // make sure setting is turned ON 
               if (!debug.IncludeExceptionDetailInFaults)
               {
                  debug.IncludeExceptionDetailInFaults = true;
               }
            }

            _host.Open();
         }
         catch (Exception ex)
         {
            errorMessage = ex.Message;
            return false;            
         }

         if (_host != null && _host.State == CommunicationState.Opened)
         {
            return true;
         }
         else
         {
            errorMessage = "Host not ready...";
            return false;
         }
      }

      static void _start()
      {
         string errorMessage;
         if (!AirRemoteServiceHost.Initialize(out errorMessage))
         {
            MessageBox.Show(string.Format(Properties.Resources.P_AirRemoteServiceFailedToInit, errorMessage),
               Properties.Resources.N_Error, MessageBoxButton.OK, MessageBoxImage.Error);
         }
         else
         {
            _stopEvent.WaitOne();
            try
            {
               if (_host != null && _host.State == CommunicationState.Opened)
               {
                  _host.Close(TimeSpan.FromSeconds(10));
                  if (_host != null && _host.State == CommunicationState.Opened)
                  {
                     LocalLog.WriteMessage("Closing host is timed out");
                  }
               }
            }
            catch (Exception ex)
            {
               LocalLog.WriteMessage(ex);
            }
         }
      }

      #region IDisposable Members

      public void Dispose()
      {
         if (_host != null && _host.State == CommunicationState.Opened)
         {
            _host.Close();
         }
      }

      #endregion
   }
}
