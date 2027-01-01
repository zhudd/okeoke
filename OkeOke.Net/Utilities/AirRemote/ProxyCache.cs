using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ServiceModel;
using System.ServiceModel.Channels;

namespace OkeOke.Net
{
   public class ProxyCache : IDisposable
   {
      class ProxyBag
      {
         public ICommunicationObject Proxy { get; set; }
         public Delegate Factory { get; set; }
      }
      Dictionary<string, ProxyBag> _pool = new Dictionary<string, ProxyBag>();
      readonly object _syncObj = new object();
      static ProxyCache _currentInstance = new ProxyCache();
      /// <summary>
      /// Gets the current proxy cache. Creates a singleton proxycache.
      /// </summary>
      /// <value>The current.</value>
      public static ProxyCache Current
      {
         get
         {
            return _currentInstance;
         }
      }

      /// <summary>
      /// Clears then container.
      /// </summary>
      public void Clear()
      {
         lock (_syncObj)
         {
            foreach (var bag in _pool.Values)
            {
               if (bag.Proxy == null)
                  continue;
               var proxy = bag.Proxy;
               if (proxy.State == CommunicationState.Opened)
               {
                  try
                  {
                     proxy.Close();
                  }
                  catch
                  {
                     proxy.Abort();
                  }
               }
               try
               {
                  ((IDisposable)proxy).Dispose();
               }
               catch { }
            }
            _pool.Clear();
         }
      }
      /// <summary>
      /// Registers the proxy based on the endpoint address.
      /// </summary>
      /// <typeparam name="TProxy">The type of the proxy.</typeparam>
      /// <param name="serviceUrl">The service URL.</param>
      /// <param name="serviceFactory">The service factory.</param>
      /// <param name="validateProxyType">if set to <c>true</c> validate proxy type.</param>
      /// <remarks>Proxy must implement ICommunicationObject</remarks>
      public void Register<TProxy>(string serviceUrl, Func<TProxy> serviceFactory, bool validateProxyType = false) //where TProxy : ICommunicationObject
      {
         ProxyBag bag = new ProxyBag() { Factory = serviceFactory, Proxy = null };
         if (validateProxyType)
         {
            Type returnType = serviceFactory.Method.ReturnType;
            Type type = typeof(ICommunicationObject);
            if (!type.IsAssignableFrom(returnType))
               throw new InvalidCastException(string.Format("Invalid type requested. Proxy with uri {0} does not implement type System.ServiceModel.ICommunicationObject", serviceUrl));
         }
         lock (_syncObj)
         {
            ProxyBag found;
            if (!_pool.TryGetValue(serviceUrl, out found))
            {
               _pool.Add(serviceUrl, bag);
            }
         }
         //Resolve<TProxy>(serviceUrl);
      }
      /// <summary>
      /// Releases a proxy from the cache.
      /// </summary>
      /// <typeparam name="TProxy">The type of the proxy.</typeparam>
      /// <param name="serviceUrl">The service URL.</param>
      public void Release<TProxy>(string serviceUrl) //where TProxy : ICommunicationObject
      {
         lock (_syncObj)
         {
            ProxyBag bag;
            if (_pool.TryGetValue(serviceUrl, out bag))
            {
               ICommunicationObject comObj = bag.Proxy;
               if (comObj != null)
               {
                  if (comObj.State == CommunicationState.Opened)
                  {
                     try
                     {
                        comObj.Close();
                     }
                     catch
                     {
                        comObj.Abort();
                     }
                  }
               }
               bag.Factory = null;
               _pool.Remove(serviceUrl);
            }
         }
      }
      TProxy CreateInstance<TProxy>(string serviceUrl, ProxyBag bag) //where TProxy : ICommunicationObject
      {
         TProxy proxy;
         var newProxy = bag.Factory.DynamicInvoke();
         if (newProxy is TProxy)
         {
            proxy = (TProxy)newProxy;
            bag.Proxy = proxy as ICommunicationObject;
            if (bag.Proxy == null)
            {
               throw new InvalidCastException(string.Format("Invalid type requested. Proxy with uri {0} does not implement type System.ServiceModel.ICommunicationObject", serviceUrl));
            }
            if (bag.Proxy.State == CommunicationState.Created)
            {
               bag.Proxy.Open(TimeSpan.FromSeconds(10));
            }
            return proxy;
         }
         else
         {
            throw new InvalidCastException(string.Format("Invalid type requested. Proxy with config name {0} is of type {1}",
            serviceUrl, newProxy.ToString()));
         }
      }
      /// <summary>
      /// Resolves the proxy based on the specified endpoin configuration name.
      /// <remarks>Proxy must implement ICommunicationObject</remarks>
      /// </summary>
      /// <typeparam name="TProxy">The type of the proxy.</typeparam>
      /// <param name="machineName">Name of the machine.</param>
      /// <returns></returns>
      public TProxy Resolve<TProxy>(string serviceUrl) //where TProxy :  ICommunicationObject
      {
         // TProxy proxy = default(TProxy);
         lock (_syncObj)
         {
            //ICommunicationObject comObj = null;
            ProxyBag bag;
            if (_pool.TryGetValue(serviceUrl, out bag))
            {
               if (bag.Proxy == null)
               {
                  var proxy = CreateInstance<TProxy>(serviceUrl, bag);
                  return proxy;
               }
               else
               {
                  TProxy proxy;
                  if (bag.Proxy is TProxy)
                  {
                     proxy = (TProxy)bag.Proxy;
                     if ((bag.Proxy.State == CommunicationState.Faulted) || (bag.Proxy.State == CommunicationState.Closed)
                         || (bag.Proxy.State == CommunicationState.Closing))
                     {
                        try
                        {
#if DEBUG
                           LocalLog.WriteMessage("Found closed proxy");
#endif
                           ((IDisposable)proxy).Dispose();
                        }
                        catch (Exception ex)
                        {
                           LocalLog.WriteMessage(new Exception("Failed while trying to dispose proxy in resolve method of proxycache", ex));
                        }
                        proxy = CreateInstance<TProxy>(serviceUrl, bag);
                     }
                  }
                  else
                     throw new InvalidCastException(string.Format("Invalid type requested. Proxy with config name {0} is of type {1}", serviceUrl, bag.Proxy.ToString()));
                  return proxy;
               }
            }
         }
         throw new Exception("could not resolve proxy, make sure it was registered before");
      }
#if DEBUG
      public string GetCacheStatus()
      {
         int count = 0;
         lock (_syncObj)
         {
            count = _pool.Count;
         }
         return string.Format("we currently have {0} proxies cached", count);
      }
#endif
      #region IDisposable Members
      /// <summary>
      /// Releases unmanaged resources and performs other cleanup operations before the
      /// <see cref="ProxyCacheContainer"/> is reclaimed by garbage collection.
      /// </summary>
      ~ProxyCache()
      {
         Dispose(false);
      }
      /// <summary>
      /// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
      /// </summary>
      public void Dispose()
      {
         Dispose(true);
      }
      private void Dispose(bool disposing)
      {
         Clear();
         GC.SuppressFinalize(this);
      }
      #endregion
   }
}
