using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Controls;
using System.Windows;
using System.Xml;
using OkeOke.Common;
using OkeOke.Common.Data;
using System.Windows.Media;



namespace OkeOke.Net.Controls
{
   public class ListViewDragDropDataProvider : IDataDropObjectProvider
   {
      private ListView _ListView;
      public ListViewDragDropDataProvider(ListView list)
      {
         this._ListView = list;

      }
      public DragDropProviderActions SupportedActions
      {
         get
         {
            return DragDropProviderActions.Data | DragDropProviderActions.Visual | DragDropProviderActions.Unparent | DragDropProviderActions.MultiFormatData;
         }
      }

      #region IDataDropObjectProvider Members

      public void AppendData(ref IDataObject data, System.Windows.Input.MouseEventArgs e)
      {
         object o = this._ListView.SelectedItem;
         if(o is KTV)
         {
            List<KTV> ktvs = new List<KTV>();
            foreach (KTV k in _ListView.SelectedItems)
            {
               ktvs.Add(k);
            }
            data.SetData(typeof(List<KTV>), ktvs);
         }
         else if (o is MediaClip)
         {
            List<MediaClip> MediaClips = new List<MediaClip>();
            foreach (MediaClip k in _ListView.SelectedItems)
            {
               MediaClips.Add(k);
            }
            data.SetData(typeof(List<MediaClip>), MediaClips);
         }
         else if (o is MyPerformance)
         {
            List<MyPerformance> MyPerformances = new List<MyPerformance>();
            foreach (MyPerformance k in _ListView.SelectedItems)
            {
               MyPerformances.Add(k);
            }
            data.SetData(typeof(List<MyPerformance>), MyPerformances);
         }
         else if (o is PlayItem)
         {
            List<PlayItem> items = new List<PlayItem>();
            foreach (PlayItem k in _ListView.SelectedItems)
            {
               items.Add(k);
            }
            data.SetData(typeof(List<PlayItem>), items);
         }

         //System.Diagnostics.Debug.Assert(data.GetDataPresent(o.GetType().ToString()) == false);
         //data.SetData(o.GetType().ToString(), o);

         if (o is KTV)
         {
            data.SetData(typeof(string), string.Format("{0}", (o as KTV).Path));
         }
         else if (o is MediaClip)
         {
            data.SetData(typeof(string), string.Format("{0}", (o as MediaClip).Path));
         }
         else if (o is MyPerformance)
         {
            if (!string.IsNullOrEmpty((o as MyPerformance).VideoPath))
               data.SetData(typeof(string), (o as MyPerformance).VideoPath);
            else
               data.SetData(typeof(string), string.Format("{0}", (o as MyPerformance).Path));
         }
      }

      public object GetData()
      {
         object o = this._ListView.SelectedItem;
         return o;
      }

      public System.Windows.UIElement GetVisual(System.Windows.Input.MouseEventArgs e)
      {
         DragCollectionControl control = null;
         if (_ListView.SelectedItem is KTV)
         {
            List<KTV> ktvs = new List<KTV>();
            foreach (KTV ktv in _ListView.SelectedItems)
               ktvs.Add(ktv);
            control = new DragCollectionControl(ktvs);
         }
         else if (_ListView.SelectedItem is MediaClip)
         {
            List<MediaClip> mediaClips = new List<MediaClip>();
            foreach (MediaClip m in _ListView.SelectedItems)
               mediaClips.Add(m);
            control = new DragCollectionControl(mediaClips);
         }
         else if (_ListView.SelectedItem is MyPerformance)
         {
            List<MyPerformance> myPerformance = new List<MyPerformance>();
            foreach (MyPerformance m in _ListView.SelectedItems)
               myPerformance.Add(m);
            control = new DragCollectionControl(myPerformance);
         }
         else if (_ListView.SelectedItem is PlayItem)
         {
            List<PlayItem> playItems = new List<PlayItem>();
            foreach (PlayItem m in _ListView.SelectedItems)
               playItems.Add(m);
            control = new DragCollectionControl(playItems);
         }
         else
            control = new DragCollectionControl();

         return control;

         //return _ListView.ItemContainerGenerator.ContainerFromItem(_ListView.SelectedItem) as UIElement;
      }

      public void GiveFeedback(System.Windows.GiveFeedbackEventArgs args)
      {
         throw new NotImplementedException("Forgot to check the Supported actions??");
      }

      public void ContinueDrag(System.Windows.QueryContinueDragEventArgs args)
      {
         throw new NotImplementedException("Forgot to check the Supported actions??");
      }
      public bool UnParent()
      {
         // We are passing data, nothing to unparent 
         throw new NotImplementedException("We are passing data, nothing to unparent... what up ");
      }

      #endregion
   }
}
