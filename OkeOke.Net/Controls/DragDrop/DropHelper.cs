using System;
using System.Collections.Generic;
using System.Data.Linq;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using OkeOke.Common.Data;
using OkeOke.Common;

namespace OkeOke.Net.Controls
{
   public class DropHelper
   {
      UIElement _dropTarget = null;


      string[] _datatypes = { typeof(UIElement).ToString(), "Text" };

      public string[] AllowedDataTypes
      {
         get { return _datatypes; }
         set
         {
            _datatypes = value;
            for (int x = 0; x < _datatypes.Length; x++)
            {
               _datatypes[x] = _datatypes[x].ToLowerInvariant();
            }
         }
      }

      public DropHelper(UIElement wrapper)
      {
         System.Diagnostics.Debug.Assert(wrapper != null);
         _dropTarget = wrapper;

         _dropTarget.AllowDrop = true;
         _dropTarget.DragEnter += new DragEventHandler(_dropTarget_DragEnter);
         _dropTarget.DragOver += new DragEventHandler(DropTarget_DragOver);
         _dropTarget.Drop += new DragEventHandler(DropTarget_Drop);
         _dropTarget.DragLeave += new DragEventHandler(_dropTarget_DragLeave);

      }

      private bool Unparent(DragDataWrapper dw, UIElement uie)
      {
         bool success = false;

         if (dw != null)
         {
            if (dw.AllowChildrenRemove)
            {
               dw.Shim.UnParent();
            }

         }

         if (!success) // BRUTE FORCE 
         {
            if (uie is FrameworkElement)
            {
               FrameworkElement fe = uie as FrameworkElement;
               if (fe.Parent != null)
               {
                  if (fe.Parent is Panel)
                  {
                     try
                     {
                        ((Panel)(fe.Parent)).Children.Remove(uie);
                        success = true;
                     }

                     catch (System.Exception ex)
                     {
#if DEBUG
                        System.Diagnostics.Debug.Assert(false, ex.Message);
#endif
                        LocalLog.WriteMessage(ex);
                     }
                  }
               }
               else if (fe.Parent is ContentControl)
               {
                  ContentControl cc = fe.Parent as ContentControl;
                  cc.Content = null;
                  success = true;
               }
            }
         }
         return success;
      }


