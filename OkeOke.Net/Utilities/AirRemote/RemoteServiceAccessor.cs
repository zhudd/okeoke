using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;

namespace OkeOke.Net
{
   class RemoteServiceAccessor
   {
      string _endPoint;
      NetTcpBinding binding;

      IAirRemoteService _service;
      public RemoteServiceAccessor(IAirRemoteService service = null)
      {
         _endPoint = StaticAccessor.AirRemoteEndPoint;

         if (service == null)
         {
            binding = new NetTcpBinding();
            binding.MaxBufferSize = 65536;
            binding.MaxBufferPoolSize = 524288;
            binding.MaxReceivedMessageSize = 67108864;
            binding.TransferMode = TransferMode.StreamedRequest;
            binding.ReaderQuotas.MaxBytesPerRead = 4096;
            binding.ReaderQuotas.MaxArrayLength = 65536;
            binding.Security.Mode = SecurityMode.None;

            ProxyCache.Current.Clear();
            ProxyCache.Current.Register<IAirRemoteService>(_endPoint,
               () => { return new AirRemoteClient(binding, new EndpointAddress(_endPoint)); });
            _service = ProxyCache.Current.Resolve<IAirRemoteService>(_endPoint);
         }
         else
         {
            _service = service;
         }
      }

      public IAirRemoteService GetService()
      {
         if (_service == null ||
            !string.Equals(_endPoint, StaticAccessor.AirRemoteEndPoint))
         {
            _endPoint = StaticAccessor.AirRemoteEndPoint;

            ProxyCache.Current.Clear();
            ProxyCache.Current.Register<IAirRemoteService>(_endPoint,
               () => { return new AirRemoteClient(binding, new EndpointAddress(_endPoint)); });
            _service = ProxyCache.Current.Resolve<IAirRemoteService>(_endPoint);
         }
         
         return _service;
      }
   }
}
