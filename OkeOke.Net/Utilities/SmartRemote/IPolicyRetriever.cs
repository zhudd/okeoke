using System.ServiceModel;
using System.IO;
using System.ServiceModel.Web;

namespace OkeOke.Net
{
   [ServiceContract]
   public interface IPolicyRetriever
   {
      [OperationContract, WebGet(UriTemplate = "/clientaccesspolicy.xml")]
      Stream GetSilverlightPolicy();
      [OperationContract, WebGet(UriTemplate = "/crossdomain.xml")]
      Stream GetFlashPolicy();
   }
}