      void DropTarget_Drop(object sender, DragEventArgs e)
      {
         _dropTarget.MouseMove -= new MouseEventHandler(_dropTarget_MouseMove);

         IDataObject data = e.Data;
         System.Diagnostics.Debug.Assert(data != null);


         DragDataWrapper dw = null;
         bool isDataOperation = false;

         if (data.GetDataPresent(typeof(DragDataWrapper).ToString()))
         {
            dw = data.GetData(typeof(DragDataWrapper).ToString()) as DragDataWrapper;
            if ((dw.Shim.SupportedActions & DragDropProviderActions.Data) != 0)
            {
               isDataOperation = true;
            }
         }


         if (!isDataOperation)
         // Try a BRUTE FORCE APPROACH on UIElement just to show how it could be done
         // BUT NOT ENDORSING IT!!! 
         {
            if (data.GetDataPresent(typeof(UIElement).ToString()))
            {
               UIElement uie = (UIElement)data.GetData(typeof(UIElement).ToString());

               bool unparented = false;
               if (e.AllowedEffects == DragDropEffects.Move)
               {
                  unparented = this.Unparent(dw, uie);

               }
               if (unparented)
               {
                  if (_dropTarget is Panel)
                  {
                     Panel p = (Panel)_dropTarget;
                     if (data.GetDataPresent(typeof(UIElement).ToString()))
                     {
                        p.Children.Add(((UIElement)data.GetData(typeof(UIElement).ToString())));
                     }
                  }
                  else if (_dropTarget is ContentControl)
                  {
                     ((ContentControl)_dropTarget).Content = uie;
                  }
                  else if (_dropTarget is ItemsControl)
                  {
                     ItemsControl ic = _dropTarget as ItemsControl;
                     if (ic.ItemsSource != null)
                     {

                     }
                     else
                     {
                        ic.Items.Insert(0, uie);
                     }
                  }
               }
            }
            else if (data.GetDataPresent(DataFormats.Text))
            {
               string datastring = (string)data.GetData(DataFormats.Text);


               if (_dropTarget is Panel)
               {
                  TextBlock t = new TextBlock();
                  t.Text = datastring;
                  t.FontSize = 16;

                  Panel p = (Panel)_dropTarget;
                  t.MaxWidth = p.ActualWidth;
                  t.TextWrapping = TextWrapping.Wrap;
                  p.Children.Add(t);

               }
               else if (_dropTarget is ContentControl)
               {
                  ((ContentControl)_dropTarget).Content = datastring;
               }
            }
         }
         else
         {
            // You should know what to to with the data ... 
            // As an example here, I show how to handle the ListBox, which is most interesting .. 

            System.Diagnostics.Debug.Assert(dw != null);
            System.Diagnostics.Debug.Assert(dw.Shim != null);

            object rawdata = dw.Data;


            if (_dropTarget is ItemsControl)
            {
               ItemsControl ic = _dropTarget as ItemsControl;

               System.Collections.IList list = ic.ItemsSource as System.Collections.IList;

               if (list == null)
               {
                  list = ic.Items as System.Collections.IList;
               }

               if (list != null)
               {
                  // Here we do not check for Move | Copy ... because this is a DATA operation .. No parent relationshop at all ... 

                  if (e.Data.GetDataPresent(typeof(List<PlayItem>)))
                  {
                     List<PlayItem> items = e.Data.GetData(typeof(List<PlayItem>)) as List<PlayItem>;
                     int insertIndex = -1;
                     if (_highlightedItem != null)
                     {
                        insertIndex = (_dropTarget as ListView).Items.IndexOf(_highlightedItem.DataContext);
                     }
                     PlayItemsMovedEventArgs args = new PlayItemsMovedEventArgs(items, insertIndex);
                     if (StaticAccessor.KTVRoom != null)
                     {
                        StaticAccessor.KTVRoom.OnPlayItemsMoved(args);
                        (_dropTarget as ListView).SelectedItems.Clear();
                        if (items.Count > 1)
                        {
                           items.ForEach(item => (_dropTarget as ListView).SelectedItems.Add(items));
                        }
                        else if (items.Count == 1)
                        {
                           (_dropTarget as ListView).SelectedItem = items[0];
                        }
                     }
                  }
                  else
                  {
                     List<PlayItem> items = new List<PlayItem>();
                     if (e.Data.GetDataPresent(typeof(List<KTV>)))
                     {
                        List<KTV> ktvs = e.Data.GetData(typeof(List<KTV>)) as List<KTV>;
                        foreach (KTV k in ktvs)
                        {
                           PlayItem item = new PlayItem(StaticAccessor.OkeDBAccessor.CurrentOker, k);
                           items.Add(item);
                        }
                     }
                     else if (e.Data.GetDataPresent(typeof(List<MediaClip>)))
                     {
                        List<MediaClip> MediaClips = e.Data.GetData(typeof(List<MediaClip>)) as List<MediaClip>;
                        foreach (MediaClip k in MediaClips)
                        {
                           PlayItem item = new PlayItem(StaticAccessor.OkeDBAccessor.CurrentOker, k);
                           items.Add(item);
                        }
                     }
                     else if (e.Data.GetDataPresent(typeof(List<MyPerformance>)))
                     {
                        List<MyPerformance> MyPerformances = e.Data.GetData(typeof(List<MyPerformance>)) as List<MyPerformance>;
                        foreach (MyPerformance myPerform in MyPerformances)
                        {
                           KTV ktv;
                           if (StaticAccessor.MyPerformKTVMappingCache.ContainsKey(myPerform.KTVID))
                              ktv = StaticAccessor.MyPerformKTVMappingCache[myPerform.KTVID];
                           else
                           {
                              ktv = StaticAccessor.OkeDBAccessor.Database.KTV.First(k => k.ID == myPerform.KTVID);
                              StaticAccessor.MyPerformKTVMappingCache.Add(myPerform.KTVID, ktv);
                           }
                           PlayItem item = new PlayItem(StaticAccessor.OkeDBAccessor.CurrentOker, ktv, myPerform);
                           items.Add(item);
                        }
                     }

                     int insertIndex = -1;
                     if (_highlightedItem != null)
                     {
                        insertIndex = (_dropTarget as ListView).Items.IndexOf(_highlightedItem.DataContext);
                     }
                     PlayItemsAddedEventArgs args = new PlayItemsAddedEventArgs(items, insertIndex);
                     if (StaticAccessor.KTVRoom != null)
                        StaticAccessor.KTVRoom.OnPlayItemsAdded(args);

                     //update search history

                     Execute.OnUIThread(() =>
                     {
                        if (!string.IsNullOrEmpty(Search.Instance.FilterString.Trim()))
                        {
                           try
                           {
                              StaticAccessor.OkeDBAccessor.UpdateSearchHistory(Search.Instance.FilterString, (int)Search.Instance.SelectedSearchType.Key);
                           }
                           catch (Exception ex)
                           {
                              ExceptionHandler.HandleException(ex);
                           }
                        }
                     });
                  }
               }
               else
               {
                  e.Effects = DragDropEffects.None;
               }
            }
            else if (_dropTarget is ContentControl)
            {
               ContentControl c = _dropTarget as ContentControl;
               c.Content = rawdata;

            }


         }


         DeHighlight(sender, e);
      }

