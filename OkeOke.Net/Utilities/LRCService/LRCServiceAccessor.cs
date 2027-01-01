using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;

namespace OkeOke.Net
{
   class LRCServiceAccessor
   {
      const string _endPoint = "http://okeoke.net/app/lrcservice/Service.svc/lrcservice";

      BasicHttpBinding binding;

      ILRCService _service;
      public LRCServiceAccessor(ILRCService service = null)
      {
         if (service == null)
         {
            binding = new BasicHttpBinding();
            //binding.MaxBufferSize = 65536;
            //binding.MaxBufferPoolSize = 524288;
            //binding.MaxReceivedMessageSize = 67108864;
            //binding.TransferMode = TransferMode.StreamedRequest;
            //binding.ReaderQuotas.MaxBytesPerRead = 4096;
            //binding.ReaderQuotas.MaxArrayLength = 65536;
            //binding.Security.Mode = BasicHttpSecurityMode.None;

            ProxyCache.Current.Clear();
            ProxyCache.Current.Register<ILRCService>(_endPoint,
               () => { return new LRCServiceClient(binding, new EndpointAddress(_endPoint)); });
            _service = ProxyCache.Current.Resolve<ILRCService>(_endPoint);
         }
         else
         {
            _service = service;
         }
      }

      public ILRCService GetService()
      {
         if (_service == null)
         {
            ProxyCache.Current.Clear();
            ProxyCache.Current.Register<ILRCService>(_endPoint,
               () => { return new LRCServiceClient(binding, new EndpointAddress(_endPoint)); });
            _service = ProxyCache.Current.Resolve<ILRCService>(_endPoint);
         }
         
         return _service;
      }
   }
}
