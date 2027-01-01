using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using System.ServiceModel.Description;
using System.Threading;
using System.Windows;
using System.ServiceModel.Channels;

namespace OkeOke.Net
{
   class SmartRemoteServiceHost : IDisposable
   {
      static Thread _workerThread;
      static EventWaitHandle _stopEvent = new EventWaitHandle(false, EventResetMode.ManualReset);

      static ServiceHost _host;

      static SmartRemoteService _service;

      public static string Code = "";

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
                  LocalLog.WriteMessage("Stop SmartRemoteServiceHost thread is timed out");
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
            string baseAddress = string.Format("http://{0}:{1}", 
               StaticAccessor.Configuration.SmartRemoteHost, StaticAccessor.Configuration.SmartRemotePort);
            _service = new SmartRemoteService();
            
            Type serviceType = typeof(ISmartRemoteService);
            _host = new ServiceHost(_service, new Uri[] { new Uri(baseAddress) });

            BasicHttpBinding binding = new BasicHttpBinding();
            binding.TransferMode = TransferMode.StreamedResponse;
            binding.Security.Mode = BasicHttpSecurityMode.None;

            //BinaryMessageEncodingBindingElement messageEncoding = new BinaryMessageEncodingBindingElement();
            //TcpTransportBindingElement tcpTransport = new TcpTransportBindingElement();
            //CustomBinding binding = new CustomBinding(messageEncoding, tcpTransport);
            
            // Create NetTcpBinding endpoint at net.tcp://localhost:{0}/SmartRemoteService/  
            //NetTcpBinding binding = new NetTcpBinding();
            //binding.MaxBufferSize = 65536;
            //binding.MaxBufferPoolSize = 524288;
            //binding.MaxReceivedMessageSize = 65536;
            //binding.TransferMode = TransferMode.Streamed;
            //binding.ReaderQuotas.MaxBytesPerRead = 65536;
            //binding.ReaderQuotas.MaxArrayLength = 65536;
            //binding.ReaderQuotas.MaxDepth = 32;
            //binding.ReaderQuotas.MaxStringContentLength = 8192;
            //binding.ReaderQuotas.MaxNameTableCharCount = 16384;
            //binding.PortSharingEnabled = false;
            //binding.Security.Mode = SecurityMode.None;

            //ref http://blogs.msdn.com/b/carlosfigueira/archive/2010/07/25/enabling-cross-domain-calls-for-sl-apps-on-self-hosted-tcp-services.aspx
            //ref http://blogs.msdn.com/b/carlosfigueira/archive/2008/03/07/enabling-cross-domain-calls-for-silverlight-apps-on-self-hosted-web-services.aspx

            //_host.AddServiceEndpoint(serviceType, binding, "SmartRemoteService");
            WebHttpBinding webBinding = new WebHttpBinding();
            webBinding.MaxBufferPoolSize = 2147483647;
            webBinding.MaxBufferSize = 2147483647;
            webBinding.MaxReceivedMessageSize = 2147483647;

            _host.AddServiceEndpoint(serviceType, new WebHttpBinding(), "SmartRemoteService").Behaviors.Add(new WebHttpBehavior());
                          
            _host.AddServiceEndpoint(typeof(IPolicyRetriever), new WebHttpBinding(), "").Behaviors.Add(new WebHttpBehavior());


            //BasicHttpBinding binding2 = new BasicHttpBinding();
            //_host.AddServiceEndpoint(typeof(IEventService), binding2, "EventService");

            ServiceMetadataBehavior smb = new ServiceMetadataBehavior();
            smb.HttpGetEnabled = true;
            _host.Description.Behaviors.Add(smb);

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
         if (!SmartRemoteServiceHost.Initialize(out errorMessage))
         {
            LocalLog.WriteMessage(string.Format(Properties.Resources.P_SmartRemoteServiceFailedToInit, errorMessage));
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