      private DragDropEffects _allowedEffects;

      public DragDropEffects AllowedEffects
      {
         get { return _allowedEffects; }
         set { _allowedEffects = value; }
      }


      void DropTarget_DragOver(object sender, DragEventArgs e)
      {
         string[] types = e.Data.GetFormats();
         bool match = false;

         if (_datatypes == null || types == null)
         {
            //TODO: ??? Should we set for DragDropEffects.None? 
            return;
         }

         foreach (string s in types)
         {

            foreach (string type in _datatypes)
            {
               match = (s.ToLowerInvariant() == type);
               if (match)
                  break;
            }
            if (match)
               break;
         }
         if (match)
         {
            e.Effects = AllowedEffects;
            e.Handled = true;
         }
         else
         {            
            TryHighlightItem();           
         }
         System.Diagnostics.Debug.WriteLine("dropTarget_DragOver");

      }

      void TryHighlightItem()
      {
         if (!(_dropTarget is ListView))
            return;
         ListView listview = _dropTarget as ListView;

         if (_highlightedItem != null)
         {
            if (IsMouseOver(_highlightedItem))
               return;
         }
         DehighlightItem();
         
         if (listview.Items.Count == 0)
            return;

         ListViewItem firstItem = listview.ItemContainerGenerator.ContainerFromItem(listview.Items[0]) as ListViewItem;
         if (IsMouseOver(firstItem))
         {
            HighlightItem(firstItem);
            return;
         }

         if (listview.Items.Count == 1)
            return;

         int startIndex = 0;
         int endIndex = listview.Items.Count - 1;
         while (startIndex < endIndex)
         {
            int middle = (startIndex + endIndex) / 2;
            ListViewItem item = listview.ItemContainerGenerator.ContainerFromItem(listview.Items[middle]) as ListViewItem;
            if (item == null)
               return;

            Point point = Win32.CorrectGetPosition(item);
            if (!(point.Y < 0 || point.Y > item.ActualHeight))
            {
               HighlightItem(item);
               return;
            }
            else if (point.Y < 0)
               endIndex = middle;
            else if (point.Y > item.ActualHeight)
            {
               if (startIndex == middle)
                  startIndex++;
               else
                  startIndex = middle;
            }
         } 

         //inefficient way
         //foreach (var item in listview.Items)
         //{
         //   ListViewItem lvi = listview.ItemContainerGenerator.ContainerFromItem(item) as ListViewItem;

         //   if (IsMouseOver(lvi))
         //   {
         //      HighlightItem(lvi);
         //      return;
         //   }
         //}
      }

