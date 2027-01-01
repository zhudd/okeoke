using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using OkeOke.ZMPlayer;

namespace OkeOke.Net
{
   class StreamPlayServiceAccessor
   {
      string _endPoint;
      NetTcpBinding _binding;

      IStreamPlayService _service;
      public StreamPlayServiceAccessor(IStreamPlayService service = null)
      {
         _endPoint = StaticAccessor.StreamPlayEndPoint;

         if (service == null)
         {
            _binding = new NetTcpBinding();
            _binding.MaxBufferSize = 65536;
            _binding.MaxBufferPoolSize = 524288;
            _binding.MaxReceivedMessageSize = 67108864;
            _binding.TransferMode = TransferMode.StreamedRequest;
            _binding.ReaderQuotas.MaxBytesPerRead = 4096;
            _binding.ReaderQuotas.MaxArrayLength = 65536;
            _binding.Security.Mode = SecurityMode.None;

            ProxyCache.Current.Clear();
            ProxyCache.Current.Register<IStreamPlayService>(_endPoint,
               () => { return new StreamPlayClient(_binding, new EndpointAddress(_endPoint)); });
            _service = ProxyCache.Current.Resolve<IStreamPlayService>(_endPoint);
         }
         else
         {
            _service = service;
         }
      }

      public IStreamPlayService GetService()
      {
         if (_service == null ||
            !string.Equals(_endPoint, StaticAccessor.StreamPlayEndPoint))
         {
            //rebuild service
            _endPoint = StaticAccessor.StreamPlayEndPoint;

            ProxyCache.Current.Clear();
            ProxyCache.Current.Register<IStreamPlayService>(_endPoint,
               () => { return new StreamPlayClient(_binding, new EndpointAddress(_endPoint)); });

            _service = ProxyCache.Current.Resolve<IStreamPlayService>(_endPoint);
         }
         return _service;
      }
   }
}