      bool IsMouseOver(ListViewItem item)
      {
         try
         {
            Point point = Win32.CorrectGetPosition(item);
            if (item.ActualWidth < point.X || point.X < 0 || point.Y < 0 || point.Y > item.ActualHeight)
               return false;

            return true;
         }
         catch 
         {
            return false;
         }
      }

      private Brush _oldBackground;
      private Brush _oldBorderBrush;
      private Thickness _oldBorderThickness;

      void Highlight(object sender, DragEventArgs e)
      {
         if (_dropTarget is Panel)
         {
            Panel panel = _dropTarget as Panel;
            this._oldBackground = panel.Background;
            panel.Background = Brushes.LawnGreen;

         }
         else if (_dropTarget is Control)
         {
            Control c = _dropTarget as Control;
            this._oldBorderThickness = c.BorderThickness;
            this._oldBorderBrush = c.BorderBrush;
            c.BorderBrush = Brushes.LawnGreen;
            c.BorderThickness = new Thickness(3);
         }
      }

      void DeHighlight(object sender, DragEventArgs e)
      {
         if (_dropTarget is Panel)
         {
            Panel panel = _dropTarget as Panel;
            panel.Background = this._oldBackground;
         }
         else if (_dropTarget is Control)
         {
            Control c = _dropTarget as Control;
            c.BorderThickness = this._oldBorderThickness;
            c.BorderBrush = this._oldBorderBrush;
         }
      }

      void _dropTarget_DragLeave(object sender, DragEventArgs e)
      {
         DeHighlight(sender, e);
         //_dropTarget.MouseMove -= new MouseEventHandler(_dropTarget_MouseMove);
         Debug.WriteLine("leave");
      }



      void _dropTarget_DragEnter(object sender, DragEventArgs e)
      {
         //if (!e.Data.GetDataPresent(typeof(List<PlayItem>)))
         //{
         //   Highlight(sender, e);
         //}
         //_dropTarget.MouseMove += new MouseEventHandler(_dropTarget_MouseMove);
      }

      ListViewItem _highlightedItem = null;
      Brush _originalItemBackground = null;

      /// <summary>
      /// get list view item under the mouse, highlight the row
      /// </summary>
      /// <param name="sender"></param>
      /// <param name="e"></param>
      void _dropTarget_MouseMove(object sender, MouseEventArgs e)
      {
         if(!(_dropTarget is ListView))
            return;
         ListView listview = _dropTarget as ListView;
         foreach (var item in listview.Items)
         {
            ListViewItem lvi = listview.ItemContainerGenerator.ContainerFromItem(item) as ListViewItem;
            if (lvi.IsMouseDirectlyOver)
            {
               HighlightItem(lvi);
               return;
            }
         }
      }

      void HighlightItem(ListViewItem item)
      {
         Console.WriteLine("HighlightItem");
         if (_highlightedItem != null)
            DehighlightItem();
         
         //highlight
         //_originalItemBackground = item.Background;

         (_dropTarget as ListView).SelectedItem = item.DataContext;

         _highlightedItem = item;
      }

      void DehighlightItem()
      {
         _highlightedItem = null;
         (_dropTarget as ListView).SelectedItem = null;
         //Console.WriteLine("De-HighlightItem");
         //try
         //{
         //   if (_originalItemBackground != null)
         //      item.Background = _originalItemBackground;
         //}
         //catch { }
      }
   }
}
